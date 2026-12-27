using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S12_Inspection;

/// <summary>Call stack, locals and the selected frame.</summary>
public sealed class FrameTests(RunFixture fixture) : InspectionSuite(fixture)
{
    /// <summary>Frames are 1-based; values equal the fixture's deterministic state.</summary>
    [QaCase("S12-001", "Call stack, locals and frame selection", Priority.P0, Fixture.Console,
        Tools = "breakpoint_set debug_get_callstack debug_get_locals debug_select_frame debug_start debug_stop "
            + "debug_wait_for_break startup_project_set")]
    public Task CallStackLocalsAndFrameSelection() => Run(async test =>
    {
        await test.Call(
            new StartupProjectSet("${fx.consoleProject}"),
            expect: "startup project set",
            check: ["ok", "#..projects >= 1"]);

        await test.Call(
            new BreakpointSet("${fx.program}", "${fx.innerLine}", groupName: "${case.group}"),
            expect: "bound",
            check: ["ok", @"$ =~ ${run.line} \d+"],
            capture: ["name"]);

        await test.Call(
            new DebugStart(),
            expect: "running",
            check: ["ok", "..outcome =~ ^(running|stopped)$"]);

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 60),
            expect: "stopped at innerLine in Double, called from Main (i = 0)",
            check:
            [
                "ok",
                "..outcome == stopped",
                "..breakReason == breakpoint",
                "..stopId exists",
                "..frames.[0].location =~ ^${fx.program}:${fx.innerLine}:"
            ],
            capture: ["stopId", "generation", "processId"]);

        await test.Call(
            new DebugGetCallstack(maxFrames: 20, expectedStopId: "${stopId}", expectedGeneration: "${generation}"),
            expect: "1-based frames: frame 1 QaConsole.Program.Double at ${fx.innerLine}, frame 2 "
                + "QaConsole.Program.Main at ${fx.debugLine}; save the Main frame's index (2) as ${callerFrame}",
            check:
            [
                "ok",
                "frames.[0].index == 1",
                "frames.[0].function == QaConsole.Program.Double",
                "frames.[0].location =~ ^${fx.program}:${fx.innerLine}:",
                "frames.[1].index == 2",
                "frames.[1].function == QaConsole.Program.Main",
                "frames.[1].location =~ ^${fx.program}:${fx.debugLine}(:|$)"],
            capture: ["callerFrame", "callerFrame=frames.[1].index"]);

        await test.Call(
            new DebugGetLocals(stackFrame: 1, expectedStopId: "${stopId}", expectedGeneration: "${generation}"),
            expect: "Double's locals: value = 0, doubled = 0",
            check: ["ok", "value == \"0\"", "doubled == \"0\""]);

        await test.Call(
            new DebugSelectFrame("${callerFrame}"),
            expect: "Main selected",
            check: ["ok", "index == 2", "function == QaConsole.Program.Main"]);

        await test.Call(
            new DebugGetLocals(
                stackFrame: "${callerFrame}",
                expectedStopId: "${stopId}",
                expectedGeneration: "${generation}"),
            expect: """Main's locals: counter = 0, name = "qa-fixture", i = 0, hot = 1""",
            check: ["ok", "counter == \"0\"", "name == \"\\\"qa-fixture\\\"\"", "i == \"0\"", "hot == \"1\""]);

        await test.Call(
            new DebugGetLocals(stackFrame: 0, expectedStopId: "${stopId}", expectedGeneration: "${generation}"),
            expect: "invalid_request: stack frames are 1-based",
            check: ["err", "$text ~ 1 or greater"]);

        await test.Call(
            new DebugStop(),
            expect: "design mode",
            check: ["ok", "..mode == dbgDesignMode"]);
    });
}
