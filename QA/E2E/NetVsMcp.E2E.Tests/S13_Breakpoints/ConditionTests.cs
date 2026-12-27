using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S13_Breakpoints;

/// <summary>Conditions and hit counts.</summary>
public sealed class ConditionTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>
    /// Exactly two stops: debugLine at i = 3 and debugLine2 at i = 4 (its 5th hit); none before, between or after.
    /// </summary>
    /// <remarks>
    /// Verified by: QaConsole independent record (visit records i = 0..19) and the evaluated i at each stop.
    /// </remarks>
    [QaCase("S13-002", "Condition and hit count", Priority.P0, Fixture.Console,
        Tools = "breakpoint_list breakpoint_set debug_continue debug_evaluate debug_get_mode debug_start "
            + "debug_wait_for_break startup_project_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task ConditionAndHitCount() => Run(async test =>
    {
        await test.Call(
            new StartupProjectSet("${fx.consoleProject}"),
            expect: "startup project set",
            check: ["ok", "#..projects >= 1"]);

        await test.Call(
            new BreakpointSet("${fx.program}", "${fx.debugLine}", condition: "i == 3", groupName: "${case.group}"),
            expect: "bound",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new BreakpointSet(
                "${fx.program}",
                "${fx.debugLine2}",
                hitCount: 5,
                hitCountType: "equals",
                groupName: "${case.group}"),
            expect: "bound",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new BreakpointList(),
            expect: "the first has condition `i == 3` and no hitCount/hitCountType; the second has hitCount 5, "
                + "hitCountType equals",
            check:
            [
                "ok",
                """$ has {"condition":"i == 3"}""",
                """$ has {"hitCount":5,"hitCountType":"equals"}""",
                "$.[?condition=i == 3].hitCount !exists",
                "$.[?condition=i == 3].hitCountType !exists"]);

        await test.Call(
            new DebugStart(),
            expect: "running",
            check: ["ok", "..outcome =~ ^(running|stopped)$"]);

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 30),
            expect: "the FIRST stop is at debugLine; nothing stopped for i = 0..2",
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
            expect: "3: the condition filtered iterations 0..2",
            check: ["ok", """expression.["i"] == 3"""]);

        await test.Call(
            new DebugContinue(),
            expect: "stopped at debugLine2 (its 5th hit)",
            check: ["ok", "outcome == stopped", "location =~ ^${fx.program}:${fx.debugLine2}:"]);

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 30),
            expect: "the next stop is at debugLine2 (its 5th hit)",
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
            expect: "4: debugLine2's fifth hit, iterations 0..3 passed without a stop",
            check: ["ok", """expression.["i"] == 4"""]);

        await test.Call(
            new DebugContinue(timeoutSeconds: 0),
            expect: "running",
            check: ["ok", "..outcome == running"]);

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 15),
            expect: "no further stop: the program runs i = 5..19 and exits (a timeout or an ended session, never a "
                + "stop)",
            check: ["..breakReason !~ breakpoint", "..outcome != stopped"]);

        await test.Step(
            "${fx.consoleOracle} has its `end` record with 20 visit records (i = 0..19): no iteration was skipped "
                + "while filtering",
            () => test.Records.HasEveryVisit("${fx.consoleOracle}", visits: 20));

        await test.Call(
            new DebugGetMode(),
            expect: "design mode: the program ended",
            check: ["ok", "$ == dbgDesignMode", "poll:20"]);
    });

    /// <summary>Only breakpoints with a condition report it, by name.</summary>
    /// <remarks>Verified by: breakpoint_list.</remarks>
    [QaCase("REG-016", "No hit-count type without a condition", Priority.P0, Fixture.Console,
        Tools = "breakpoint_list breakpoint_set", VerifiedBy = typeof(HitConditionNamedCheck), Suite = "S13")]
    public Task NoHitCountTypeWithoutACondition() => Run(async test =>
    {
        await test.Call(
            new BreakpointSet("${fx.program}", "${fx.debugLine}", groupName: "${case.group}"),
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new BreakpointList(),
            expect: "no hitCount/hitCountType fields",
            check: ["ok", "$text !~ hitCount"]);
    });
}
