using NetVsMcp.E2E.Infrastructure.Tools;
using System.Runtime.CompilerServices;

namespace NetVsMcp.E2E.Tests.S20_Agents;

/// <summary>Several clients at once, and interrupted calls.</summary>
public sealed class ConcurrentClientTests(RunFixture fixture) : AgentSuite(fixture)
{
    /// <summary>How long each group of clients reads. A sustained load takes the long option.</summary>
    private static TimeSpan ReadingTime => TimeSpan.FromSeconds(RunSettings.LongEnabled ? 100 : 5);

    /// <summary>After how many milliseconds a request is dropped, one value for each round.</summary>
    private static readonly int[] DropDelays = [0, 50, 300];

    /// <summary>Deterministic end state; repeated three times with the long option.</summary>
    /// <remarks>Verified by: Per-step assertions of the referenced suites.</remarks>
    [QaCase("S20-005", "Concurrent clients: 2 then 4/8/16 readers with scoped writes", Priority.P1, Fixture.Full)]
    public Task ConcurrentClients2Then4816ReadersWithScopedWrites() => InRounds(async (test, round) =>
    {
        var program = (string)test.Fx("program");
        var before = await test.Text(OtherDocument);

        // Without a race first: an edit in a closed file leaves the active document alone.
        await test.Ok(new DocumentOpen(program));

        var preview = await test.Ok(new EditPreview("insert", OtherDocument, "focus\n", line: 1, column: 1));
        var focus = preview.GetString("editId");

        test.Check(
            await test.Ok(new DocumentActive()) is string active && active == program,
            "An edit preview left the active document alone.");

        await test.Ok(new EditReject(focus));
        await test.Ok(new DocumentClose(OtherDocument));
        await test.Ok(new DocumentClose(program));

        await AtOnce(
            [$"e2e-view-{round}", $"e2e-edit-{round}"],
            (client, i) => i == 0 ? ViewRepeatedly(test, client, program) : EditRepeatedly(test, client));

        var edited = string.Concat(Enumerable.Range(0, 5)
            .Reverse()
            .Select(index => $"e{index}\n")) + before;

        test.Check(
            await test.Text(OtherDocument) == edited,
            "Five edits of one client were applied in order while another client read.");

        var solution = (await test.Ok(new SolutionInfo())).GetString("path")!;
        var text = await test.Text(program);

        test.Client.Connection.RecordReplies = false;

        try
        {
            foreach (var clients in new[] { 4, 8, 16 })
            {
                var reads = new int[clients];

                await AtOnce(
                    [.. Enumerable.Range(0, clients).Select(i => $"e2e-read-{round}-{clients}-{i}")],
                    async (client, i) => reads[i] = await ReadRepeatedly(test, client, program, solution, text));

                test.Check(
                    reads.Min() > 0,
                    $"{clients} readers got only correct replies, {reads.Min()} to {reads.Max()} each.");
            }
        }
        finally
        {
            test.Client.Connection.RecordReplies = true;
        }

        var once =
            (await test.Ok(new EditPreview("insert", OtherDocument, "once\n", line: 1, column: 1))).GetString("editId");

        var approvals = new ToolReply[2];

        await AtOnce(
            [$"e2e-approve-{round}-0", $"e2e-approve-{round}-1"],
            async (client, i) =>
                approvals[i] = await Write(
                    test,
                    client,
                    "edit_approve",
                    new { editId = once, saveAfterApply = false }));

        test.Check(
            approvals.Count(approval => approval.Succeeded) == 1,
            "Exactly one of two simultaneous approvals succeeded.");

        test.Check(await test.Text(OtherDocument) == "once\n" + edited, "The edit was applied exactly once.");
        await test.Run.Cleanup.RunAsync(test.Group);
    });

    /// <summary>Deterministic end state; repeated three times with the long option.</summary>
    /// <remarks>Verified by: Per-step assertions of the referenced suites.</remarks>
    [QaCase("S20-006", "Interrupt and recover: cancel, disconnect, uncertain retries", Priority.P1, Fixture.Full)]
    public Task InterruptAndRecoverCancelDisconnectUncertainRetries() => InRounds(async (test, round) =>
    {
        await RunCase(test, "S07-004");
        var delay = TimeSpan.FromMilliseconds(DropDelays[round - 1]);
        var endpoint = test.Run.Settings.Endpoint;

        var (documentPath, line, message, groupName) =
            (test.FixtureText("program"), test.FixtureLine("tpLine"), "{i}", test.Group);

        async Task<int> Points() =>
            (await test.Ok(new BreakpointGroupList(groupName: groupName))).Get(groupName).Items().Count;

        await SessionSteps.SendAndDropAsync(
            endpoint,
            "tracepoint_set",
            new { session = test.SessionId, documentPath, line, message, groupName },
            delay);

        await Settled(test);
        var found = await Points();
        test.Check(found <= 1, $"A request dropped after {delay.TotalMilliseconds} ms left {found} points.");

        if (found == 0)
        {
            await test.Ok(new TracepointSet(documentPath, line, message, groupName: groupName));
        }

        test.Check(await Points() == 1, "There is exactly one point after recovery.");

        var before = await test.Text(OtherDocument);

        await SessionSteps.SendAndDropAsync(
            endpoint,
            "edit_preview",
            new
            {
                sessionId = test.SessionId,
                operation = "insert",
                path = OtherDocument,
                line = 1,
                column = 1,
                text = "x\n"
            },
            delay / 3);

        await Settled(test);
        var client = $"e2e-reconnected-{round}";

        var pending =
            (await test.Client.CallAsync(new EditListPending(), client: client)).Require("edit_list_pending").Items();

        test.Check(pending.Count <= 1, $"A dropped preview left {pending.Count} pending edits.");

        foreach (var edit in pending)
        {
            var rejected = await test.Client.CallAsync(new EditReject(edit.RequiredText("editId")), client: client);
            rejected.Require("edit_reject");
        }

        test.Check(
            (await test.Ok(new EditListPending())).Items().Count == 0 && await test.Text(OtherDocument) == before,
            "The dropped preview did not change the document.");

        await test.Run.Cleanup.RunAsync(test.Group);
    }, rounds: DropDelays.Length);

    /// <summary>Opens an MCP session for each client, then lets all of them start at the same moment.</summary>
    private async Task AtOnce(string[] clients, Func<string, int, Task> action)
    {
        var run = await LiveFixture.RunAsync();

        foreach (var client in clients)
        {
            await run.Client.CallAsync(new VsListSessions(), client: client);
        }

        using var start = new Barrier(clients.Length);

        await Task.WhenAll(clients.Select((client, i) => Task.Factory.StartNew(() =>
        {
            start.SignalAndWait();

            return action(client, i);
        }, TaskCreationOptions.LongRunning).Unwrap()));
    }

    /// <summary>
    /// One client's change among several. A conflict means that nothing was sent, and is to be tried again.
    /// </summary>
    private static async Task<ToolReply> Write(ContractSteps test, string client, string tool, object arguments)
    {
        var clock = Stopwatch.StartNew();

        while (true)
        {
            var reply = await test.Client.CallAsync(tool, arguments, client: client);

            if (reply.Succeeded || reply.ErrorCode != "mutation_conflict" || clock.Elapsed > TimeSpan.FromSeconds(30))
            {
                return reply;
            }

            await Task.Delay(50);
        }
    }

    private static async Task ViewRepeatedly(ContractSteps test, string client, string program)
    {
        async Task<object?> Read(ToolCall call) =>
            (await test.Client.CallAsync(call, client: client)).Require(call.Tool);

        for (var i = 0; i < 5; i++)
        {
            var opened = (await Write(test, client, "document_open", new { path = program })).Require("document_open");
            Require(opened is string path && path == program, "document_open");

            Require(
                (await Read(new DocumentList())).Items().Any(document => document.GetString("path") == program),
                "document_list");

            Require(
                await Read(new DocumentActive()) is string active && active == program,
                "the other client's edit changed the active document");

            var page = await Read(new DocumentRead(program, startLine: 1, lineCount: 20));

            Require(
                page.GetInteger("lineCount") == 20 && page.GetString("text")!.StartsWith("using System"),
                "document_read");

            (await Write(test, client, "document_close", new { path = program })).Require("document_close");
        }
    }

    private static async Task EditRepeatedly(ContractSteps test, string client)
    {
        for (var index = 0; index < 5; index++)
        {
            var editId = (await Write(
                test,
                client,
                "edit_preview",
                new {
                    operation = "insert",
                    path = OtherDocument,
                    line = 1, column = 1, text = $"e{index}\n" })).Require("edit_preview").GetString("editId");

            Require(
                (await test.Client.CallAsync(new EditListPending(), client: client))
                    .Require("edit_list_pending")
                    .Items()
                    .Any(edit =>
                        edit.GetString("editId") == editId),
                "edit_list_pending");

            (await Write(test, client, "edit_approve", new { editId, saveAfterApply = false })).Require("edit_approve");
        }
    }

    /// <summary>Reads for a while and compares every reply. Returns the number of reads.</summary>
    private static async Task<int> ReadRepeatedly(
        ContractSteps test,
        string client,
        string program,
        string solution,
        string text)
    {
        var clock = Stopwatch.StartNew();
        var reads = 0;

        while (clock.Elapsed < ReadingTime)
        {
            Require(
                (await test.Client.CallAsync(new SolutionInfo(), client: client))
                    .Require("solution_info")
                    .GetString("path") == solution,
                "solution_info changed");

            Require(
                (await test.Client.CallAsync(new DocumentRead(program), client: client))
                    .Require("document_read")
                    .GetString("text") == text,
                "document_read changed");

            reads += 2;
        }

        return reads;
    }

    private static async Task Settled(ContractSteps test)
    {
        await Task.Delay(TimeSpan.FromSeconds(1));

        await test.WaitFor("the dropped request to end", async () =>
        {
            await test.Client.RequireIdleAsync();

            return "idle";
        }, seconds: 30);
    }
}
