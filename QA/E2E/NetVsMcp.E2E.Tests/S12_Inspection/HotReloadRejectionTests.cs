using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S12_Inspection;

/// <summary>A change that Visual Studio cannot apply to the running program.</summary>
public sealed class HotReloadRejectionTests(RunFixture fixture) : QaSuite(fixture)
{
    [QaCase("S12-016", "Hot Reload reports a change that Visual Studio rejects", Priority.P1, Fixture.Console,
        Tools = "breakpoint_set debug_hot_reload_apply debug_start debug_wait_for_break dialog_list "
            + "editor_replace startup_project_set")]
    public Task ReportsAChangeThatVisualStudioRejects() => Contract(async test =>
    {
        RequireEnglish(test);
        var program = test.FixtureText("program");
        const string Class = "public sealed class Inner";
        var source = await SharedFile.ReadAllTextAsync(test.Run.Files.PathOf(program));
        var line = ContractSteps.LineOf(source, Class);

        await test.Ok(new StartupProjectSet(test.FixtureText("consoleProject")));
        await test.Ok(new BreakpointSet(program, test.FixtureLine("debugLine"), groupName: test.Group));
        await test.Ok(new DebugStart());
        await test.WaitForBreak(seconds: 60);

        // The base class of a loaded type cannot change.
        var changed = $"{Class} : Attribute\n";
        await test.Ok(new EditorReplace(program, line, startColumn: 1, line + 1, endColumn: 1, changed));

        var rejected = await test.Try(new DebugHotReloadApply());

        test.Check(
            !rejected.Succeeded && rejected.ErrorCode == "dialog_blocked",
            $"The rejected change was not reported: {rejected.Short()}");

        var dialogs = (await test.Ok(new DialogList())).Items();
        test.Check(dialogs.Count == 1, "The dialog of the rejection is not listed: " + Json.Write(dialogs));
        var dialogId = dialogs[0].RequiredText("dialogId");
        test.Check(rejected.Text.Contains(dialogId), "The refusal does not name the open dialog.");
    });
}
