namespace NetVsMcp.E2E.Infrastructure.Tests.Running;

/// <summary>What makes a case pass, fail or block, and when a run stops.</summary>
public sealed class CaseRunnerTests : OfflineRun
{
    protected override void Prepare() => Studio.Answer("code_read", """{"name":"x","id":5}""");

    private static Task Read(TestCase test, string check = "ok") => test.Call("code_read", check: [check]);

    [Fact]
    public async Task APassingCaseIsRecordedWithItsProvenTools()
    {
        Assert.Null(await RunCaseAsync(test => test.Call("code_read", check: ["ok", "name == x"], capture: ["id"])));
        var row = Assert.Single(Ledger);
        Assert.Equal((CaseStatus.Passed, "clean"), (row.GetString("status"), row.GetString("cleanup")));
        Assert.Equal(["code_read"], row.Items("provenTools"));
    }

    [Fact]
    public async Task TheFirstFailedStepEndsTheCase()
    {
        Assert.Contains("name == y", await RunCaseAsync(async test =>
        {
            await Read(test, "name == y");
            await Read(test);
        }));

        Assert.Equal(1, Studio.CountOf("code_read"));
        Assert.Equal(CaseStatus.Failed, Ledger[0].GetString("status"));
        Assert.Empty(Ledger[0].Items("provenTools"));
        // A failed case that was cleaned up does not stop the run.
        Assert.Null(await RunCaseAsync(test => Read(test)));
    }

    [Fact]
    public async Task ACaseWithoutAJudgedStepIsBlocked()
    {
        Assert.Contains("blocked", await RunCaseAsync(_ => Task.CompletedTask));

        Assert.Contains(
            "blocked",
            await RunCaseAsync(test => test.Step("only an action", () => Task.FromResult(Observation.Done))));

        Assert.Contains("no check", await RunCaseAsync(test => test.Call("code_read")));
    }

    [Fact]
    public async Task ACheckThatObservedNothingBlocksTheCase() =>
        Assert.Contains("proved nothing", await RunCaseAsync(test => Read(test), typeof(RecordedFactsCheck)));

    [Theory]
    [InlineData("S99-001", CaseStatus.Failed)]
    [InlineData("S16-099", CaseStatus.Passed)]
    public async Task AnUnexpectedDialogFailsTheCaseAndIsInTheReport(string id, string status)
    {
        Studio.AnswerInTurn("code_read", (false, """{"metadata":{"error_code":"dialog_blocked"}}"""), (true, "{}"));

        Studio.AnswerInTurn(
            "dialog_list",
            (true, """
                [{"dialogId":"d","title":"Hot Reload","message":"Unable to\r\nbuild",
                  "buttons":[{"name":"OK","buttonId":"o"}]}]
                """),
            (true, "[]"));

        var failure = await RunCaseAsync(
            async test =>
            {
                await test.Client.ReadAsync("code_read");
                await Read(test);
            },
            id: id);

        Assert.Equal(status, Ledger[0].GetString("status"));
        Assert.Equal(status == CaseStatus.Failed, failure?.Contains("unexpected dialog") == true);
        Assert.Contains($"{id}: 'Hot Reload': Unable to build -> OK", RunReport.Create(Ledger, []).ToMarkdown());
        // The next case does not inherit it.
        Assert.Null(await RunCaseAsync(test => Read(test)));
    }

    [Fact]
    public async Task WhatACaseLeavesOutIsInItsResultAndInTheReport()
    {
        Assert.Null(await RunCaseAsync(test =>
        {
            new ContractSteps(test).NotCovered("the other half");

            return Read(test);
        }));

        Assert.Equal(
            (CaseStatus.Passed, "the other half"),
            (Ledger[0].GetString("status"), Ledger[0].Items("notCovered")[0]));

        Assert.Contains("S99-001: the other half", RunReport.Create(Ledger, []).ToMarkdown());
    }

    [Fact]
    public void ACaseOverItsTimeLimitIsInTheReport()
    {
        var slow = Json.From(new { caseId = "S-1", status = "passed", durationMs = 61_500, tooSlow = "62 s" });
        var report = RunReport.Create([slow], []).ToMarkdown();

        Assert.Contains("- S-1: 62 s", report);
        Assert.Contains("| S-1 | 61.5 |", report);
    }

    [Fact]
    public async Task ASessionOfAnotherProcessIsNeverUsed()
    {
        Studio.Answer(
            "vs_list_sessions",
            _ => (true, Json.Write(new[] { new { sessionId = Run.Main.SessionId, processId = 4 } })));

        Assert.Contains("does not list the run's own instance", await RunCaseAsync(test => Read(test)));
        Assert.Equal(0, Studio.CountOf("code_read"));
    }
}
