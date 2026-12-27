namespace NetVsMcp.E2E.Infrastructure.Tests.Running;

/// <summary>A run that cannot start ends what it began and says why.</summary>
public sealed class StartupTests : OfflineRun
{
    private string LockPath => Path.Combine(Path.GetDirectoryName(Run.Evidence.Root)!, "startup-lock");

    /// <summary>A run whose Visual Studio has already ended, so that its cleanup has nothing to close.</summary>
    private async Task<(LiveRun Run, MachineLock Lock)> EndedRunAsync()
    {
        var machineLock = MachineLock.Acquire(LockPath);

        var process =
            Process.Start(
                new ProcessStartInfo("cmd", "/c pause")
                {
                    RedirectStandardInput = true,
                    RedirectStandardOutput = true,
                    CreateNoWindow = true
                })!;

        var run = await LiveRun.CreateOfflineAsync(
            Run.Settings with { RunsDirectory = Path.Combine(Path.GetDirectoryName(Run.Evidence.Root)!, "second") },
            machineLock,
            live => VisualStudioInstance.Of(process, live.Files.MainSolution));

        process.StandardInput.Close();
        await process.WaitForExitAsync();

        return (run, machineLock);
    }

    [Fact]
    public async Task AFailureBeforeVisualStudioStartedReleasesTheLock()
    {
        var machineLock = MachineLock.Acquire(LockPath);

        var failure = await Assert.ThrowsAsync<BlockedException>(() => LiveRun.StartAsync(
            machineLock,
            () => throw new BlockedException("no fixture"),
            _ => Task.CompletedTask));

        Assert.Equal("no fixture", failure.Message);
        MachineLock.Acquire(LockPath).Dispose();
    }

    [Fact]
    public async Task AFailedPreparationEndsTheRunAndKeepsItsReason()
    {
        var (run, machineLock) = await EndedRunAsync();
        var built = run.Files.PathOf("QaConsole/bin/QaConsole.dll");
        Directory.CreateDirectory(Path.GetDirectoryName(built)!);
        File.WriteAllText(built, "");

        var failure =
            await Assert.ThrowsAsync<BlockedException>(() =>
                LiveRun.StartAsync(machineLock, () => run, _ => throw new BlockedException("did not register")));

        Assert.Equal("did not register", failure.Message);
        Assert.NotNull(Json.ReadFile(run.Evidence.PathOf("environment.json")).GetString("finishedUtc"));
        Assert.False(File.Exists(built));
        MachineLock.Acquire(LockPath).Dispose();
    }

    [Fact]
    public async Task AFailedCleanupDoesNotReplaceTheFirstFailure()
    {
        var (run, machineLock) = await EndedRunAsync();
        // The cleanup cannot write its last file.
        Directory.CreateDirectory(run.Evidence.PathOf("environment.json"));

        var failure = await Assert.ThrowsAsync<BlockedException>(() => LiveRun.StartAsync(
            machineLock,
            () => run,
            _ => throw new InvalidOperationException("did not register")));

        Assert.StartsWith("did not register Cleanup also failed: ", failure.Message);
        MachineLock.Acquire(LockPath).Dispose();
    }
}
