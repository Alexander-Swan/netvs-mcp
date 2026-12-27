using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S12_Inspection;

/// <summary>Members and elements of a value.</summary>
public sealed class ExpansionTests(RunFixture fixture) : InspectionSuite(fixture)
{
    /// <summary>
    /// Children appear once, in order, through pages of at most 100: the first and last 1,000 of 10,000 and 200 in the
    /// middle, or all of them with the long option.
    /// </summary>
    /// <remarks>Verified by: bigList = Enumerable.Range(0, 10_000): element i has value i.</remarks>
    [QaCase("S12-DT01", "Expansion of a 10,000-element collection is complete", Priority.P1, Fixture.Console,
        Tools = "breakpoint_set debug_expand debug_start debug_status debug_stop debug_wait_for_break "
            + "startup_project_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task ExpansionOfA10000ElementCollectionIsComplete() => Run(async test =>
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
            new DebugExpand(
                "bigList",
                "${stopId}",
                "${generation}",
                childOffset: 0,
                maxChildren: 100,
                maxNodes: 200,
                allowFunctionEvaluation: true),
            expect: "root bigList, Count = 10000; children [0]..[99] with values 0..99; nextOffset 100; save it as "
                + "${offset}",
            check:
            [
                "ok",
                "$text ~ Count = 10000",
                "..nextOffset == 100",
                "$text ~ \"[0]\"",
                "$text ~ \"[99]\""
            ],
            capture: ["offset", "offset=..nextOffset"]);

        await test.Call(
            new DebugExpand(
                "bigList",
                "${stopId}",
                "${generation}",
                childOffset: "${offset}",
                maxChildren: 100,
                maxNodes: 200,
                allowFunctionEvaluation: true),
            expect: "the next 100 children, [${offset}].. with value equal to the index; save the new nextOffset as "
                + "${offset}",
            check:
            [
                "ok",
                "$text ~ \"[100]\"",
                "$text ~ \"[199]\"",
                "..nextOffset == 200"
            ],
            capture: ["offset", "offset=..nextOffset"]);

        await test.Step(
            "repeat the previous step with the returned nextOffset up to element 1,000, then from 5,000 to 5,200 and "
                + "from 9,000 until a page has no nextOffset for elements (all 100 pages with the long option). "
                + "Every call uses the same stopId/generation and must not be rejected as stale",
            () => test.Replay.ExpandPages(count: 10_000, pageSize: 100));

        await test.Step(
            "across the pages: exactly the element children of these ranges, each value equal to its index; no gap, no "
                + "duplicate, no reordering; page boundaries at multiples of 100; non-element members (Raw View, "
                + "Count) not counted",
            () => test.Replay.PagesAreComplete(count: 10_000, pageSize: 100));

        await test.Call(
            new DebugStatus(),
            expect: "still paused with the same stopId: paging did not resume the program",
            check: ["ok", "mode == dbgBreakMode", "stopId == ${stopId}"]);

        await test.Call(
            new DebugStop(),
            expect: "design mode",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>
    /// Pages concatenate without loss or duplicates; a returned member path reopens the same node within the pause;
    /// invalid limits are rejected.
    /// </summary>
    [QaCase("S12-003", "Expansion paging and member paths", Priority.P1, Fixture.Console,
        Tools = "breakpoint_set debug_evaluate debug_expand debug_start debug_status debug_stop debug_wait_for_break "
            + "startup_project_set")]
    public Task ExpansionPagingAndMemberPaths() => Run(async test =>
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
            new DebugExpand(
                "items",
                "${stopId}",
                "${generation}",
                childOffset: 0,
                maxChildren: 2,
                allowFunctionEvaluation: true),
            expect: "root items (Count = 5): children [0] = 1 and [1] = 2 only; nextOffset 2; save it as ${itemsNext}",
            check: ["ok", "$text ~ Count = 5", "..nextOffset == 2"],
            capture: ["itemsNext", "itemsNext=..nextOffset", "page1=$text"]);

        await test.Call(
            new DebugExpand(
                "items",
                "${stopId}",
                "${generation}",
                childOffset: "${itemsNext}",
                maxChildren: 100,
                allowFunctionEvaluation: true),
            expect: "children [2] = 3, [3] = 4, [4] = 5 (plus any non-element members such as Raw View); no "
                + "nextOffset for elements",
            check: ["ok", "$text ~ [2]", "$text ~ [4]", "$text !~ [0]", "$text !~ [1]"],
            capture: ["page2=$text"]);

        await test.Step(
            "the two pages together give exactly [0]..[4] = 1..5, once each, in order",
            () => test.Replay.TwoPagesAreComplete(5),
            check: ["ok == true"]);

        await test.Call(
            new DebugExpand("nested", "${stopId}", "${generation}", maxDepth: 1),
            expect: "root nested (QaConsole.Outer) with a child Inner; save Inner's returned memberPath (positive "
                + "1-based integers) as ${innerPath}",
            check: ["ok", "$text ~ Inner"],
            capture: ["innerPath"]);

        await test.Call(
            new DebugExpand("nested", "${stopId}", "${generation}", "${innerPath}", maxDepth: 1),
            expect: "the node Inner (QaConsole.Inner) with children Value = 5 and Label = \"inner\"",
            check:
            [
                "ok",
                @"$text =~ Value""[^{}]*""5""",
                @"$text =~ Label""[^{}]*inner"
            ]);

        await test.Call(
            new DebugEvaluate("nested.Inner.Value", expectedStopId: "${stopId}", expectedGeneration: "${generation}"),
            expect: "5: the same value through an expression",
            check: ["ok", """expression.["nested.Inner.Value"] == 5"""]);

        await test.Call(
            new DebugExpand("items", "${stopId}", "${generation}", maxChildren: 101, allowFunctionEvaluation: true),
            expect: "rejected: invalid expansion limits (children 1–100)",
            check: ["err", "$text ~ Invalid expansion limits"]);

        await test.Call(
            new DebugExpand("nested", "${stopId}", "${generation}", new object[] { 0 }),
            expect: "rejected: memberPath indices are positive (1-based)",
            check: ["err", "$text ~ Invalid expansion limits"]);

        await test.Call(
            new DebugStatus(),
            expect: "still paused with the setup's stopId: the rejections changed nothing",
            check: ["ok", "mode == dbgBreakMode", "stopId == ${stopId}"]);

        await test.Call(
            new DebugStop(),
            expect: "design mode",
            check: ["ok", "..mode == dbgDesignMode"]);
    });
}
