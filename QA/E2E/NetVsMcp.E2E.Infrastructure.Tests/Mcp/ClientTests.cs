namespace NetVsMcp.E2E.Infrastructure.Tests.Mcp;

/// <summary>The client never repeats a change, and only touches dialogs and operations of its own session.</summary>
public sealed class ClientTests : OfflineRun
{
    private const string Operation = "0123456789abcdef0123456789abcdef";
    private const string OtherOperation = "ffffffffffffffffffffffffffffffff";

    private static readonly string Blocked =
        Json.Write(new { metadata = new { error_code = "dialog_blocked", operationId = Operation } });
    private static readonly string BlockedWithoutOperation =
        Json.Write(new { metadata = new { error_code = "dialog_blocked" } });

    private VisualStudioClient Client => Run.Client;

    protected override void Prepare()
    {
        Studio.Answer("debug_status", "{}");
        Studio.Answer("code_read", "{}");
    }

    private static string Status(string status, string id = Operation, object? result = null) =>
        Json.Write(new { mode = "dbgRunMode", operation = new { operationId = id, status, result } });

    [Fact]
    public async Task ACallGetsTheRouteOfTheRunsSession()
    {
        await Client.CallAsync("breakpoint_list");
        await Client.CallAsync("breakpoint_list", new { solutionName = "QaFull" });
        await Client.CallAsync("breakpoint_list", route: false);

        Assert.Equal([Run.Main.SessionId, null, null], Studio.Received
            .Where(request => request.Tool == "breakpoint_list")
            .Select(request => request.Arguments.GetString("sessionId")));
    }

    [Fact]
    public async Task ABrokenConnectionIsReportedAndTheChangeIsNotRepeated()
    {
        Studio.BreaksOn = "debug_start";
        var reply = await Client.CallAsync("debug_start");
        Assert.False(reply.Succeeded);
        Assert.StartsWith(ToolReply.TransportPrefix, reply.Text);
        Assert.Equal(1, Studio.CountOf("debug_start"));
    }

    [Fact]
    public async Task ATimedOutChangeIsNotRepeated()
    {
        Studio.Answer("debug_start", _ =>
        {
            Thread.Sleep(1_500);

            return (true, "{}");
        });

        var reply = await Client.CallAsync("debug_start", timeout: TimeSpan.FromMilliseconds(500));
        Assert.StartsWith(ToolReply.TransportPrefix, reply.Text);
        Assert.Equal(1, Studio.CountOf("debug_start"));
    }

    [Fact]
    public async Task AnInterruptedChangeReturnsTheResultOfItsOperation()
    {
        var dialog = Json.Write(
            new[]
            {
                new
                {
                    dialogId = "d",
                    title = "Note",
                    buttons = new[] { new { name = "Yes", buttonId = "y" }, new { name = "&Close", buttonId = "c" } }
                },
            });

        Studio.Refuse("debug_start", Blocked);
        Studio.AnswerInTurn("dialog_list", (true, dialog), (true, "[]"));

        Studio.AnswerInTurn(
            "debug_status",
            (true, Status("running")),
            (true, Status("completed", result: new { started = true })));

        var reply = await Client.CallAsync("debug_start");
        Assert.True(reply.Succeeded);
        Assert.True(reply.Value.IsTrue("started"));
        Assert.Equal(1, Studio.CountOf("debug_start"));

        Assert.Equal(
            "c",
            Assert.Single(Studio.Received, request => request.Tool == "dialog_respond").Arguments
                .GetString("buttonId"));
    }

    [Theory]
    [InlineData("failed", Operation)]
    [InlineData("completed", OtherOperation)]
    public async Task AFailedOrForeignOperationIsAnErrorAndNothingIsRepeated(string status, string operation)
    {
        Studio.Refuse("debug_start", Blocked);
        Studio.Answer("debug_status", Status(status, operation));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Client.CallAsync("debug_start"));
        Assert.Equal(1, Studio.CountOf("debug_start"));
    }

    [Fact]
    public async Task AnInterruptedChangeWithoutAnOperationIsNotRepeated()
    {
        Studio.Refuse("debug_start", BlockedWithoutOperation);
        await Assert.ThrowsAsync<InvalidOperationException>(() => Client.CallAsync("debug_start"));
        Assert.Equal(1, Studio.CountOf("debug_start"));
    }

    [Fact]
    public async Task AnInterruptedReadIsReadAgain()
    {
        Studio.AnswerInTurn("code_read", (false, BlockedWithoutOperation), (true, """{"records":[1,2]}"""));
        Assert.Equal(2, (await Client.CallAsync("code_read")).Value.Items("records").Count);
        Assert.Equal(2, Studio.CountOf("code_read"));
    }

    [Fact]
    public async Task ACompletedUpdateIsAcceptedOnlyWhenNothingIsActive()
    {
        Studio.Answer("nuget_update", """{"updated":1,"mode":"dbgModalBlock"}""");
        Studio.Answer("debug_status", """{"mode":"dbgDesignMode"}""");
        Assert.True((await Client.CallAsync("nuget_update")).Succeeded);
        Studio.Answer("session_automation_control", """{"paused":false,"activeMethod":"nuget_update"}""");
        await Assert.ThrowsAsync<InvalidOperationException>(() => Client.CallAsync("nuget_update"));
        Assert.Equal(2, Studio.CountOf("nuget_update"));
    }

    [Fact]
    public async Task ADialogOfAnotherSessionIsNotAnswered()
    {
        Studio.Refuse(
            "debug_start",
            Json.Write(new { metadata = new { error_code = "dialog_blocked", sessionId = "vs-1" } }));

        await Assert.ThrowsAsync<InvalidOperationException>(() => Client.CallAsync("debug_start"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Client.CallAsync("debug_start", new { sessionId = "vs-1" }));

        Assert.Equal(0, Studio.CountOf("dialog_respond"));
        Assert.Equal(0, Studio.CountOf("dialog_list"));
    }

    [Fact]
    public async Task APauseRejectionAndAnExpectedDialogAreReturnedAsTheyAre()
    {
        Studio.Refuse("debug_start", Json.Write(new { metadata = new { error_code = "automation_paused" } }));
        Assert.False((await Client.CallAsync("debug_start")).Succeeded);
        Client.RecoverDialogs = false;
        Studio.Refuse("debug_start", Blocked);
        Assert.False((await Client.CallAsync("debug_start")).Succeeded);
        Assert.Equal(0, Studio.CountOf("dialog_list"));
    }

    [Theory]
    [InlineData("""{"paused":false,"activeMethod":"build_solution"}""")]
    [InlineData("""{"paused":true}""")]
    [InlineData("{}")]
    public async Task AnActivePausedOrUnknownStateIsNotIdle(string state)
    {
        Studio.Answer("session_automation_control", state);
        await Assert.ThrowsAsync<InvalidOperationException>(() => Client.RequireIdleAsync(requireUnpaused: true));
    }

    [Fact]
    public async Task ABuildCountsUntilTheSolutionChanges()
    {
        await Client.CallAsync("build_solution");
        Assert.True(Client.BuildRequested);
        await Client.CallAsync("solution_open");
        Assert.False(Client.BuildRequested);
    }

    /// <summary>Visual Studio cannot report a build state before its first build, so cleanup must not ask.</summary>
    [Fact]
    public async Task ABuildRefusedForItsArgumentsDoesNotCount()
    {
        Studio.Refuse("build_solution", Json.Write(new { metadata = new { error_code = "invalid_request" } }));
        Assert.False((await Client.CallAsync("build_solution")).Succeeded);
        Assert.False(Client.BuildRequested);

        await Client.CallAsync("build_project");
        await Client.CallAsync("build_solution");
        Assert.True(Client.BuildRequested);
    }

    [Theory]
    [InlineData("Yes,No,Cancel", "Do you want to stop debugging?", false, "No")]
    [InlineData("Yes,No,Cancel", "Do you want to stop debugging?", true, "Yes")]
    [InlineData("Save,Do&n't Save,Cancel", "Save changes to the following items?", true, "Do&n't Save")]
    [InlineData("Save,Do&n't Save,Cancel", "Save changes to the following items?", false, "Cancel")]
    [InlineData("Accept,Continue", "Accept the license?", false, null)]
    [InlineData("Yes", "Reload?", false, null)]
    public void ADialogIsDismissedWithoutConsent(string buttons, string message, bool cleanup, string? expected)
    {
        var dialog = Json.From(
            new
            {
                title = "",
                message,
                buttons = buttons.Split(',').Select(name => new { name, buttonId = name })
            });

        Assert.Equal(expected, DialogPolicy.Choose(dialog, cleanup).GetString("name"));
    }

    /// <summary>
    /// As recorded from a Russian Visual Studio, and in English. Generic recovery would press Close on the first.
    /// </summary>
    [Theory]
    [InlineData(
        "\u041E\u0441\u0442\u0430\u043D\u043E\u0432\u0438\u0442\u044C "
            + "\u043E\u0442\u043B\u0430\u0434\u043A\u0443?\r\n\u0414\u0430\r\n\u041D\u0435\u0442",
        "\u0414\u0430,\u041D\u0435\u0442,Copy,,Close",
        true)]
    [InlineData("Do you want to stop debugging?", "Yes,No,Cancel", true)]
    [InlineData("Save changes to the following items?", "Save,Don't Save,Cancel", false)]
    [InlineData("Reload?\r\nNo\r\nYes", "Yes,No", false)]
    [InlineData("debugging", "OK", false)]
    public async Task AClosingInstanceMayStopItsDebugger(string message, string buttons, bool answered)
    {
        Studio.Answer(
            "dialog_list",
            Json.Write(
                new[]
                {
                    new
                    {
                        dialogId = "d",
                        title = "Microsoft Visual Studio",
                        message,
                        buttons = buttons.Split(',').Select((name, i) => new { buttonId = $"b{i}", name })
                    },
                }));

        Assert.Equal(answered ? 1 : 0, (await Client.AnswerStopPromptAsync()).Count);

        Assert.Equal(answered ? ["b0"] : Array.Empty<string?>(), Studio.Received
            .Where(request => request.Tool == "dialog_respond")
            .Select(request => request.Arguments.GetString("buttonId")));
    }

    /// <summary>The MCP library sends chunks. So every live test also covers that the server reads them.</summary>
    [Fact]
    public async Task RequestsAreSentInChunks()
    {
        var before = Studio.ChunkedRequests;

        await Client.CallAsync("breakpoint_list", new { nameContains = new string('x', 100_000) });

        Assert.Equal(
            100_000,
            Studio.Received.Last(request => request.Tool == "breakpoint_list").Arguments
                .GetString("nameContains")!.Length);

        Assert.True(Studio.ChunkedRequests > before);
    }

    [Fact]
    public async Task EveryExchangeIsRecorded()
    {
        await Client.CallAsync("breakpoint_list", new { nameContains = "x" });
        var row = RecordFile.Read(Run.Evidence.PathOf("exchanges.jsonl"))[^1];
        Assert.Equal("breakpoint_list", row.GetString("tool"));
        Assert.Equal("x", row.Get("arguments").GetString("nameContains"));
        Assert.Equal("[]", row.Get("response").Items("content")[0].GetString("text"));
    }
}
