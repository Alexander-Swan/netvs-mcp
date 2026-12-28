using System;
using System.Diagnostics;
using System.Threading;
using NetVsMcp.Vsix.Capabilities.Shared;

namespace NetVsMcp.Vsix.Tests.Shared;

/// <summary>Runs alone, because one test keeps the whole thread pool busy.</summary>
[CollectionDefinition(nameof(ToolProcessTests), DisableParallelization = true)]
[Collection(nameof(ToolProcessTests))]
public class ToolProcessTests
{
    [Fact]
    public void Run_ReturnsTheOutput_WhenTheThreadPoolIsBusy()
    {
        using var release = new ManualResetEventSlim();
        ThreadPool.GetMinThreads(out var threads, out _);
        var busy = threads + 100;
        using var finished = new CountdownEvent(busy);
        for (var i = 0; i < busy; i++)
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                release.Wait();
                finished.Signal();
            });
        }

        try
        {
            var result = ToolProcess.Run(Command("echo done & echo bad 1>&2"), CancellationToken.None);

            Assert.Contains("done", result.StandardOutput);
            Assert.Contains("bad", result.StandardError);
        }
        finally
        {
            release.Set();
            finished.Wait();
        }
    }

    [Fact]
    public void Run_EndsWithTheProcess_WhenAChildKeepsItsOutputOpen()
    {
        var elapsed = Stopwatch.StartNew();

        var result = ToolProcess.Run(Command("start /b ping -n 20 127.0.0.1 & echo done"), CancellationToken.None);

        Assert.True(elapsed.Elapsed < TimeSpan.FromSeconds(12), $"It took {elapsed.Elapsed}.");
        Assert.Contains("done", result.StandardOutput);
        Assert.Equal(0, result.ExitCode);
    }

    [Fact]
    public void Run_ReturnsAllOutputAndTheExitCode()
    {
        var result = ToolProcess.Run(Command("(for /l %i in (1,1,3000) do @echo line %i) & echo bad 1>&2 & exit 3"),
            CancellationToken.None);

        Assert.Equal(3, result.ExitCode);
        Assert.Contains("line 3000", result.StandardOutput);
        Assert.Contains("bad", result.StandardError);
    }

    [Fact]
    public void Run_StopsTheProcess_WhenCancelled()
    {
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(500));
        var elapsed = Stopwatch.StartNew();

        Assert.Throws<OperationCanceledException>(() =>
            ToolProcess.Run(new ProcessStartInfo("ping", "-n 30 127.0.0.1") { UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true }, cancellation.Token));

        Assert.True(elapsed.Elapsed < TimeSpan.FromSeconds(12), $"It took {elapsed.Elapsed}.");
    }

    private static ProcessStartInfo Command(string text) => new("cmd.exe", "/d /c " + text)
    {
        UseShellExecute = false,
        CreateNoWindow = true,
        RedirectStandardInput = true,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
    };
}
