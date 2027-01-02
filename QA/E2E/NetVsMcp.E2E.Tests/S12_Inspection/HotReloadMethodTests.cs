using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S12_Inspection;

/// <summary>Changing a method that is not running.</summary>
public sealed class HotReloadMethodTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>The loop adds Double(0), Double(1) and so on to the counter.</summary>
    [QaCase("S12-014", "Hot Reload changes a method that has run before", Priority.P1, Fixture.Console,
        Tools = "breakpoint_set debug_continue debug_evaluate debug_hot_reload_apply debug_start debug_wait_for_break "
            + "editor_replace startup_project_set")]
    public Task ChangesAMethodThatHasRunBefore() => Contract(async test =>
    {
        var program = test.FixtureText("program");
        var line = test.FixtureLine("innerLine");

        await test.Ok(new StartupProjectSet(test.FixtureText("consoleProject")));
        await test.Ok(new BreakpointSet(program, test.FixtureLine("debugLine"), groupName: test.Group));
        await test.Ok(new DebugStart());
        await test.WaitForBreak(seconds: 60);

        // Double has run for 0 and 1, so the counter is 2.
        await test.Ok(new DebugContinue());
        await test.Ok(new DebugContinue());
        test.Check(await CounterAsync(test) == "2", "The counter is 2 with the first code.");

        const string Changed = "        int doubled = value * 3;\n";
        await test.Ok(new EditorReplace(program, line, startColumn: 1, line + 1, endColumn: 1, Changed));

        test.Check(await test.Ok(new DebugHotReloadApply()) is true, "The change was applied.");

        await test.Ok(new DebugContinue());
        var counter = await CounterAsync(test);
        test.Check(counter == "8", $"Double(2) gives 6 with the new code, and the counter 8. It is {counter}.");
    });

    [QaCase("S12-C025", "Hot Reload applies a change that another program saved", Priority.P0, Fixture.Console,
        Tools = "breakpoint_set debug_continue debug_evaluate debug_hot_reload_apply debug_start debug_wait_for_break "
            + "startup_project_set")]
    public Task AppliesAChangeThatAnotherProgramSaved() => Contract(async test =>
    {
        var program = test.FixtureText("program");
        var path = test.Run.Files.PathOf(program);

        await test.Ok(new StartupProjectSet(test.FixtureText("consoleProject")));
        await test.Ok(new BreakpointSet(program, test.FixtureLine("debugLine"), groupName: test.Group));
        await test.Ok(new DebugStart());
        await test.WaitForBreak(seconds: 60);

        // Double has run for 0 and 1, so the counter is 2.
        await test.Ok(new DebugContinue());
        await test.Ok(new DebugContinue());
        test.Check(await CounterAsync(test) == "2", "The counter is 2 with the first code.");

        // Agents save a file with their own tools and apply the change at once.
        var lines = (await SharedFile.ReadAllTextAsync(path)).Split('\n');
        lines[test.FixtureLine("innerLine") - 1] = "        int doubled = value * 3;";
        await File.WriteAllTextAsync(path, string.Join('\n', lines));

        test.Check(await test.Ok(new DebugHotReloadApply()) is true, "The change was applied.");

        await test.Ok(new DebugContinue());
        var counter = await CounterAsync(test);
        test.Check(counter == "8", $"Double(2) gives 6 with the new code, and the counter 8. It is {counter}.");
    });

    private static async Task<string> CounterAsync(ContractSteps test) =>
        JsonValue.Text((await test.Ok(new DebugEvaluate("counter"))).Get("expression").Get("counter"));
}
