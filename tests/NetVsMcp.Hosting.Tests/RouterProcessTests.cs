using System.Diagnostics;
using System.Net;
using System.Net.Sockets;

namespace NetVsMcp.Hosting.Tests;

public sealed class RouterProcessTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AnotherProcessTakesOverAfterGracefulExitOrCrash(bool crash)
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        var identity = "netvs-process-test-" + Guid.NewGuid().ToString("N");
        var root = Path.Combine(Path.GetTempPath(), "NetVsMcp.Hosting.Tests", identity);
        using var first = Start(identity, port, root);
        using var second = Start(identity, port, root);
        try
        {
            Assert.Equal("started", await ReadAsync(first));
            Assert.Equal("started", await ReadAsync(second));
            Process? leader = null;
            Process? follower = null;
            for (var i = 0; i < 100 && leader is null; i++)
            {
                var a = await StatusAsync(first);
                var b = await StatusAsync(second);
                Assert.False(a == "router" && b == "router", "Two processes claimed router ownership.");
                if (a == "router") { leader = first; follower = second; }
                else if (b == "router") { leader = second; follower = first; }
                else await Task.Delay(50);
            }
            Assert.NotNull(leader);
            leader!.StandardInput.WriteLine(crash ? "crash" : "exit");
            Assert.True(leader.WaitForExit(10000));
            var promoted = false;
            for (var i = 0; i < 100 && !promoted; i++)
            { promoted = await StatusAsync(follower!) == "router"; if (!promoted) await Task.Delay(50); }
            Assert.True(promoted, "The surviving process did not acquire the endpoint.");
        }
        finally { Stop(first); Stop(second); }
    }

    [Fact]
    public async Task ExplicitHandoffSelectsRequestedProcessAmongFiveWithoutExitingAnyProcess()
    {
        var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start(); var port = ((IPEndPoint)probe.LocalEndpoint).Port; probe.Stop();
        var identity = "netvs-handoff-test-" + Guid.NewGuid().ToString("N");
        var root = Path.Combine(Path.GetTempPath(), "NetVsMcp.Hosting.Tests", identity);
        var processes = Enumerable.Range(0, 5).Select(_ => Start(identity, port, root)).ToArray();
        try
        {
            foreach (var process in processes) Assert.Equal("started", await ReadAsync(process));
            Process? leader = null;
            for (var attempt = 0; attempt < 100 && leader is null; attempt++)
            {
                foreach (var process in processes) if (await StatusAsync(process) == "router") leader = process;
                if (leader is null) await Task.Delay(50);
            }
            Assert.NotNull(leader);
            var target = processes.First(process => process != leader);
            leader!.StandardInput.WriteLine("handoff " + target.Id);
            Assert.Equal("accepted", await ReadAsync(leader));
            for (var attempt = 0; attempt < 100 && await StatusAsync(target) != "router"; attempt++) await Task.Delay(50);
            Assert.Equal("router", await StatusAsync(target));
            foreach (var process in processes)
            {
                Assert.False(process.HasExited);
                Assert.Equal(process == target ? "router" : "follower", await StatusAsync(process));
            }
        }
        finally { foreach (var process in processes) Stop(process); }
    }

    private static Process Start(string identity, int port, string root) => Process.Start(new ProcessStartInfo
    {
        FileName = Path.Combine(AppContext.BaseDirectory, "RouterTestHost", "NetVsMcp.Hosting.TestHost.exe"),
        Arguments = $"{identity} {port} \"{root}\"", UseShellExecute = false, CreateNoWindow = true,
        RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true
    })!;

    private static async Task<string> StatusAsync(Process process)
    { process.StandardInput.WriteLine("status"); return await ReadAsync(process); }

    private static async Task<string> ReadAsync(Process process)
    {
        var read = process.StandardOutput.ReadLineAsync();
        Assert.Same(read, await Task.WhenAny(read, Task.Delay(15000)));
        var value = await read;
        Assert.NotNull(value);
        return value!;
    }

    private static void Stop(Process process)
    {
        if (process.HasExited) return;
        process.StandardInput.WriteLine("exit");
        if (!process.WaitForExit(5000)) { process.Kill(); process.WaitForExit(); }
    }
}
