using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S12_Inspection;

/// <summary>Reading a long list in pages that run out of time.</summary>
public sealed class ExpansionPagingTests(RunFixture fixture) : QaSuite(fixture)
{
    private const int Pages = 20;

    [QaCase("S12-015", "Expansion pages cut by their time budget skip no element", Priority.P1, Fixture.Console,
        Tools = "breakpoint_set debug_expand debug_start debug_wait_for_break startup_project_set")]
    public Task PagesCutByTheirTimeBudgetSkipNoElement() => Contract(async test =>
    {
        await test.Ok(new StartupProjectSet(test.FixtureText("consoleProject")));

        await test.Ok(new BreakpointSet(
            test.FixtureText("program"), test.FixtureLine("debugLine"), groupName: test.Group));

        await test.Ok(new DebugStart());
        var state = await test.WaitForBreak(seconds: 60);
        var names = new List<string?>();
        var offset = 0;
        var cut = 0;

        for (var page = 0; page < Pages; page++)
        {
            var reply = await test.Ok(
                new DebugExpand(
                    "bigList",
                    state.RequiredText("stopId"),
                    state.RequiredNumber("generation"),
                    childOffset: offset,
                    maxChildren: 100,
                    maxNodes: 200,
                    budgetMilliseconds: 100,
                    allowFunctionEvaluation: true));

            var root = reply.Get("expansion").Get("root");
            names.AddRange(root.Items("children").Select(child => child.GetString("name")));
            cut += root.GetString("truncationReason") == "timeBudget" ? 1 : 0;
            offset = (int)root.RequiredNumber("nextOffset");
        }

        test.Check(cut > 0, "The time budget cut no page, so this run proves nothing.");
        var expected = Enumerable.Range(0, offset).Select(index => $"[{index}]");
        var missing = expected.Except(names).ToArray();

        test.Check(
            names.SequenceEqual(expected),
            $"The pages up to {offset} miss {missing.Length} elements: {string.Join(", ", missing.Take(10))}");
    });
}
