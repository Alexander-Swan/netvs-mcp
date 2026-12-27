namespace NetVsMcp.E2E.Infrastructure.Tests.Steps;

/// <summary>What <c>test.Call</c> sends, waits for and accepts.</summary>
public sealed class CallTests : OfflineRun
{
    private static readonly string Rejection = Json.Write(
        new { error = "The parameter 'enabled' is required.", metadata = new { error_code = "invalid_request" } });

    protected override void Prepare()
    {
        Studio.Answer("code_read", """{"name":"x","id":5}""");
        Studio.Refuse("breakpoint_enable", Rejection);
    }

    [Fact]
    public async Task ARefusalForAnotherReasonFailsTheCase()
    {
        Task<string?> Refuse(string reason) => RunCaseAsync(test => new ContractSteps(test).Refused(
            "breakpoint_enable",
            new { },
            reason,
            "It was accepted."));

        Assert.Null(await Refuse("invalid_request"));
        Assert.Null(await Refuse("'enabled' is required"));
        Assert.Contains("another reason", await Refuse("stale_action"));
    }

    [Fact]
    public async Task AnUnknownOutcomeOfAChangeFailsTheStepWithoutRepeatingIt()
    {
        Studio.BreaksOn = "debug_start";
        Assert.Contains("not sent again", await RunCaseAsync(test => test.Call("debug_start", check: ["ok"])));
        Assert.Equal(1, Studio.CountOf("debug_start"));
    }

    [Fact]
    public async Task APolledStepWaitsForItsChecks()
    {
        Studio.AnswerInTurn("code_read", (true, """{"n":1}"""), (true, """{"n":2}"""));
        Assert.Null(await RunCaseAsync(test => test.Call("code_read", check: ["ok", "n == 2", "poll:5"])));
    }

    [Fact]
    public async Task CapturesAndPlaceholdersKeepTheirTypes()
    {
        Assert.Null(await RunCaseAsync(async test =>
        {
            await test.Call("code_read", check: ["ok"], capture: ["id", "own=name"]);

            await test.Call(
                "code_read",
                new { id = "${id}", text = "a-${own}-${id}", line = "${fx.throwLine}" },
                check: ["ok"]);
        }));

        var sent = Studio.Received.Last(request => request.Tool == "code_read").Arguments;
        Assert.Equal(5L, sent.Get("id"));
        Assert.Equal("a-x-5", sent.Get("text"));
        Assert.Equal(Run.Bindings.Find("FX-CONSOLE", "throwLine"), sent.Get("line"));

        Assert.Contains(
            "nothing",
            await RunCaseAsync(test => test.Call("code_read", new { id = "${nothing}" }, check: ["ok"])));

        Assert.Contains(
            "missing",
            await RunCaseAsync(test => test.Call("code_read", check: ["ok"], capture: ["missing"])));
    }
}
