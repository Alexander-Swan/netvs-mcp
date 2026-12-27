namespace NetVsMcp.E2E.Infrastructure.Tests.Running;

/// <summary>A case leaves the state it found, or the run stops.</summary>
public sealed class CaseCleanupTests : OfflineRun
{
    protected override void Prepare()
    {
        Studio.Answer("code_read", """{"name":"x","id":5}""");

        // The run reads the list of tools before a test starts.
        foreach (var tool in new[] { "watch_add", "watch_remove", "build_configuration_set" })
        {
            Studio.Answer(tool, "true");
        }
    }

    private static Task Read(TestCase test, string check = "ok") => test.Call("code_read", check: [check]);

    [Fact]
    public async Task UncertainCleanupFailsTheCaseAndStopsTheRun()
    {
        Studio.Answer("breakpoint_list", """[{"name":"left"}]""");
        Assert.Contains("1 breakpoints are left", await RunCaseAsync(test => Read(test)));
        Assert.StartsWith("NOT CERTIFIED", Ledger[0].GetString("cleanup"));
        Studio.Received.Clear();
        Assert.Contains("Not run", await RunCaseAsync(test => Read(test)));
        Assert.Empty(Studio.Received);
        Assert.Equal([CaseStatus.Failed, CaseStatus.NotRun], Ledger.Select(record => record.GetString("status")));
    }

    [Fact]
    public async Task CleanupRestoresTheFixtureAndRemovesEveryPoint()
    {
        Studio.AnswerInTurn(
            "breakpoint_group_list",
            (true, """{"other":[{"name":"p"}],"":[{"name":"q"}]}"""),
            (true, "{}"));

        Assert.Null(await RunCaseAsync(async test =>
        {
            await Read(test);
            File.AppendAllText(Run.Files.PathOf("QaConsole/Program.cs"), "//");
        }));

        Assert.Contains("restored QaConsole/Program.cs", Ledger[0].GetString("cleanup"));
        Assert.Null(Run.Files.DescribeDifferences());

        Assert.Contains(
            Studio.Received,
            request => request.Tool == "breakpoint_group_remove"
                && request.Arguments.GetString("groupName") == "other");

        Assert.Contains(
            Studio.Received,
            request => request.Tool == "breakpoint_remove" && request.Arguments.GetString("name") == "q");
    }

    [Fact]
    public async Task CleanupRestoresTheExceptionSettingTheCaseFound()
    {
        Studio.AnswerInTurn(
            "exception_settings_get",
            (true, """{"System.Exception":{"breakWhenThrown":true}}"""),
            (true, """{"System.Exception":{"breakWhenThrown":false}}"""));

        Assert.Null(await RunCaseAsync(async test =>
        {
            foreach (var breakOnThrown in new[] { false, true })
            {
                await test.Call(
                    "exception_settings_set",
                    new { exceptionName = "System.Exception", breakOnThrown },
                    check: ["ok"]);
            }
        }));

        Assert.Contains("restored System.Exception", Ledger[0].GetString("cleanup"));

        var sent = Studio.Received
            .Where(request => request.Tool == "exception_settings_set")
            .Select(request => request.Arguments.Get("breakOnThrown"))
            .ToArray();

        Assert.Equal([false, true, true], sent);
    }

    [Fact]
    public async Task AnExceptionThatStaysUnknownNeedsNoRestore()
    {
        const string Unknown = "\"Exception 'No.Such' was not found.\"";
        Studio.Refuse("exception_settings_get", Unknown);
        Studio.Refuse("exception_settings_set", Unknown);

        Assert.Null(
            await RunCaseAsync(test => test.Call(
                "exception_settings_set",
                new { exceptionName = "No.Such", breakOnThrown = true },
                check: ["err"])));

        Assert.Equal(2, Studio.CountOf("exception_settings_set"));
        Assert.Equal("clean", Ledger[0].GetString("cleanup"));
    }

    [Fact]
    public async Task CleanupTurnsOffAnExceptionSettingTheCaseCreated()
    {
        Studio.AnswerInTurn("exception_settings_get", (true, """{"System.Exception":{"breakWhenThrown":true}}"""));

        Assert.Null(
            await RunCaseAsync(test => test.Call(
                "exception_settings_set",
                new { exceptionName = "No.Such", breakOnThrown = true },
                check: ["ok"])));

        Assert.Equal([true, false], Studio.Received
            .Where(request => request.Tool == "exception_settings_set")
            .Select(request => request.Arguments.Get("breakOnThrown"))
            .ToArray());

        Assert.Contains("restored No.Such", Ledger[0].GetString("cleanup"));
    }

    [Fact]
    public async Task ASettingThatCannotBeRestoredStopsTheRun()
    {
        Studio.AnswerInTurn("exception_settings_get", (true, """{"System.Exception":{"breakWhenThrown":true}}"""));
        Studio.Refuse("exception_settings_set", "\"Exception 'System.Exception' was not found.\"");

        await RunCaseAsync(test => test.Call(
            "exception_settings_set",
            new { exceptionName = "System.Exception", breakOnThrown = false },
            check: ["err"]));

        Assert.Contains("NOT CERTIFIED", Ledger[0].GetString("cleanup"));
        Assert.NotNull(Run.StopReason);
    }

    [Fact]
    public async Task AnUnreadableExceptionSettingBlocksTheChange()
    {
        Studio.Refuse("exception_settings_get", "\"The debugger is busy.\"");

        Assert.Contains(
            "Cannot read the setting",
            await RunCaseAsync(test => test.Call(
                "exception_settings_set",
                new { exceptionName = "System.Exception", breakOnThrown = true },
                check: ["ok"])));

        Assert.Equal(CaseStatus.Blocked, Ledger[0].GetString("status"));
        Assert.Equal(0, Studio.CountOf("exception_settings_set"));
    }

    [Fact]
    public async Task CleanupRemovesWatchesAndTasksAndRestoresTheConfiguration()
    {
        Studio.Answer("watch_add", "\"1\"");
        Studio.Answer("watch_remove", "true");
        Studio.Answer("build_configuration_set", "true");
        Studio.Answer("build_configuration_get", """{"configuration":"Release"}""");
        Studio.Answer("task_list_get", """{"items":[{"index":1,"isUserTask":true},{"index":4,"isUserTask":true}]}""");

        Assert.Null(await RunCaseAsync(async test =>
        {
            await test.Call("watch_add", new { expression = "x" }, check: ["ok"]);
            await test.Call("build_configuration_set", new { configuration = "Release" }, check: ["ok"]);
            await test.Call("task_list_add", new { description = "t" }, check: ["ok"]);
        }));

        object?[] Sent(string tool, string argument) => [.. Studio.Received
            .Where(request => request.Tool == tool)
            .Select(request => request.Arguments.Get(argument))];

        Assert.Equal(["x"], Sent("watch_remove", "expression"));
        Assert.Equal(["Release", "Debug"], Sent("build_configuration_set", "configuration"));
        Assert.Equal([4L, 1L], Sent("task_list_remove", "index"));

        Assert.Null(await RunCaseAsync(test => Read(test)));
        Assert.Single(Sent("watch_remove", "expression"));
    }
}
