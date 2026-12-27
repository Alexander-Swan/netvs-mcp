using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S03_Status;

/// <summary>The event stream and its cursors.</summary>
public sealed class EventTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>
    /// Cursor reads are exclusive and ordered; a waiting reader wakes on the build's events; paging loses and repeats
    /// nothing.
    /// </summary>
    /// <remarks>Verified by: build.started/build.completed operation ids against the build.</remarks>
    [QaCase("S03-002", "Event cursor paging and waiting", Priority.P0, Fixture.Console, Area = "data",
        Tools = "build_solution vs_events", VerifiedBy = typeof(BuildEventsCheck))]
    public Task EventCursorPagingAndWaiting() => Run(async test =>
    {
        await test.Call(
            new VsEvents(),
            expect: "the current cursor: epoch and watermark; save them as ${epoch} and ${nextSequence}",
            check: ["ok", "epoch exists", "watermark >= 0", "#events == 0"],
            capture: ["epoch", "nextSequence", "nextSequence=watermark"]);

        await test.Step(
            "from a second MCP client on the same endpoint, start vs_events(epoch=${epoch}, "
                + "afterSequence=${nextSequence}, timeoutSeconds=30) and keep it waiting; record when it started",
            () => test.Session.StartWaitingCall(
                "vs_events",
                new { epoch = "${epoch}", afterSequence = "${nextSequence}", timeoutSeconds = 30 }),
            check: []);

        await test.Call(
            new BuildSolution(waitForBuildToFinish: true),
            expect: "succeeded",
            check: ["ok", "outcome == completed"],
            capture: ["buildOperationId=buildId"]);

        await test.Step(
            "the second client's waiting call returned before its 30 s timeout, right after the build started, with a "
                + "build.started event (sequence ${nextSequence}+1 or later) and requiresReconciliation=false",
            () => test.Session.WaitingCallReturned(timeoutSeconds: 30),
            check:
            [
                "returned == true",
                "ok == true",
                "returnedBeforeTimeout == true",
                "reply.requiresReconciliation != true",
                """reply.events has {"kind":"build.started"}""",
                "reply.events.all*.kind != BuildStarted",
                "reply.events.*.sequence > ${nextSequence}"
            ]);

        await test.Call(
            new VsEvents("${epoch}", "${nextSequence}", maxItems: 1),
            expect: "exactly one event: build.started, with the build's operationId; save its sequence as ${pageEnd}",
            check: ["ok", "#events == 1", "events.[0].kind == build.started", "events.[0].sequence > ${nextSequence}"],
            capture: ["pageEnd", "pageEnd=events.[0].sequence"]);

        await test.Call(
            new VsEvents("${epoch}", "${pageEnd}", maxItems: 1000),
            expect: "(afterSequence = the previous page's last sequence) build.completed with the same operationId, "
                + "then nothing older; sequences strictly increase and no event repeats across the two pages; save "
                + "the last sequence as ${pageEnd}",
            check:
            [
                "ok",
                """events has {"kind":"build.completed"}""",
                """events.all*.kind notin ["BuildStarted","BuildCompleted"]""",
                "events.all*.sequence > ${pageEnd}"],
            capture: ["pageEnd", "pageEnd=events.[-1].sequence"]);

        await test.Call(
            new VsEvents("${epoch}", "${pageEnd}", timeoutSeconds: 0),
            expect: "no events: the cursor is at the end",
            check: ["ok", "#events == 0", "requiresReconciliation != true"]);
    });

    /// <summary>Invalid cursors never return events; the documented reconciliation flag is set instead.</summary>
    [QaCase(
        "S03-003",
        "Stale and ahead event cursors",
        Priority.P1,
        Fixture.Console,
        Area = "data",
        Tools = "vs_events")]
    public Task StaleAndAheadEventCursors() => Run(async test =>
    {
        await test.Call(
            new VsEvents(),
            expect: "the current cursor; save epoch and watermark as ${epoch} and ${watermark}",
            check: ["ok", "epoch exists", "watermark >= 0"],
            capture: ["epoch", "watermark"]);

        await test.Call(
            new VsEvents("stale-epoch", afterSequence: 0),
            expect: "requiresReconciliation=true and no events",
            check: ["ok", "requiresReconciliation == true", "#events == 0"]);

        await test.Call(
            new VsEvents("${epoch}", afterSequence: 999999999),
            expect: "requiresReconciliation=true and no events (ahead of the watermark)",
            check: ["ok", "requiresReconciliation == true", "#events == 0"]);

        await test.Call(
            new VsEvents("${epoch}", "${watermark}"),
            expect: "requiresReconciliation=false; no events",
            check: ["ok", "requiresReconciliation != true", "#events == 0"]);

        await test.Call(
            new VsEvents("${epoch}", -1),
            expect: "rejected: invalid event cursor",
            check: ["err", "$text ~ Invalid event cursor"]);
    });
}
