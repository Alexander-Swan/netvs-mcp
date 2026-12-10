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
