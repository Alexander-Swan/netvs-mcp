namespace NetVsMcp.E2E.Infrastructure.Tests.VisualStudio;

/// <summary>A program in a job cannot leave other programs behind.</summary>
public sealed class OwnedJobTests : OfflineRun
{
    [Fact]
    public async Task AnOwnedJobEndsWhatItsProgramLeaves()
    {
        var log = Run.Evidence.PathOf("job.log");

        var result = await OwnedJob.RunAsync(
            "cmd",
            ["/c", "echo hello & start /b ping -n 60 127.0.0.1 >nul & exit 3"],
            log,
            TimeSpan.FromSeconds(30));

        Assert.Equal(3, result.ExitCode);
        Assert.NotEmpty(result.EndedDescendants);
        Assert.All(result.EndedDescendants, id => Assert.Null(ProcessFacts.Find(id)));
        Assert.Contains("hello", await File.ReadAllTextAsync(log, TestContext.Current.CancellationToken));

        await Assert.ThrowsAsync<TimeoutException>(() =>
            OwnedJob.RunAsync("ping", ["-n", "60", "127.0.0.1"], log, TimeSpan.FromSeconds(1)));
    }
}
