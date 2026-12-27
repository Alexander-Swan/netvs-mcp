using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S02_Sessions;

/// <summary>Launching, closing and pausing a session.</summary>
public sealed class SessionLifecycleTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>Only the launched instance closes; pre-existing sessions stay.</summary>
    /// <remarks>Verified by: OS process list before/after.</remarks>
    [QaCase("S02-004", "Launch and close an owned instance", Priority.P0, Fixture.None,
        Tools = "vs_close_instance vs_launch_instance vs_list_sessions", VerifiedBy = typeof(LaunchedInstanceCheck))]
    public Task LaunchAndCloseAnOwnedInstance() => Run(async test =>
    {
        await test.Call(
            new VsLaunchInstance(experimental: true, timeoutSeconds: 180),
            expect: "returns the owned sessionId as a string",
            check: ["ok", @"$ =~ ^vs-\d+$"],
            capture: ["ownedLaunchSessionId"]);

        await test.Call(
            new VsListSessions(),
            expect: "new session registered; the owned test session is still there",
            check:
            [
                "ok",
                """$ has {"sessionId":"${ownedLaunchSessionId}"}""",
                """$ has {"sessionId":"${run.sessionId}"}"""
            ]);

        await test.Call(
            new VsCloseInstance(timeoutSeconds: 60, sessionId: "${ownedLaunchSessionId}"),
            expect: "exitObserved true; only the launched instance exits",
            check: ["ok", "..exitObserved == true", "..outcome == exited"]);

        await test.Call(
            new VsListSessions(),
            expect: "the launched session is gone; the owned test session remains",
            check: ["ok", "$.*.sessionId !~ ${ownedLaunchSessionId}", """$ has {"sessionId":"${run.sessionId}"}"""]);
    });

    /// <summary>A foreign or invalid token never closes VS.</summary>
    [QaCase("S02-005", "Close with a wrong ownership token", Priority.P0, Fixture.Console,
        Tools = "vs_close_instance vs_list_sessions")]
    public Task CloseWithAWrongOwnershipToken() => Run(async test =>
    {
        await test.Call(
            new VsCloseInstance("not-a-token"),
            expect: "rejected",
            check: ["err", "$text ~ Unknown ownershipToken"]);

        await test.Call(
            new VsListSessions(),
            expect: "the owned test session is still registered",
            check: ["ok", """$ has {"sessionId":"${run.sessionId}"}"""]);
    });

    /// <summary>Pausing blocks or flags automation as documented and resuming restores it.</summary>
    [QaCase("S02-006", "Pause and resume session automation", Priority.P1, Fixture.Console,
        Tools = "session_automation_control solution_info startup_project_set")]
    public Task PauseAndResumeSessionAutomation() => Run(async test =>
    {
        await test.Call(
            new SessionAutomationControl(paused: true),
            expect: "paused",
            check: ["ok", "$ == true"]);

        await test.Call(
            new SolutionInfo(),
            expect: "documented paused behavior: reads still work while automation is paused",
            check: ["ok", "..name == QaFull"]);

        await test.Call(
            new StartupProjectSet("QaConsole"),
            expect: "documented paused behavior: a mutation is refused while paused",
            check: ["err:mutation_conflict"]);

        await test.Call(
            new SessionAutomationControl(paused: false),
            expect: "resumed",
            check: ["ok", "$ == true"]);

        await test.Call(
            new StartupProjectSet("QaConsole"),
            expect: "mutations work again",
            check: ["ok"]);
    });
}
