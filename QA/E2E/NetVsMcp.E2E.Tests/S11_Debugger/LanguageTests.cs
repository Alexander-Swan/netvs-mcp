using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S11_Debugger;

/// <summary>Debugging Visual Basic, F# and C++.</summary>
public sealed class LanguageTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>The VB engine stops at its line and evaluates VB expressions.</summary>
    [QaCase("S11-012", "VB debugging", Priority.P1, Fixture.VisualBasic,
        Tools = "breakpoint_set debug_evaluate debug_start debug_stop debug_wait_for_break startup_project_set")]
    public Task VBDebugging() => Run(async test =>
    {
        await test.Call(
            new StartupProjectSet("${fx.vbProject}"),
            expect: "startup project set",
            check: ["ok", "#..projects >= 1"]);

        await test.Call(
            new BreakpointSet("${fx.vbFile}", "${fx.vbLoopLine}", groupName: "${case.group}"),
            expect: "bound",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Step(
            "create ${fx.vbGate} if missing (gated mode)",
            () => test.Gate.CreateFile());

        await test.Call(
            new DebugStart(),
            expect: "running",
            check: ["ok", "..outcome =~ ^(running|stopped)$"]);

        await test.Step(
            "wait for the `ready` record in ${fx.vbOracleGlob}, then append `run 1` to ${fx.vbGate}",
            () => test.Gate.ReadyThenSend("run 1"));

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 60),
            expect: "stopped at ${fx.vbFile}:${fx.vbLoopLine}",
            check:
            [
                "ok",
                "..outcome == stopped",
                "..breakReason == breakpoint",
                "..stopId exists",
                "..frames.[0].location =~ ^${fx.vbFile}:${fx.vbLoopLine}:"
            ],
            capture: ["stopId", "generation"]);

        await test.Call(
            new DebugEvaluate("items.Count", expectedStopId: "${stopId}", expectedGeneration: "${generation}"),
            expect: "VB evaluation: the List(Of Integer) count",
            check: ["ok", """expression.["items.Count"] =~ ^\d+$"""]);

        await test.Call(
            new DebugStop(),
            expect: "design mode",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>The F# engine stops at its line and evaluates its locals.</summary>
    [QaCase("S11-013", "F# debugging", Priority.P1, Fixture.FSharp,
        Tools = "breakpoint_set debug_evaluate debug_start debug_stop debug_wait_for_break startup_project_set")]
    public Task FDebugging() => Run(async test =>
    {
        await test.Call(
            new StartupProjectSet("${fx.fsProject}"),
            expect: "startup project set",
            check: ["ok", "#..projects >= 1"]);

        await test.Call(
            new BreakpointSet("${fx.fsFile}", "${fx.fsLine}", groupName: "${case.group}"),
            expect: "bound",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new DebugStart(),
            expect: "running",
            check: ["ok", "..outcome =~ ^(running|stopped)$"]);

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 60),
            expect: "stopped at ${fx.fsFile}:${fx.fsLine} with i = 0",
            check:
            [
                "ok",
                "..outcome == stopped",
                "..breakReason == breakpoint",
                "..stopId exists",
                "..frames.[0].location =~ ^${fx.fsFile}:${fx.fsLine}:"
            ],
            capture: ["stopId", "generation"]);

        await test.Call(
            new DebugEvaluate("total", expectedStopId: "${stopId}", expectedGeneration: "${generation}"),
            expect: "0 (F# mutable local)",
            check: ["ok", """expression.["total"] == 0"""]);

        await test.Call(
            new DebugStop(),
            expect: "design mode",
            check: ["ok", "..mode == dbgDesignMode"]);
    });
}
