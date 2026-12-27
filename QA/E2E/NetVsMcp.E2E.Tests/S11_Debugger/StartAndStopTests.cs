using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S11_Debugger;

/// <summary>Starting, restarting and ending a debug session.</summary>
public sealed class StartAndStopTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>Stops exactly at the bound line.</summary>
    /// <remarks>Verified by: debug_source_evidence and the program's own log.</remarks>
    [QaCase("S11-001", "Start, break at breakpoint, continue, stop", Priority.P0, Fixture.Console,
        Tools = "breakpoint_set debug_continue debug_get_mode debug_start debug_status debug_stop "
            + "debug_wait_for_break startup_project_set",
        VerifiedBy = typeof(LoadedSourceCheck))]
    public Task StartBreakAtBreakpointContinueStop() => Run(async test =>
    {
        await test.Call(
            new BreakpointSet("${fx.program}", "${fx.debugLine}", groupName: "${case.group}"),
            expect: "bound",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new StartupProjectSet("${fx.consoleProject}"),
            expect: "startup project set",
            check: ["ok", "#..projects >= 1"]);

        await test.Call(
            new DebugStart(),
            expect: "running",
            check: ["ok", """..outcome in ["running","stopped"]"""]);

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 60),
            expect: "stopId, generation, processId",
            check:
            [
                "ok",
                "..outcome == stopped",
                "..breakReason == breakpoint",
                "..stopId exists",
                "..frames.[0].location =~ ^${fx.program}:${fx.debugLine}:",
                "..generation >= 1"],
            capture: ["stopId", "generation", "processId"]);

        await test.Call(
            new DebugGetMode(),
            expect: "break",
            check: ["ok", "$ == dbgBreakMode"]);

        await test.Call(
            new DebugStatus(),
            expect: "stopped at the breakpoint line",
            check: ["ok", "mode == dbgBreakMode", "breakReason == breakpoint", "stopId == ${stopId}"]);

        await test.Call(
            new DebugContinue(timeoutSeconds: 0),
            expect: "running",
            check: ["ok", "..outcome == running"]);

        await test.Call(
            new DebugStop(),
            expect: "design mode",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>A restarted session pauses again at the case's breakpoint and accepts continue and stop.</summary>
    [QaCase("S11-005", "Restart keeps a controllable session", Priority.P0, Fixture.Console,
        Tools = "breakpoint_set debug_continue debug_evaluate debug_restart debug_start debug_stop "
            + "debug_wait_for_break startup_project_set")]
    public Task RestartKeepsAControllableSession() => Run(async test =>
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
            capture: ["stopId", "generation", "processId", "firstGeneration=..generation", "firstPid=@processId"]);

        await test.Call(
            new DebugRestart(),
            expect: "accepted; the old process ${processId} ends",
            check: ["ok", """..outcome in ["running","stopped","restarted"]""", "..generation > ${firstGeneration}"]);

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 60),
            expect: "stopped at debugLine again (the case's breakpoint persists) with a generation higher than "
                + "${generation} and a processId different from ${processId}; save them",
            check:
            [
                "ok",
                "..outcome == stopped",
                "..breakReason == breakpoint",
                "..stopId exists",
                "..frames.[0].location =~ ^${fx.program}:${fx.debugLine}:",
                "..generation > ${firstGeneration}"],
            capture: ["stopId", "generation", "processId"]);

        await test.Call(
            new DebugEvaluate("i", expectedStopId: "${stopId}", expectedGeneration: "${generation}"),
            expect: "0: a fresh process",
            check: ["ok", """expression.["i"] == 0"""]);

        await test.Call(
            new DebugContinue(),
            expect: "stopped at the next hit (i = 1) in the restarted process",
            check: ["ok", "outcome == stopped", "location =~ ^${fx.program}:${fx.debugLine}:"]);

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 30),
            expect: "the next hit (i = 1) in the restarted process",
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
            new DebugEvaluate("i", expectedStopId: "${stopId}", expectedGeneration: "${generation}"),
            expect: "1",
            check: ["ok", """expression.["i"] == 1"""]);

        await test.Call(
            new DebugStop(),
            expect: "design mode",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>The program runs to completion without the debugger.</summary>
    /// <remarks>Verified by: QaConsole independent record (start, 20 visits, end).</remarks>
    [QaCase("S11-006", "Start without debugging", Priority.P1, Fixture.Console,
        Tools = "debug_get_mode debug_start_without_debugging process_list_debugged process_list_local "
            + "startup_project_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task StartWithoutDebugging() => Run(async test =>
    {
        await test.Call(
            new StartupProjectSet("${fx.consoleProject}"),
            expect: "startup project set",
            check: ["ok", "#..projects >= 1"]);

        await test.Call(
            new DebugStartWithoutDebugging(),
            expect: "success: QaConsole started outside the debugger",
            check: ["ok", "$ > 0"]);

        await test.Step(
            "a new `start` record in ${fx.consoleOracle}; save its pid as ${appPid}",
            () => test.Records.Started("${fx.consoleOracle}", "appPid"),
            check: ["pid > 0"]);

        await test.Call(
            new ProcessListLocal(),
            expect: "QaConsole with id ${appPid}, not marked isBeingDebugged",
            check: ["ok", """$ has {"id":${appPid}}""", "$.[?id=${appPid}].isBeingDebugged != true"]);

        await test.Call(
            new ProcessListDebugged(),
            expect: "does not contain ${appPid}",
            check: ["ok", "$.all*.id != ${appPid}"]);

        await test.Call(
            new DebugGetMode(),
            expect: "design mode: no debug session",
            check: ["ok", "$ == dbgDesignMode"]);

        await test.Step(
            "within 10 s the independent record has this run's `end` record (20 visits) and pid ${appPid} has exited",
            () => test.Records.EndedWithVisits("${fx.consoleOracle}", "appPid", visits: 20, seconds: 10),
            check: ["visits == 20", "exited == true"]);
    });

    /// <summary>
    /// Wrong-state calls are rejected without side effects. debug_stop in design mode is REG-028 (open).
    /// </summary>
    [QaCase("S11-010", "Debugger operations in design mode", Priority.P1, Fixture.Console,
        Tools = "debug_continue debug_get_mode debug_step")]
    public Task DebuggerOperationsInDesignMode() => Run(async test =>
    {
        await test.Call(
            new DebugGetMode(),
            expect: "design mode (the precondition this case tests)",
            check: ["ok", "$ == dbgDesignMode"]);

        await test.Call(
            new DebugContinue(),
            expect: "rejected: the debugger is not running",
            check: ["err:invalid_request", "$text ~ must be paused"]);

        await test.Call(
            new DebugStep("over"),
            expect: "rejected: the debugger is not running",
            check: ["err:invalid_request", "$text =~ (?i)(must be paused|not (running|paused|in break))"]);

        await test.Call(
            new DebugGetMode(),
            expect: "still design mode: nothing was started",
            check: ["ok", "$ == dbgDesignMode"]);
    });

    /// <summary>The new session is fully controllable.</summary>
    /// <remarks>Verified by: debug_get_mode.</remarks>
    [QaCase("REG-019", "Start immediately after stop", Priority.P0, Fixture.Console,
        Tools = "breakpoint_group_remove breakpoint_set debug_continue debug_start debug_stop debug_wait_for_break "
            + "startup_project_set",
        VerifiedBy = typeof(ProgramEndedCheck), Suite = "S11")]
    public Task StartImmediatelyAfterStop() => Run(async test =>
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
            expect: "running",
            check: ["ok", "..outcome =~ ^(running|stopped)$"]);

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 30),
            expect: "stopped",
            check:
            [
                "ok",
                "..outcome == stopped",
                "..breakReason == breakpoint",
                "..stopId exists",
                "..frames.[0].location =~ ^${fx.program}:${fx.debugLine}:"
            ]);

        await test.Call(
            new DebugStop(),
            expect: "design mode",
            check: ["ok", "..mode == dbgDesignMode"]);

        await test.Call(
            new DebugStart(),
            expect: "running (started right after the stop)",
            check: ["ok", """..outcome in ["running","stopped"]"""]);

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 30),
            expect: "stopped at debugLine in the new process",
            check:
            [
                "ok",
                "..outcome == stopped",
                "..breakReason == breakpoint",
                "..stopId exists",
                "..frames.[0].location =~ ^${fx.program}:${fx.debugLine}:"
            ]);

        await test.Call(
            new DebugContinue(),
            expect: "stopped at the next iteration",
            check: ["ok", "outcome == stopped", "location =~ ^${fx.program}:${fx.debugLine}:"]);

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 30),
            expect: "stopped again (next iteration)",
            check:
            [
                "ok",
                "..outcome == stopped",
                "..breakReason == breakpoint",
                "..stopId exists",
                "..frames.[0].location =~ ^${fx.program}:${fx.debugLine}:"
            ]);

        await test.Call(
            new DebugStop(),
            expect: "accepted; design mode",
            check: ["ok", "..mode == dbgDesignMode"]);

        await test.Call(
            new BreakpointGroupRemove("${case.group}"),
            expect: "the case's point removed",
            check: ["ok", "$ == 1"]);
    });

    /// <summary>
    /// Stopping with nothing to stop succeeds and reports the design-mode state, as build_cancel does with no build.
    /// </summary>
    /// <remarks>Verified by: Response.</remarks>
    [QaCase("REG-028", "debug_stop in design mode", Priority.P0, Fixture.Console,
        Tools = "debug_status debug_stop", VerifiedBy = typeof(ProgramEndedCheck), Suite = "S11")]
    public Task DebugStopInDesignMode() => Run(async test =>
    {
        await test.Call(
            new DebugStatus(),
            expect: "design mode",
            check: ["ok", "..mode == dbgDesignMode"]);

        await test.Call(
            new DebugStop(),
            expect: "success: mode dbgDesignMode, outcome idle or exited (nothing to stop)",
            check: ["ok", "..mode == dbgDesignMode", "..outcome =~ ^(idle|exited)$"]);

        await test.Call(
            new DebugStop(),
            expect: "the same no-op result again",
            check: ["ok", "..mode == dbgDesignMode", "..outcome =~ ^(idle|exited)$"]);
    });
}
