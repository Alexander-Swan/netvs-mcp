using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S11_Debugger;

/// <summary>Stepping, breaking and running to a line.</summary>
public sealed class SteppingTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>Each step lands on the expected function and line.</summary>
    /// <remarks>Verified by: QaConsole call structure (Main -&gt; Double).</remarks>
    [QaCase("S11-002", "Step into, over, out", Priority.P0, Fixture.Console,
        Tools = "breakpoint_set debug_get_callstack debug_start debug_step debug_stop debug_wait_for_break "
            + "startup_project_set",
        VerifiedBy = typeof(StepLocationsCheck))]
    public Task StepIntoOverOut() => Run(async test =>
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
            new DebugStep("into"),
            expect: "inside Double: top frame QaConsole.Program.Double at its opening line",
            check:
            [
                "ok",
                "..outcome == stopped",
                "..breakReason == stepCompleted",
                "..stopId exists",
                "function == QaConsole.Program.Double",
                @"location =~ ^${fx.program}:\d+:"
            ]);

        await test.Call(
            new DebugStep("over"),
            expect: "top frame Double at innerLine (${fx.innerLine})",
            check:
            [
                "ok",
                "..outcome == stopped",
                "..breakReason == stepCompleted",
                "..stopId exists",
                "function == QaConsole.Program.Double",
                "location =~ ^${fx.program}:${fx.innerLine}:"
            ]);

        await test.Call(
            new DebugStep("out"),
            expect: "back in Main at debugLine (${fx.debugLine}), the call not yet assigned",
            check:
            [
                "ok",
                "..outcome == stopped",
                "..breakReason == stepCompleted",
                "..stopId exists",
                "function == QaConsole.Program.Main",
                "location =~ ^${fx.program}:${fx.debugLine}:"
            ]);

        await test.Call(
            new DebugGetCallstack(maxFrames: 5),
            expect: "frame 1 is Main; no Double frame",
            check:
            [
                "ok",
                "frames.[0].function == QaConsole.Program.Main",
                "frames.[0].location =~ ^${fx.program}:${fx.debugLine}:",
                "frames.all*.function != QaConsole.Program.Double"]);

        await test.Call(
            new DebugStop(),
            expect: "design mode",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>
    /// Break All pauses the running program; run-to resumes once and stops exactly at the requested line, leaving no
    /// breakpoint.
    /// </summary>
    /// <remarks>Verified by: QaTp independent record (one visit) and the evaluated i.</remarks>
    [QaCase("S11-003", "Break all and run-to", Priority.P0, Fixture.Tracepoints,
        Tools = "breakpoint_list debug_break debug_continue debug_evaluate debug_get_mode debug_run_to debug_start "
            + "debug_status startup_project_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task BreakAllAndRunTo() => Run(async test =>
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
            new DebugBreak(),
            expect: "paused; breakReason manualPause; save the pause identity",
            check: ["ok", "..outcome == stopped", "..breakReason == manualPause", "..stopId exists"],
            capture: ["stopId", "generation", "processId"]);

        await test.Call(
            new DebugGetMode(),
            expect: "break",
            check: ["ok", "$ == dbgBreakMode"]);

        await test.Step(
            "append the line `run 1` to ${fx.gate} while the program is paused (it reads the gate only after it "
                + "resumes)",
            () => test.Gate.Send("run 1"));

        await test.Call(
            new DebugRunTo(
                "${fx.program}",
                "${fx.tpLine}",
                "${stopId}",
                "${generation}",
                "${processId}",
                timeoutSeconds: 30),
            expect: "stopped at ${fx.program}:${fx.tpLine} with a new stopId; the same processId",
            check:
            [
                "ok",
                "outcome == reachedLocation",
                "hitLocation =~ ^${fx.program}:${fx.tpLine}:",
                "..stopId != ${stopId}"
            ],
            capture: ["stopId", "generation"]);

        await test.Call(
            new DebugEvaluate("i", expectedStopId: "${stopId}", expectedGeneration: "${generation}"),
            expect: "0: the first visit of the batch",
            check: ["ok", """expression.["i"] == 0"""]);

        await test.Call(
            new BreakpointList(),
            expect: "no point left: run-to removed its temporary breakpoint",
            check: ["ok", "$text !~ QaTp/Program.cs"]);

        await test.Call(
            new DebugContinue(timeoutSeconds: 0),
            expect: "running",
            check: ["ok", "..outcome == running"]);

        await test.Step(
            "wait for the batch's `batch-end` record in ${fx.oracleGlob}: exactly one visit, i = 0",
            () => test.Gate.BatchEnds(),
            check: ["visits == 1", "i == [0]"]);

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });
}
