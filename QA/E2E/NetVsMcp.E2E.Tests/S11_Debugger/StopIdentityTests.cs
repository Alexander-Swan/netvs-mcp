using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S11_Debugger;

/// <summary>An answer always belongs to the stop it names.</summary>
public sealed class StopIdentityTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>
    /// An identity from an earlier stop never acts on a later one; the rejection leaves the current pause untouched.
    /// </summary>
    [QaCase("S11-004", "Stale stop identity is rejected", Priority.P0, Fixture.Console,
        Tools = "breakpoint_set debug_continue debug_evaluate debug_get_locals debug_run_to debug_start debug_status "
            + "debug_stop debug_wait_for_break startup_project_set")]
    public Task StaleStopIdentityIsRejected() => Run(async test =>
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
            check: ["ok", """..outcome in ["running","stopped"]"""]);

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
            expect: "the next debugLine hit (i = 1); save its identity as ${newStopId} and ${newGeneration}",
            check:
            [
                "ok",
                "..outcome == stopped",
                "..breakReason == breakpoint",
                "..stopId exists",
                "..frames.[0].location =~ ^${fx.program}:${fx.debugLine}:",
                "..stopId != ${stopId}"],
            capture: ["newStopId", "newGeneration"]);

        await test.Call(
            new DebugGetLocals(expectedStopId: "${stopId}", expectedGeneration: "${generation}"),
            expect: "rejected: the setup's stopId (i = 0) is stale; no locals returned",
            check: ["err:stale_debugger_context"]);

        await test.Call(
            new DebugRunTo(
                "${fx.program}",
                "${fx.debugLine2}",
                "${stopId}",
                "${generation}",
                "${processId}",
                timeoutSeconds: 30),
            expect: "rejected as a stale pause (the process id is the current, valid one): the program does not resume",
            check: ["err:stale_debugger_context"]);

        await test.Call(
            new DebugStatus(),
            expect: "still paused at debugLine with stopId ${newStopId}: nothing moved",
            check: ["ok", "mode == dbgBreakMode", "stopId == ${newStopId}"]);

        await test.Call(
            new DebugEvaluate("i", expectedStopId: "${newStopId}", expectedGeneration: "${newGeneration}"),
            expect: "1: the current pause is intact and its own identity works",
            check: ["ok", """expression.["i"] == 1"""]);

        await test.Call(
            new DebugStop(),
            expect: "design mode",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>
    /// debug_status reports an ordinary launch's lifecycle directly; an unknown operationId is rejected, never guessed.
    /// Operation ids from a modal-blocked command are covered by S16-001.
    /// </summary>
    [QaCase("S11-011", "Debug status without and with an operation", Priority.P1, Fixture.Console,
        Tools = "breakpoint_set debug_start debug_status debug_stop debug_wait_for_break startup_project_set")]
    public Task DebugStatusWithoutAndWithAnOperation() => Run(async test =>
    {
        await test.Call(
            new StartupProjectSet("${fx.consoleProject}"),
            expect: "startup project set",
            check: ["ok", "#..projects >= 1"]);

        await test.Call(
            new BreakpointSet("${fx.program}", "${fx.debugLine}", groupName: "${case.group}"),
            expect: "bound",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new DebugStart(),
            expect: "debugger state (mode run or break); no operationId: an ordinary launch is not a pending operation",
            check: ["ok", """..mode in ["dbgRunMode","dbgBreakMode"]""", "..operationId !exists"]);

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 60),
            expect: "stopped at debugLine",
            check:
            [
                "ok",
                "..outcome == stopped",
                "..breakReason == breakpoint",
                "..stopId exists",
                "..frames.[0].location =~ ^${fx.program}:${fx.debugLine}:"
            ],
            capture: ["stopId", "generation"]);

        await test.Call(
            new DebugStatus(),
            expect: "mode break, the same stopId, breakReason breakpoint",
            check: ["ok", "mode == dbgBreakMode", "stopId == ${stopId}", "breakReason == breakpoint"]);

        await test.Call(
            new DebugStatus(operationId: "qa-no-such-operation"),
            expect: "rejected: \"Unknown or expired operationId. Completed operations are retained for 10 minutes…\"",
            check: ["err:invalid_request", "$text ~ Unknown or expired operationId"]);

        await test.Call(
            new DebugStop(),
            expect: "design mode",
            check: ["ok", "..mode == dbgDesignMode"]);

        await test.Call(
            new DebugStatus(),
            expect: "design mode; no pause identity",
            check: ["ok", "mode == dbgDesignMode", "stopId !exists"]);
    });
}
