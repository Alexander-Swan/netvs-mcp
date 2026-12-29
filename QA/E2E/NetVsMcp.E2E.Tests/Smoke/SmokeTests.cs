using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.Smoke;

/// <summary>The first look at a build. It runs before all other live tests.</summary>
public sealed class SmokeTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>Endpoint is the candidate build on the expected channel.</summary>
    /// <remarks>Verified by: Installed DLL SHA-256 equals the candidate's.</remarks>
    [QaCase("SMK-001", "Endpoint health and candidate identity", Priority.P0, Fixture.Full,
        Tools = "netvs_doctor vs_ping", VerifiedBy = typeof(InstalledCandidateCheck))]
    public Task EndpointHealthAndCandidateIdentity() => Run(async test =>
    {
        await test.Call(
            new VsPing(),
            expect: "responds",
            check: ["ok"]);

        await test.Call(
            new NetvsDoctor(),
            expect: "all checks pass; version equals the candidate",
            check: ["ok", "$text !~ (?i)\"(status|result)\":\"(fail|error)\""]);
    });

    /// <summary>Guides and help respond.</summary>
    [QaCase("SMK-002", "Guides load", Priority.P0, Fixture.Full, Tools = "get_help netvs_get_best_practices")]
    public Task GuidesLoad() => Run(async test =>
    {
        await test.Call(
            new NetvsGetBestPractices(),
            expect: "guide list",
            check: ["ok", "#$text > 200"]);

        await test.Call(
            new GetHelp(compact: true),
            expect: "tool list",
            check: ["ok", "$text ~ breakpoint_set", "$text ~ debug_start"]);
    });

    /// <summary>Explicit route reaches the owned session.</summary>
    /// <remarks>Verified by: PID matches the launched devenv.</remarks>
    [QaCase("SMK-003", "Owned session is listed and routable", Priority.P0, Fixture.Full,
        Tools = "solution_info vs_list_sessions", VerifiedBy = typeof(SessionIdentityCheck))]
    public Task OwnedSessionIsListedAndRoutable() => Run(async test =>
    {
        await test.Call(
            new VsListSessions(),
            expect: "owned session with PID",
            check: ["ok", "$text ~ ${run.sessionId}"]);

        await test.Call(
            new SolutionInfo(),
            expect: "${fx.solutionName}",
            check: ["ok", "..name == ${fx.solutionName}"]);
    });

    /// <summary>Project data matches the solution.</summary>
    [QaCase("SMK-004", "Solution and projects", Priority.P0, Fixture.Full,
        Tools = "project_info project_list", VerifiedBy = typeof(SolutionFileCheck))]
    public Task SolutionAndProjects() => Run(async test =>
    {
        await test.Call(
            new ProjectList(),
            expect: "all fixture projects",
            check: ["ok", "$text ~ ${fx.consoleProject}", "$text ~ ${fx.testsProject}"]);

        await test.Call(
            new ProjectInfo("${fx.consoleProject}"),
            expect: "framework and output type",
            check: ["ok", "$text ~ net10.0", "$text =~ (?i)exe"]);
    });

    /// <summary>Text and locations are exact.</summary>
    /// <remarks>Verified by: Disk file.</remarks>
    [QaCase("SMK-005", "Read and navigate a document", Priority.P0, Fixture.Full,
        Tools = "code_go_to_definition document_outline document_read", VerifiedBy = typeof(SmokeDocumentCheck))]
    public Task ReadAndNavigateADocument() => Run(async test =>
    {
        await test.Call(
            new DocumentRead("${fx.program}", startLine: 1, lineCount: 10),
            expect: "disk lines 1-10",
            check: ["ok", "startLine == 1", "lineCount == 10"]);

        await test.Call(
            new DocumentOutline("${fx.program}"),
            expect: "members",
            check: ["ok", "$text ~ Main"]);

        await test.Call(
            new CodeGoToDefinition("${fx.program}", "${fx.callLine}", "${fx.callColumn}"),
            expect: "declaration",
            check: ["ok", "$text ~ ${fx.program}:${fx.declLine}:"]);
    });

    /// <summary>Hit count equals ripgrep.</summary>
    [QaCase(
        "SMK-006",
        "Search",
        Priority.P0,
        Fixture.Full,
        Tools = "find_in_files",
        VerifiedBy = typeof(SmokeSearchCheck))]
    public Task Search() => Run(async test =>
    {
        await test.Call(
            new FindInFiles("${fx.searchText}", maxResults: 10),
            expect: "hits",
            check: ["ok", "#$ >= 1", "$text ~ ${fx.searchText}"]);
    });

    /// <summary>File hash unchanged.</summary>
    /// <remarks>Verified by: SHA-256 before/after.</remarks>
    [QaCase("SMK-007", "Safe edit preview and reject", Priority.P0, Fixture.Full,
        Tools = "edit_preview edit_reject", VerifiedBy = typeof(FilesUnchangedCheck))]
    public Task SafeEditPreviewAndReject() => Run(async test =>
    {
        await test.Call(
            new EditPreview("insert", "${fx.program}", "// smoke\n", line: 1, column: 1),
            expect: "pending",
            check: ["ok", "editId =~ ^edit-"],
            capture: ["editId"]);

        await test.Call(
            new EditReject("${editId}"),
            expect: "rejected",
            check: ["ok", "$ == true"]);
    });

    /// <summary>Build succeeds and its summary is readable.</summary>
    [QaCase("SMK-008", "Waited build with diagnostics", Priority.P0, Fixture.Full,
        Tools = "build_solution errors_list output_read", VerifiedBy = typeof(SmokeBuildCheck),
        SlowBecause = "It builds the whole solution, for the first time in the run.")]
    public Task WaitedBuildWithDiagnostics() => Run(async test =>
    {
        await test.Call(
            new BuildSolution(waitForBuildToFinish: true),
            expect: "completed, 0 errors",
            check: ["ok", "outcome == completed", "lastBuildInfo == 0"]);

        await test.Call(
            new ErrorsList(),
            expect: "no errors",
            check: ["ok", "errors !exists"]);

        await test.Call(
            new OutputRead("Build"),
            expect: "this build's summary",
            check: ["ok", @"text =~ ========== Build: \d+ succeeded, 0 failed"]);
    });

    /// <summary>Write is readable immediately.</summary>
    [QaCase("SMK-009", "Output pane write/read", Priority.P0, Fixture.Full,
        Tools = "output_clear output_read output_write", VerifiedBy = typeof(ClearedPaneCheck))]
    public Task OutputPaneWriteRead() => Run(async test =>
    {
        await test.Call(
            new OutputWrite("SMOKE-MARKER", "QA Smoke"),
            check: ["ok", "$ == true"]);

        await test.Call(
            new OutputRead("QA Smoke"),
            expect: "ends with SMOKE-MARKER",
            check: ["ok", "text =~ SMOKE-MARKER$"]);

        await test.Call(
            new OutputClear("QA Smoke"),
            check: ["ok", "$ == true"]);
    });

    /// <summary>Counts equal the fixture design.</summary>
    [QaCase("SMK-010", "Tests run", Priority.P0, Fixture.Full,
        Tools = "test_run_and_get_results", VerifiedBy = typeof(SmokeTestsCheck))]
    public Task TestsRun() => Run(async test =>
    {
        await test.Call(
            new TestRunAndGetResults("${fx.testsProject}"),
            expect: "known pass/fail/skip counts",
            check: ["ok", "counts.passed == 3", "counts.failed == 1", "counts.skipped == 1", "totalResults == 5"]);
    });

    /// <summary>Stops on the line; values deterministic.</summary>
    [QaCase("SMK-011", "Debug: break, inspect, stop", Priority.P0, Fixture.Full,
        Tools = "breakpoint_group_remove breakpoint_set debug_evaluate debug_get_locals debug_start debug_stop "
            + "debug_wait_for_break startup_project_set",
        VerifiedBy = typeof(NoPointsLeftCheck))]
    public Task DebugBreakInspectStop() => Run(async test =>
    {
        await test.Call(
            new BreakpointSet("${fx.program}", "${fx.debugLine}", groupName: "smoke"),
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new StartupProjectSet("${fx.consoleProject}"),
            expect: "startup project set",
            check: ["ok", "#..projects >= 1"]);

        await test.Call(
            new DebugStart(),
            check: ["ok", """..outcome in ["running","stopped"]"""]);

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 60),
            expect: "stop identity",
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
            new DebugGetLocals(expectedStopId: "${stopId}", expectedGeneration: "${generation}"),
            expect: "fixture locals",
            check: ["ok", "counter == \"0\"", "i == \"0\""]);

        await test.Call(
            new DebugEvaluate("counter", expectedStopId: "${stopId}", expectedGeneration: "${generation}"),
            expect: "known value",
            check: ["ok", """expression.["counter"] == 0"""]);

        await test.Call(
            new DebugStop(),
            check: ["ok", "..mode == dbgDesignMode"]);

        await test.Call(
            new BreakpointGroupRemove("smoke"),
            check: ["ok", "$ == 1"]);
    });

    /// <summary>Records equal loop iterations.</summary>
    /// <remarks>Verified by: Fixture iteration count.</remarks>
    [QaCase("SMK-012", "Tracepoint collect and remove", Priority.P0, Fixture.Full,
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_data_clear tracepoint_remove "
            + "tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task TracepointCollectAndRemove() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.debugLine}", "i={i}", groupName: "smoke-tp"),
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new StartupProjectSet("${fx.consoleProject}"),
            expect: "startup project set",
            check: ["ok", "#..projects >= 1"]);

        await test.Call(
            new DebugStart(),
            expect: "running",
            check: ["ok", "..outcome =~ ^(running|stopped)$"]);

        await test.Step(
            "wait (max 30 s) for a new `end` record in ${fx.consoleOracle}: the loop made its 20 visits and the "
                + "program exited",
            () => test.Records.Appears("${fx.consoleOracle}", "end", seconds: 30, sinceStart: true));

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "smoke-tp"),
            expect: "20 records, i = 0..19",
            check: ["ok", "#records == 20"]);

        await test.Step(
            "compare with the independent record: one record per `visit` record of this run, same i",
            () => test.Traces.MatchesConsoleRun());

        await test.Call(
            new DebugStatus(),
            expect: "design mode",
            check: ["ok", "..mode == dbgDesignMode", "poll:15"]);

        await test.Call(
            new TracepointRemove(groupName: "smoke-tp"),
            check: ["ok", "removed == 1"]);

        await test.Call(
            new TracepointDataClear(groupName: "smoke-tp"),
            check: ["ok", "removed == 20"]);
    });

    /// <summary>Click lands on the target.</summary>
    /// <remarks>Verified by: Fixture counter.</remarks>
    [QaCase("SMK-013", "Desktop UI snapshot (/mcp-wu)", Priority.P0, Fixture.WinForms,
        Tools = "ui_click ui_get_element ui_snapshot", VerifiedBy = typeof(ApplicationClickCheck))]
    public Task DesktopUISnapshotMcpWu() => Run(async test =>
    {
        await test.Desktop.StartWinForms();

        await test.Call(
            new UiSnapshot("${fx.appPid}"),
            expect: """one line per top-level window: pid=${fx.appPid}; hwnd=<handle>; title="QA WinForms Fixture"; """
                + """bounds=x,y,w,h; windowCount matches the lines; no element ids or selectors (ui_snapshot lists """
                + """windows only)""",
            check: ["ok", "value.success == true", "..text ~ title=\"QA WinForms Fixture\""]);

        await test.Call(
            new UiGetElement("id=CountButton", "${fx.appPid}"),
            expect: "the CountButton element",
            check: ["ok", "value.success == true", "..text ~ automationId=\"CountButton\""]);

        await test.Call(
            new UiClick("id=CountButton", "${fx.appPid}"),
            expect: "counter +1",
            check: ["ok", "value.success == true"]);
    });

    /// <summary>Dedicated browser reachable.</summary>
    [QaCase("SMK-014", "Web connect (/mcp-wu)", Priority.P0, Fixture.Web,
        Tools = "web_connect web_disconnect web_dom_query web_js_execute web_navigate web_status")]
    public Task WebConnectMcpWu() => Run(async test =>
    {
        await test.Browser.Open("${fx.webUrl}");

        await test.Call(
            new WebConnect("${fx.webUrl}", "${run.cdpEndpoint}"),
            expect: "backend=cdp; url contains ${fx.webUrl}; no requestedUrlMatched=false (the precondition tab was "
                + "found)",
            check:
            [
                "ok",
                "value.metadata.backend == cdp",
                "value.metadata.url ~ ${fx.webUrl}",
                "value.metadata.requestedUrlMatched != false"
            ]);

        await test.Call(
            new WebJsExecute("window.__qaStale = true; 'marked'"),
            expect: "'marked' (the current document is now stale)",
            check: ["ok", "value.text == marked"]);

        await test.Call(
            new WebNavigate("${fx.webUrl}"),
            expect: "navigation to ${fx.webUrl} requested",
            check: ["ok", "value.success == true", "value.metadata.url == ${fx.webUrl}"]);

        await test.Call(
            new WebJsExecute(PageScripts.WaitUntilReady()),
            expect: "'ready' (${fx.webUrl} loaded and initialized) within 15 s; if it fails only because the "
                + "navigation destroyed the page context, run it again (at most 3 times)",
            check: ["ok", "value.text == ready"]);

        await test.Call(
            new WebDomQuery("#counter"),
            expect: "element",
            check: ["ok", "$text ~ counter"]);

        await test.Call(
            new WebDisconnect(),
            expect: "success",
            check: ["ok", "value.success == true"]);

        await test.Call(
            new WebStatus(),
            expect: "connected=False; backend=browser-shell-uia; target and url empty",
            check:
            [
                "ok",
                "value.text ~ connected=False",
                "value.text ~ backend=browser-shell-uia",
                "value.text =~ target=; url=$"
            ]);
    });

    /// <summary>Smoke run leaves no state.</summary>
    [QaCase("SMK-015", "Nothing left behind", Priority.P0, Fixture.Full,
        Tools = "breakpoint_list debug_get_mode edit_list_pending")]
    public Task NothingLeftBehind() => Run(async test =>
    {
        await test.Call(
            new BreakpointList(),
            expect: "no test breakpoints",
            check: ["ok", """$text !~ (?i)"groupName":"(s\d\d|smoke|reg|qa-)"""]);

        await test.Call(
            new EditListPending(),
            expect: "empty",
            check: ["ok", "#$ == 0"]);

        await test.Call(
            new DebugGetMode(),
            expect: "design",
            check: ["ok", "$ == dbgDesignMode"]);
    });
}
