using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S12_Inspection;

/// <summary>Snapshots and waiting for a break.</summary>
public sealed class SnapshotTests(RunFixture fixture) : InspectionSuite(fixture)
{
    /// <summary>Snapshot and wait-for-break return exactly the requested sections of the current pause.</summary>
    [QaCase("S12-009", "Snapshot and wait-for-break include sets while paused", Priority.P1, Fixture.Console,
        Tools = "breakpoint_set debug_snapshot debug_start debug_status debug_stop debug_wait_for_break "
            + "startup_project_set")]
    public Task SnapshotAndWaitForBreakIncludeSetsWhilePaused() => Run(async test =>
    {
        await test.Call(
            new StartupProjectSet("${fx.consoleProject}"),
            expect: "startup project set",
            check: ["ok", "#..projects >= 1"]);

        await test.Call(
            new BreakpointSet("${fx.program}", "${fx.debugLine}", groupName: "${case.group}"),
            expect: "bound",
            check: ["ok", @"$ =~ ${run.line} \d+"],
            capture: ["name"]);

        await test.Call(
            new DebugStart(),
            expect: "running",
            check: ["ok", "..outcome =~ ^(running|stopped)$"]);

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 60),
            expect: "stopped at debugLine in Main (i = 0)",
            check:
            [
                "ok",
                "..outcome == stopped",
                "..breakReason == breakpoint",
                "..stopId exists",
                "..frames.[0].location =~ ^${fx.program}:${fx.debugLine}:"
            ],
            capture: ["stopId", "generation", "processId"]);

        await test.Call(
            new DebugSnapshot(
                include: new[] { "callstack", "locals", "threads" },
                watchExpressions: new[] { "counter" },
                expectedStopId: "${stopId}",
                expectedGeneration: "${generation}"),
            expect: "requested sections only",
            check:
            [
                "ok",
                "state.stopId == ${stopId}",
                "callStack exists",
                "locals exists",
                "threads exists",
                "watch exists",
                "breakpoints !exists",
                "modules !exists",
                "parallelStacks !exists"]);

        await test.Call(
            new DebugWaitForBreak(
                timeoutSeconds: 5,
                new[] { "locals" },
                expectedStopId: "${stopId}",
                expectedGeneration: "${generation}"),
            expect: "returns the existing pause at once (it never resumes): same stopId and generation; locals only, "
                + "no call stack",
            check:
            [
                "ok",
                "state.stopId == ${stopId}",
                "state.generation == ${generation}",
                "locals exists",
                "callStack !exists"
            ]);

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 5, Array.Empty<string>()),
            expect: "state only: the same stop, no sections",
            check: ["ok", "state.stopId == ${stopId}", "locals !exists", "callStack !exists", "threads !exists"]);

        await test.Call(
            new DebugStatus(),
            expect: "still paused at the same stopId",
            check: ["ok", "mode == dbgBreakMode", "stopId == ${stopId}"]);

        await test.Call(
            new DebugStop(),
            expect: "design mode",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>Expansion handles and tokens from an old stop fail; the current stop's work.</summary>
    [QaCase("S12-011", "Tokens are not reused after resume", Priority.P0, Fixture.Console,
        Tools = "breakpoint_set debug_continue debug_evaluate debug_expand debug_start debug_stop "
            + "debug_wait_for_break startup_project_set")]
    public Task TokensAreNotReusedAfterResume() => Run(async test =>
    {
        await test.Call(
            new StartupProjectSet("${fx.consoleProject}"),
            expect: "startup project set",
            check: ["ok", "#..projects >= 1"]);

        await test.Call(
            new BreakpointSet("${fx.program}", "${fx.debugLine}", groupName: "${case.group}"),
            expect: "bound",
            check: ["ok", @"$ =~ ${run.line} \d+"],
            capture: ["name"]);

        await test.Call(
            new DebugStart(),
            expect: "running",
            check: ["ok", "..outcome =~ ^(running|stopped)$"]);

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 60),
            expect: "stopped at debugLine in Main (i = 0)",
            check:
            [
                "ok",
                "..outcome == stopped",
                "..breakReason == breakpoint",
                "..stopId exists",
                "..frames.[0].location =~ ^${fx.program}:${fx.debugLine}:"
            ],
            capture: ["stopId", "generation", "processId"]);

        await test.Call(
            new DebugContinue(),
            expect: "stopped at the next hit (i = 1)",
            check: ["ok", "outcome == stopped", "location =~ ^${fx.program}:${fx.debugLine}:"]);

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 30),
            expect: "the next debugLine hit (i = 1) with a new stopId; save it as ${newStopId}",
            check:
            [
                "ok",
                "..outcome == stopped",
                "..breakReason == breakpoint",
                "..stopId exists",
                "..frames.[0].location =~ ^${fx.program}:${fx.debugLine}:",
                "..stopId != ${stopId}"],
            capture: ["newStopId"]);

        await test.Call(
            new DebugExpand("items", "${stopId}", "${generation}", allowFunctionEvaluation: true),
            expect: "rejected: the setup's stopId is stale; no children returned",
            check: ["err:stale_debugger_context"]);

        await test.Call(
            new DebugEvaluate("i", expectedStopId: "${stopId}", expectedGeneration: "${generation}"),
            expect: "rejected: stale stopId",
            check: ["err:stale_debugger_context"]);

        await test.Call(
            new DebugEvaluate("i", expectedStopId: "${newStopId}"),
            expect: "1: the current stop's token works",
            check: ["ok", """expression.["i"] == 1"""]);

        await test.Call(
            new DebugStop(),
            expect: "design mode",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>A wait with no reachable stop times out without changing execution.</summary>
    /// <remarks>Verified by: QaTp independent record: no visits while waiting.</remarks>
    [QaCase("S12-013", "wait-for-break timeout while running", Priority.P1, Fixture.Tracepoints,
        Tools = "breakpoint_list debug_start debug_status debug_wait_for_break startup_project_set",
        VerifiedBy = typeof(IdleWhileWaitingCheck))]
    public Task WaitForBreakTimeoutWhileRunning() => Run(async test =>
    {
        await test.Call(
            new BreakpointList(),
            expect: "no breakpoints or tracepoints in QaTp/Program.cs",
            check: ["ok", "$text !~ QaTp/Program.cs"]);

        await test.Gate.Create();

        await test.Call(
            new StartupProjectSet("${fx.tpProject}"),
            expect: "startup project set",
            check: ["ok", "#..projects >= 1"]);

        await test.Call(
            new DebugStart(),
            expect: "outcome running",
            check: ["ok", "..outcome =~ ^(running|stopped)$"],
            capture: ["generation"]);

        await test.Gate.WaitReady();

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 2),
            expect: "after about 2 s: a timeout, not a stop; the debugger state is preserved (running) and inspection "
                + "is reported unavailable",
            check: ["ok", "..outcome == timedOut", "..mode == dbgRunMode"]);

        await test.Call(
            new DebugStatus(),
            expect: "running; generation unchanged",
            check: ["ok", "mode == dbgRunMode", "generation == ${generation}"]);

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });
}
