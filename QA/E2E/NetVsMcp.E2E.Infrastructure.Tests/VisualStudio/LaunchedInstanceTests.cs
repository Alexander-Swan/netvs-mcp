namespace NetVsMcp.E2E.Infrastructure.Tests.VisualStudio;

/// <summary>
/// An instance a case launched must not outlive the case unnoticed. Another program stands in for Visual Studio.
/// </summary>
public sealed class LaunchedInstanceTests : OfflineRun
{
    protected override void Prepare() => Studio.Answer("code_read", """{"name":"x"}""");

    private static Process StartStandIn(int seconds) =>
        Process.Start(
            new ProcessStartInfo("ping", ["-n", $"{seconds + 1}", "127.0.0.1"])
            {
                CreateNoWindow = true,
                RedirectStandardOutput = true
            })!;

    [Theory]
    [InlineData("""{{"value":{{"success":false,"processId":{0},"ownershipToken":"t"}},"error":"did not register"}}""")]
    [InlineData("\"vs-{0}\"")]
    public async Task ALaunchedProcessIsRememberedUntilItEnds(string reply)
    {
        using var process = StartStandIn(4);
        Run.Launched.Note(string.Format(CultureInfo.InvariantCulture, reply, process.Id));
        Assert.Equal(process.Id, Assert.Single(Run.Launched.Running).Id);
        var (notes, prompt) = await Run.Launched.CloseAsync(_ => Task.CompletedTask, TimeSpan.FromSeconds(30));
        Assert.Contains($"{process.Id}", Assert.Single(notes));
        Assert.False(prompt);
        Assert.Empty(Run.Launched.Running);
    }

    [Fact]
    public async Task AProcessThatStaysOpenIsAnError()
    {
        using var process = StartStandIn(60);

        try
        {
            Run.Launched.Note($"\"vs-{process.Id}\"");

            var error =
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    Run.Launched.CloseAsync(_ => Task.CompletedTask, TimeSpan.FromSeconds(1)));

            Assert.Contains("did not close", error.Message);
            Assert.False(process.HasExited);
        }
        finally
        {
            process.Kill();
        }
    }

    [Fact]
    public void AProcessOlderThanTheRunIsNeverTaken()
    {
        Run.Launched.Note($"\"vs-{Environment.ProcessId}\"");
        Assert.Empty(Run.Launched.Running);
    }

    [Fact]
    public async Task ACaseWhoseLaunchFailedStillClosesTheProcess()
    {
        using var process = StartStandIn(6);

        Studio.Refuse(
            "vs_launch_instance",
            Json.Write(new { value = new { success = false, processId = process.Id }, error = "did not register" }));

        Assert.Contains(
            "did not register",
            await RunCaseAsync(async test =>
                (await test.Run.Client.CallAsync("vs_launch_instance", route: false)).Require("vs_launch_instance")));

        Assert.True(process.HasExited);
        Assert.Contains($"closed the launched Visual Studio {process.Id}", Ledger[0].GetString("cleanup"));
        Assert.Equal(CaseStatus.Failed, Ledger[0].GetString("status"));
    }
}
