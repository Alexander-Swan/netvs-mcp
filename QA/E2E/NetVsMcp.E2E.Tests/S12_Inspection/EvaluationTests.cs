using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S12_Inspection;

/// <summary>Evaluating and changing values.</summary>
public sealed class EvaluationTests(RunFixture fixture) : InspectionSuite(fixture)
{
    /// <summary>Values deterministic; errors reported per expression.</summary>
    [QaCase("S12-002", "Evaluate and evaluate many", Priority.P0, Fixture.Console,
        Tools = "breakpoint_set debug_eval_many debug_evaluate debug_start debug_stop debug_wait_for_break "
            + "startup_project_set")]
    public Task EvaluateAndEvaluateMany() => Run(async test =>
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
            new DebugEvaluate("counter", expectedStopId: "${stopId}", expectedGeneration: "${generation}"),
            expect: "known value",
            check: ["ok", """expression.["counter"] == 0"""]);

        await test.Call(
            new DebugEvalMany(
                new[] { "counter", "name.Length", "items.Count" },
                expectedStopId: "${stopId}",
                expectedGeneration: "${generation}"),
            expect: "all values",
            check:
            [
                "ok",
                "results.counter == \"0\"",
                "results.[\"name.Length\"] == \"10\"",
                "results.[\"items.Count\"] == \"5\""
            ]);

        await test.Call(
            new DebugEvaluate("missingSymbol", expectedStopId: "${stopId}", expectedGeneration: "${generation}"),
            expect: "compile error, not a crash",
            check: ["$text =~ (?i)(missingSymbol|does not exist|CS0103)"]);

        await test.Call(
            new DebugStop(),
            expect: "design mode",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>Mutations take effect exactly once.</summary>
    /// <remarks>Verified by: Program output after continue.</remarks>
    [QaCase("S12-008", "Set variable and immediate", Priority.P1, Fixture.Console,
        Tools = "breakpoint_group_enable breakpoint_set debug_continue debug_evaluate debug_set_variable debug_start "
            + "debug_stop debug_wait_for_break immediate_execute startup_project_set",
        VerifiedBy = typeof(ImmediateValueCheck))]
    public Task SetVariableAndImmediate() => Run(async test =>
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
            new DebugSetVariable("counter", "42"),
            expect: "set",
            check: ["ok", "$ == \"42\""]);

        await test.Call(
            new DebugEvaluate("counter", expectedStopId: "${stopId}", expectedGeneration: "${generation}"),
            expect: "42",
            check: ["ok", """expression.["counter"] == 42"""]);

        await test.Call(
            new ImmediateExecute("counter = 7"),
            expect: "executed",
            check: ["ok", @"$ =~ ^7\b"]);

        await test.Call(
            new DebugEvaluate("counter", expectedStopId: "${stopId}", expectedGeneration: "${generation}"),
            expect: "7",
            check: ["ok", """expression.["counter"] == 7"""]);

        await test.Call(
            new BreakpointGroupEnable("${case.group}", enabled: false),
            expect: "disable the case's stopping point before observing program output",
            check: ["ok", "matched == 1", "updated == 1"]);

        await test.Call(
            new DebugContinue(timeoutSeconds: 0),
            expect: "running",
            check: ["ok", "..outcome == running"]);

        await test.Call(
            new DebugStop(),
            expect: "design mode",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>Expressions use VB syntax in a VB frame.</summary>
    [QaCase("S12-012", "VB expression syntax", Priority.P1, Fixture.VisualBasic,
        Tools = "breakpoint_set debug_eval_many debug_evaluate debug_start debug_stop debug_wait_for_break "
            + "startup_project_set")]
    public Task VBExpressionSyntax() => Run(async test =>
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
            expect: "stopped",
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
            new DebugEvalMany(
                new[] { "items.Count", """If(items.Count > 0, "some", "none")""", "TypeOf items Is Object" },
                expectedStopId: "${stopId}",
                expectedGeneration: "${generation}"),
            expect: """VB syntax values: the count, "some" or "none", True""",
            check:
            [
                "ok",
                """results.["items.Count"] =~ ^\d+$""",
                """results.["If(items.Count > 0, \"some\", \"none\")"] =~ ^"(some|none)"$""",
                """results.["TypeOf items Is Object"] == True"""]);

        await test.Call(
            new DebugEvaluate("items.Count == 1", expectedStopId: "${stopId}", expectedGeneration: "${generation}"),
            expect: "a VB syntax error (== is not VB), not a crash",
            check: [@"$text =~ (?i)(BC\d+|expression expected|syntax)"]);

        await test.Call(
            new DebugStop(),
            expect: "design mode",
            check: ["ok", "..mode == dbgDesignMode"]);
    });
}
