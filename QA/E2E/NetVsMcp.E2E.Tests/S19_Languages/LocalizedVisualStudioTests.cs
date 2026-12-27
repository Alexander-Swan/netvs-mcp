using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S19_Languages;

/// <summary>Features that depend on the language of Visual Studio.</summary>
public sealed class LocalizedVisualStudioTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>Well-known English names work in every display language.</summary>
    [DependsOnLanguage]
    [QaCase("S19-001", "Panes and tool windows by English name in a localized VS", Priority.P0, Fixture.Locale,
        Tools = "output_read toolwindow_show window_activate")]
    public Task PanesAndToolWindowsByEnglishNameInALocalizedVS() => Run(async test =>
    {
        await test.Call(
            new OutputRead("Build"),
            expect: "localized Build pane",
            check: ["ok", "text exists"]);

        await test.Call(
            new OutputRead("Debug"),
            expect: "localized Debug pane",
            check: ["ok", "text exists"]);

        await test.Call(
            new WindowActivate("Solution Explorer"),
            expect: "localized Solution Explorer",
            check: ["ok", "..window.isActive == true"]);

        await test.Call(
            new ToolwindowShow("Error List"),
            expect: "localized Error List",
            check: ["ok", "..window.isVisible == true"]);
    });

    /// <summary>
    /// Localized group/command names do not break the tools: a no-edit apply may succeed, the actual edit is applied,
    /// and any no-change refusal reports VS's own localized message without invalidating the baseline.
    /// </summary>
    /// <remarks>Verified by: QaConsole independent record: hot = 2 after the apply.</remarks>
    [DependsOnLanguage]
    [QaCase("S19-002", "Exception settings and Hot Reload in a localized VS", Priority.P0, Fixture.Locale,
        Tools = "breakpoint_group_remove breakpoint_set debug_continue debug_hot_reload_apply debug_start "
            + "debug_status debug_wait_for_break editor_replace exception_settings_get startup_project_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task ExceptionSettingsAndHotReloadInALocalizedVS() => Run(async test =>
    {
        await test.Call(
            new ExceptionSettingsGet(),
            expect: "CLR group found by content",
            check: ["ok", "$text ~ Common Language Runtime Exceptions"]);

        await test.Call(
            new StartupProjectSet("${fx.consoleProject}"),
            expect: "startup project set",
            check: ["ok", "#..projects >= 1"]);

        await test.Call(
            new BreakpointSet("${fx.consoleProgram}", "${fx.debugLine}", groupName: "${case.group}"),
            expect: "bound",
            check: ["ok", @"$ =~ (?<!\d)${fx.debugLine}(?!\d)"]);

        await test.Call(
            new DebugStart(),
            expect: "outcome running; no Hot Reload initialization warning",
            check: ["ok", """..outcome in ["running","stopped"]""", "$text !~ (?i)hot reload"],
            capture: ["generation"]);

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 30),
            expect: "stopped at debugLine (i = 0)",
            check: ["ok", "..outcome == stopped", "..breakReason == breakpoint", "..stopId exists"],
            capture: ["stopId"]);

        await test.Call(
            new DebugHotReloadApply(),
            expect: "a no-edit apply may succeed as a no-op or return VS's localized no-change refusal; it must not "
                + "invalidate the baseline or claim the debugger is not running; other errors remain failures",
            check: ["$text !~ (?i)(not running|baseline|initialization was not confirmed)"]);

        await test.Call(
            new DebugStatus(),
            expect: "still in break mode with the same stopId and generation",
            check: ["ok", "mode == dbgBreakMode", "stopId == ${stopId}", "generation == ${generation}"]);

        await test.Call(
            new EditorReplace(
                "${fx.consoleProgram}",
                "${fx.editLine}",
                startColumn: 1,
                "${fx.editLine}",
                endColumn: 1,
                "            hot = 2;\n"),
            expect: "inserted before the editLine comment",
            check: ["ok"]);

        await test.Call(
            new DebugHotReloadApply(),
            expect: "applied: the baseline remains valid after the no-edit command",
            check: ["ok", "$ == true"]);

        await test.Call(
            new BreakpointGroupRemove("${case.group}"),
            expect: "the case's point removed",
            check: ["ok", "$ == 1"]);

        await test.Call(
            new DebugContinue(timeoutSeconds: 0),
            expect: "running",
            check: ["ok", "..outcome == running"]);

        await test.Step(
            "wait for the `end` record in ${fx.consoleOracle}; every `visit` record after the first has hot = 2",
            () => test.Records.RanChangedCode("${fx.consoleOracle}"));

        await test.Call(
            new DebugStatus(),
            expect: "design mode",
            check: ["ok", "..mode == dbgDesignMode", "poll:15"]);
    });

    /// <summary>Waited builds include the localized summary.</summary>
    [DependsOnLanguage]
    [QaCase("S19-003", "Build summary detection in a localized VS", Priority.P0, Fixture.Locale,
        Tools = "build_solution output_read")]
    public Task BuildSummaryDetectionInALocalizedVS() => Run(async test =>
    {
        await test.Call(
            new BuildSolution(waitForBuildToFinish: true),
            check: ["ok", "outcome == completed", "lastBuildInfo == 0"]);

        await test.Call(
            new OutputRead("Build"),
            expect: "localized summary present",
            check: ["ok", "text =~ ={10} .* ={10}"]);
    });

    /// <summary>Both resolve in ja-JP, de-DE, ru-RU and zh-CN.</summary>
    /// <remarks>Verified by: Localized captions in window_list.</remarks>
    [DependsOnLanguage]
    [QaCase("REG-010", "English pane/window names in a localized VS", Priority.P0, Fixture.Locale,
        Tools = "output_read window_activate", VerifiedBy = typeof(LocalizedCaptionsCheck), Suite = "S19")]
    public Task EnglishPaneWindowNamesInALocalizedVS() => Run(async test =>
    {
        await test.Call(
            new OutputRead("Build"),
            check: ["ok", "text exists"]);

        await test.Call(
            new WindowActivate("Solution Explorer"),
            check: ["ok"]);
    });

    /// <summary>Setting applies in a localized VS.</summary>
    /// <remarks>Verified by: Exception Settings window.</remarks>
    [DependsOnLanguage]
    [QaCase("REG-011", "Exception settings in a localized VS", Priority.P0, Fixture.Locale,
        Tools = "exception_settings_get exception_settings_set", VerifiedBy = typeof(BreakOnThrowCheck), Suite = "S19")]
    public Task ExceptionSettingsInALocalizedVS() => Run(async test =>
    {
        await test.Call(
            new ExceptionSettingsSet("System.InvalidOperationException", breakOnThrown: true),
            check: ["ok", "$ == true"]);

        await test.Call(
            new ExceptionSettingsGet("System.InvalidOperationException"),
            expect: "breakOnThrown true",
            check: ["ok", """["System.InvalidOperationException"].breakWhenThrown == true"""]);
    });

    /// <summary>
    /// The localized refusal during baseline priming is retried, so an apply after an edit succeeds in every language.
    /// </summary>
    /// <remarks>Verified by: QaConsole independent record (hot = 2); unit tests HotReloadBaselineTests.</remarks>
    [DependsOnLanguage]
    [QaCase("REG-012", "Localized Hot Reload refusal", Priority.P0, Fixture.Locale,
        Tools = "breakpoint_group_remove breakpoint_set debug_continue debug_hot_reload_apply debug_start "
            + "debug_status debug_wait_for_break editor_replace startup_project_set",
        VerifiedBy = typeof(RecordedFactsCheck), Suite = "S19")]
    public Task LocalizedHotReloadRefusal() => Run(async test =>
    {
        await test.Call(
            new StartupProjectSet("${fx.consoleProject}"),
            expect: "startup project set",
            check: ["ok", "#..projects >= 1"]);

        await test.Call(
            new BreakpointSet("${fx.consoleProgram}", "${fx.debugLine}", groupName: "${case.group}"),
            expect: "bound",
            check: ["ok", @"$ =~ (?<!\d)${fx.debugLine}(?!\d)"]);

        await test.Call(
            new DebugStart(),
            expect: "outcome running; no Hot Reload initialization warning",
            check: ["ok", """..outcome in ["running","stopped"]""", "$text !~ (?i)hot reload"],
            capture: ["generation"]);

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 30),
            expect: "stopped at debugLine (i = 0)",
            check: ["ok", "..outcome == stopped", "..breakReason == breakpoint", "..stopId exists"],
            capture: ["stopId"]);

        await test.Call(
            new DebugHotReloadApply(),
            expect: "a no-edit apply may succeed as a no-op or return VS's localized no-change refusal; it must not "
                + "invalidate the baseline or claim the debugger is not running; other errors remain failures",
            check: ["$text !~ (?i)(not running|baseline|initialization was not confirmed)"]);

        await test.Call(
            new DebugStatus(),
            expect: "still in break mode with the same stopId and generation",
            check: ["ok", "mode == dbgBreakMode", "stopId == ${stopId}", "generation == ${generation}"]);

        await test.Call(
            new EditorReplace(
                "${fx.consoleProgram}",
                "${fx.editLine}",
                startColumn: 1,
                "${fx.editLine}",
                endColumn: 1,
                "            hot = 2;\n"),
            expect: "inserted before the editLine comment",
            check: ["ok"]);

        await test.Call(
            new DebugHotReloadApply(),
            expect: "applied: the baseline remains valid after the no-edit command",
            check: ["ok", "$ == true"]);

        await test.Call(
            new BreakpointGroupRemove("${case.group}"),
            expect: "the case's point removed",
            check: ["ok", "$ == 1"]);

        await test.Call(
            new DebugContinue(timeoutSeconds: 0),
            expect: "running",
            check: ["ok", "..outcome == running"]);

        await test.Step(
            "wait for the `end` record in ${fx.consoleOracle}; every `visit` record after the first has hot = 2",
            () => test.Records.RanChangedCode("${fx.consoleOracle}"));

        await test.Call(
            new DebugStatus(),
            expect: "design mode",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>
    /// Writing to and clearing a pane by its English name uses the pane Visual Studio has. It adds none.
    /// </summary>
    [DependsOnLanguage]
    [QaCase("S19-007", "Write and clear a pane by English name in a localized VS", Priority.P1, Fixture.Locale,
        Tools = "output_clear output_list_panes output_read output_write")]
    public Task WriteAndClearAPaneByEnglishNameInALocalizedVS() => Contract(async test =>
    {
        const string marker = "QA-S19-007";

        var before = Json.Write(await test.Ok(new OutputListPanes()));
        await test.Ok(new OutputWrite(marker, "Debug"));
        var after = Json.Write(await test.Ok(new OutputListPanes()));

        test.Check(after == before, $"Writing to \"Debug\" changed the panes from {before} to {after}.");

        await test.WaitFor(
            "the text in the pane that \"Debug\" names",
            async () => await PaneHasMarker() ? "found" : null,
            seconds: 10);

        await test.Ok(new OutputClear("Debug"));

        await test.WaitFor(
            "the pane without the text after output_clear",
            async () => await PaneHasMarker() ? null : "cleared",
            seconds: 10);

        async Task<bool> PaneHasMarker() =>
            (await test.Ok(new OutputRead("Debug"))).GetString("text")?.Contains(marker) == true;
    });
}
