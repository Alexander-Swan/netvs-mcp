using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S19_Languages;

/// <summary>Programs and tests under other cultures.</summary>
public sealed class CultureTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>
    /// Debuggee formatting follows its own culture; protocol values stay invariant; group names use ordinal casing.
    /// </summary>
    /// <remarks>Verified by: QaTp culture record; immediate window.</remarks>
    [QaCase("S19-005", "Debuggee culture and Turkish casing in group names", Priority.P1, Fixture.Locale,
        Tools = "breakpoint_group_list breakpoint_group_remove breakpoint_set debug_continue debug_evaluate "
            + "debug_start debug_status debug_wait_for_break immediate_execute startup_project_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task DebuggeeCultureAndTurkishCasingInGroupNames() => Run(async test =>
    {
        await test.Step(
            "in the run copy, set QaTp's launch profile commandLineArgs to `P1 tr-TR` (QaTp takes its culture from "
                + "the second argument; tr-TR writes 0,5 for one half). Restore `P1` in cleanup",
            () => test.Gate.UseArguments("P1 tr-TR"));

        await test.Call(
            new BreakpointSet("${fx.program}", "${fx.tpLine}", groupName: "${case.group}"),
            expect: "bound",
            check: ["ok", @"$ =~ (?<!\d)${fx.tpLine}(?!\d)"]);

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

        await test.Step(
            "append the line `culture` and then `run 1` to ${fx.gate}; do not wait for batch-end: the program stops "
                + "at the breakpoint",
            () => test.Gate.Send("culture", "run 1"));

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 30),
            expect: "stopped at tpLine with i = 0",
            check:
            [
                "ok",
                "..outcome == stopped",
                "..breakReason == breakpoint",
                "..stopId exists",
                "..frames.[0].location =~ ^${fx.program}:${fx.tpLine}:"
            ],
            capture: ["stopId", "generation"]);

        await test.Step(
            "the `culture` record in ${fx.oracleGlob} says culture tr-TR and dbl \"0,5\"",
            () => test.Gate.CultureIs("tr-TR", "0,5"));

        await test.Call(
            new DebugEvaluate("dbl.ToString()", expectedStopId: "${stopId}", expectedGeneration: "${generation}"),
            expect: "\"0,5\": the call runs in the debuggee under tr-TR",
            check: ["ok", "expression.[\"dbl.ToString()\"] == \"\\\"0,5\\\"\""]);

        await test.Call(
            new DebugEvaluate("dbl", expectedStopId: "${stopId}", expectedGeneration: "${generation}"),
            expect: "VS's own display of the double, identical to immediate_execute `dbl` at this stop",
            check: ["ok", "expression.dbl exists"],
            capture: ["dblDisplay=expression.dbl"]);

        await test.Call(
            new DebugStatus(),
            expect: "the raw response under tr-TR: stopId is a JSON string equal to the captured ${stopId} byte for "
                + "byte (opaque: compared, never parsed); generation, executionSequence and any process or thread id "
                + "fields are JSON numbers (no quotes, no group separators, no decimal comma); timestamps are ISO 8601",
            check:
            [
                "ok",
                "stopId == ${stopId}",
                """$text =~ "generation":\d+""",
                """$text =~ "executionSequence":\d+"""
            ]);

        await test.Call(
            new ImmediateExecute("dbl"),
            expect: "the same text as the debug_evaluate display",
            check: ["ok", "$ =~ ^${dblDisplay}"]);

        await test.Call(
            new BreakpointSet("${fx.program}", "${fx.tpLine2}", groupName: "qa-İ-s19005"),
            expect: "bound in a group with a dotted capital I",
            check: ["ok", @"$ =~ (?<!\d)${fx.tpLine2}(?!\d)"]);

        await test.Call(
            new BreakpointGroupList(groupName: "qa-İ-s19005"),
            expect: "1 point",
            check: ["ok", """#["qa-İ-s19005"] == 1"""]);

        await test.Call(
            new BreakpointGroupList(groupName: "QA-İ-S19005"),
            expect: "1 point: ASCII letters match case-insensitively",
            check: ["ok", """#["qa-İ-s19005"] == 1"""]);

        await test.Call(
            new BreakpointGroupList(groupName: "qa-i-s19005"),
            expect: "no points: ordinal rules never equate İ with i (tr-TR casing would)",
            check: ["ok", "$ == {}"]);

        await test.Call(
            new BreakpointGroupList(groupName: "qa-I-s19005"),
            expect: "no points: İ is not I either",
            check: ["ok", "$ == {}"]);

        await test.Call(
            new BreakpointGroupRemove("qa-İ-s19005"),
            expect: "removed",
            check: ["ok", "$ == 1"]);

        await test.Call(
            new BreakpointGroupRemove("${case.group}"),
            expect: "removed",
            check: ["ok", "$ >= 0"]);

        await test.Call(
            new DebugContinue(timeoutSeconds: 0),
            expect: "running",
            check: ["ok", "..outcome == running"]);

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>All three test projects pass with NETVSMCP_TEST_CULTURE=tr-TR, ja-JP, de-DE.</summary>
    /// <remarks>Verified by: TRX per culture.</remarks>
    [QaCase("S19-006", "Unit tests under non-English cultures", Priority.P0, Fixture.None)]
    public Task UnitTestsUnderNonEnglishCultures() => Contract(async test =>
    {
        // Turkish has both traps: other casing of "i", and a comma as the decimal separator.
        string[] cultures = RunSettings.LongEnabled ? ["tr-TR", "ja-JP", "de-DE"] : ["tr-TR"];

        foreach (var culture in cultures)
        {
            await UnitTests.PassedUnder(test, culture);
        }
    });
}
