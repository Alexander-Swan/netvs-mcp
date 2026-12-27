using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S13_Breakpoints;

/// <summary>Breakpoints that wait for another one.</summary>
public sealed class DependencyTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>
    /// The dependent never fires before its prerequisite is hit, fires in the triggering iteration, and rearms on the
    /// next prerequisite hit (i=5).
    /// </summary>
    /// <remarks>
    /// Verified by: Evaluated i at each stop against the QaConsole loop (debugLine precedes debugLine2 in every
    /// iteration).
    /// </remarks>
    [DependsOnLanguage]
    [QaCase("S13-006", "Dependencies and diagnostics", Priority.P1, Fixture.Console,
        Tools = "breakpoint_list breakpoint_set debug_continue debug_evaluate debug_start debug_stop "
            + "debug_wait_for_break startup_project_set",
        VerifiedBy = typeof(DependentStopCheck))]
    public Task DependenciesAndDiagnostics() => Run(async test =>
    {
        await test.Call(
            new StartupProjectSet("${fx.consoleProject}"),
            expect: "startup project set",
            check: ["ok", "#..projects >= 1"]);

        await test.Call(
            new BreakpointSet(
                "${fx.program}",
                "${fx.debugLine}",
                condition: "i == 3 || i == 5",
                groupName: "${case.group}"),
            expect: "the stopping prerequisite, bound; save its name as ${prereq}",
            check: ["ok", @"$ =~ ${run.line} \d+"],
            capture: ["prereq", "prereq=$"]);

        await test.Call(
            new BreakpointSet(
                "${fx.program}",
                "${fx.debugLine2}",
                dependsOnBreakpointName: "${prereq}",
                groupName: "${case.group}"),
            expect: "the dependent, bound",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new BreakpointList(),
            expect: "the dependent reports dependsOnBreakpointName ${prereq}, dependencyEnforced true and no "
                + "dependencyError",
            check:
            [
                "ok",
                "$.[?dependsOnBreakpointName=${prereq}].dependencyEnforced == true",
                "$.[?dependsOnBreakpointName=${prereq}].dependencyError !exists"
            ]);

        await test.Call(
            new DebugStart(),
            expect: "running",
            check: ["ok", "..outcome =~ ^(running|stopped)$"]);

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 30),
            expect: "the FIRST stop is the prerequisite at debugLine: the dependent at debugLine2 did not stop in "
                + "iterations 0..2, although it is unconditional",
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
            expect: "3",
            check: ["ok", """expression.["i"] == 3"""]);

        await test.Call(
            new DebugContinue(),
            expect: "stopped at debugLine2 in the same iteration",
            check: ["ok", "outcome == stopped", "location =~ ^${fx.program}:${fx.debugLine2}:"]);

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 30),
            expect: "the dependent stops at debugLine2 in the same iteration",
            check:
            [
                "ok",
                "..outcome == stopped",
                "..breakReason == breakpoint",
                "..stopId exists",
                "..frames.[0].location =~ ^${fx.program}:${fx.debugLine2}:"
            ],
            capture: ["stopId", "generation"]);

        await test.Call(
            new DebugEvaluate("i", expectedStopId: "${stopId}", expectedGeneration: "${generation}"),
            expect: "3: the dependent was enabled by the prerequisite's hit",
            check: ["ok", """expression.["i"] == 3"""]);

        await test.Call(
            new BreakpointList(),
            expect: "after the trigger: the dependent is still enforced, with no dependencyError",
            check:
            [
                "ok",
                "$.[?dependsOnBreakpointName=${prereq}].dependencyEnforced == true",
                "$.[?dependsOnBreakpointName=${prereq}].dependencyError !exists"
            ]);

        await test.Call(
            new DebugContinue(),
            expect: "stopped at the prerequisite again (i = 5)",
            check: ["ok", "outcome == stopped", "location =~ ^${fx.program}:${fx.debugLine}:"]);

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 30),
            expect: "the prerequisite stops again at i=5; no dependent stop occurred at i=4",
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
            expect: "5: another prerequisite hit rearms the native dependency",
            check: ["ok", """expression.["i"] == 5"""]);

        await test.Call(
            new DebugContinue(),
            expect: "stopped at debugLine2 (i = 5)",
            check: ["ok", "outcome == stopped", "location =~ ^${fx.program}:${fx.debugLine2}:"]);

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 30),
            expect: "the rearmed dependent stops at debugLine2 at i=5",
            check:
            [
                "ok",
                "..outcome == stopped",
                "..breakReason == breakpoint",
                "..stopId exists",
                "..frames.[0].location =~ ^${fx.program}:${fx.debugLine2}:"
            ],
            capture: ["stopId", "generation"]);

        await test.Call(
            new DebugEvaluate("i", expectedStopId: "${stopId}", expectedGeneration: "${generation}"),
            expect: "5: the dependent fires after the second prerequisite hit",
            check: ["ok", """expression.["i"] == 5"""]);

        await test.Call(
            new DebugStop(),
            expect: "design mode",
            check: ["ok", "..mode == dbgDesignMode"]);

        await test.Call(
            new BreakpointSet(
                "${fx.program}",
                "${fx.hotLine}",
                dependsOnBreakpointName: "NoSuchBreakpoint-s13006",
                groupName: "${case.group}"),
            expect: "rejected: the prerequisite name must identify exactly one breakpoint",
            check: ["err:invalid_request", "$text ~ prerequisite", "$text ~ exactly one"]);

        await test.Call(
            new BreakpointList(),
            expect: "no point at hotLine: the rejected dependent left nothing behind",
            check: ["ok", "$text !~ Program.cs:${fx.hotLine}:"]);
    });
}
