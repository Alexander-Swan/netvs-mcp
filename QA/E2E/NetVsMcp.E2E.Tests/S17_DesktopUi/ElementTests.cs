using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S17_DesktopUi;

/// <summary>Finding, reading and waiting for elements.</summary>
public sealed class ElementTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>
    /// Rows in the list the registry tests search: more than the 200 one lookup returns. A lookup reads every row, and
    /// with the program's usual 5,000 it takes 11 seconds.
    /// </summary>
    private const int Rows = 250;

    /// <summary>One more round replaces every ID. Watching the memory over more takes the long option.</summary>
    private static int MoreRounds => RunSettings.LongEnabled ? 3 : 1;

    /// <summary>Elements match the fixture's controls.</summary>
    [QaCase("S17-001", "Tree, snapshot, find and get", Priority.P0, Fixture.WinForms,
        Tools = "ui_find_elements ui_get_element ui_get_tree ui_snapshot")]
    public Task TreeSnapshotFindAndGet() => Run(async test =>
    {
        await test.Desktop.StartWinForms();

        await test.Call(
            new UiSnapshot("${fx.appPid}"),
            expect: """one line per top-level window: pid=${fx.appPid}; hwnd=<handle>; title="QA WinForms Fixture"; """
                + """bounds=x,y,w,h; windowCount matches the lines; no element ids or selectors (ui_snapshot lists """
                + """windows only)""",
            check:
            [
                "ok",
                "value.success == true",
                """..text =~ ^pid=${fx.appPid}; hwnd=\d+; title="QA WinForms Fixture"; bounds=\d+,\d+,\d+,\d+$""",
                "..windowCount == 1",
                "..text !~ id=ui-"]);

        await test.Call(
            new UiGetTree("${fx.appPid}"),
            expect: "element tree under that window: CountButton, NameBox, List, DragSource, DropTarget; nodeCount at "
                + "most 200",
            check:
            [
                "ok",
                "value.success == true",
                "..text ~ automationId=\"CountButton\"",
                "..text ~ automationId=\"NameBox\"",
                "..text ~ automationId=\"List\"",
                "..text ~ automationId=\"DragSource\"",
                "..text ~ automationId=\"DropTarget\""]);

        await test.Call(
            new UiFindElements("type=button", "${fx.appPid}"),
            expect: "the fixture's buttons, each with a ui-NNNNNN id",
            check:
            [
                "ok",
                "value.success == true",
                @"..text =~ id=ui-\d{6}; type=ControlType.Button",
                "..text ~ automationId=\"CountButton\""
            ]);

        await test.Call(
            new UiGetElement("id=CountButton", "${fx.appPid}"),
            expect: "element with value/state",
            check:
            [
                "ok",
                "value.success == true",
                @"..text =~ ^id=ui-\d{6}; type=ControlType.Button",
                "..text ~ automationId=\"CountButton\""
            ]);
    });

    /// <summary>Waits return when the condition holds and time out otherwise.</summary>
    /// <remarks>Verified by: Independent record `late-shown` time against the call's start and end.</remarks>
    [QaCase("S17-005", "Waits", Priority.P1, Fixture.Wpf,
        Tools = "ui_wait_for_element ui_wait_idle", VerifiedBy = typeof(LateElementCheck))]
    public Task Waits() => Run(async test =>
    {
        await test.Step(
            "start QaWpf fresh; as soon as its `ready` record appears (LateButton is added 2 s later), run the next "
                + "step; record its start time as ${appStart}",
            () => test.Desktop.Start("QaWpf"));

        await test.Call(
            new UiWaitForElement("id=LateButton", "${fx.appPid}", timeoutMilliseconds: 5000),
            expect: "success with the element and its ui-NNNNNN elementId, returned after the independent record's "
                + "`late-shown` record, not before",
            check: ["ok", "value.success == true", @"..text =~ ^id=ui-\d{6};", "..text ~ automationId=\"LateButton\""]);

        await test.Call(
            new UiWaitIdle("${fx.appPid}", timeoutMilliseconds: 5000),
            expect: "success; backend=process-input-idle; windowCount >= 1",
            check: ["ok", "value.success == true", "..backend == process-input-idle", "..windowCount >= 1"]);

        await test.Call(
            new UiWaitForElement("id=Never", "${fx.appPid}", timeoutMilliseconds: 500),
            expect: """failure: "Timed out waiting for UI element." after about 0.5 s""",
            check: ["err", "$text ~ Timed out waiting for UI element."]);
    });

    /// <summary>A wait that begins while the program is starting ends with the element, never with an error.</summary>
    [QaCase("S17-C002", "Waiting for an element from the start of the program", Priority.P1, Fixture.Wpf,
        Tools = "debug_start debug_stop startup_project_set ui_wait_for_element")]
    public Task WaitingFromTheStartOfTheProgram() => Run(async test =>
    {
        await test.Call(
            new StartupProjectSet("QaWpf"),
            expect: "startup project set",
            check: ["ok"]);

        for (var start = 0; start < 5; start++)
        {
            await test.Call(
                new DebugStart(),
                expect: "running: QaWpf has not shown its window yet",
                check: ["ok"]);

            await test.Call(
                new UiWaitForElement("id=CountButton", "QaWpf", timeoutMilliseconds: 30000),
                expect: "the button, as soon as the window shows it",
                check: ["ok", "value.success == true", "..text ~ automationId=\"CountButton\""]);

            await test.Call(
                new DebugStop(),
                expect: "design mode; QaWpf ends",
                check: ["ok"]);
        }
    });

    /// <summary>Images have the requested size and show the target.</summary>
    [QaCase("S17-006", "Capture window and region", Priority.P1, Fixture.Wpf,
        Tools = "ui_capture_region ui_capture_window")]
    public Task CaptureWindowAndRegion() => Run(async test =>
    {
        await test.Desktop.StartWpf();

        await test.Call(
            new UiCaptureWindow("${fx.appPid}"),
            expect: "image of the window",
            check: ["ok", "value.success == true", "..text =~ ^iVBORw0KGgo"]);

        await test.Call(
            new UiCaptureRegion(x: 0, y: 0, width: 200, height: 100),
            expect: "image 200x100",
            check: ["ok", "value.success == true", "..text =~ ^iVBORw0KGgoAAAANSUhEUgAAAMgAAABk"]);
    });

    /// <summary>
    /// Exactly the newest 4096 ids resolve, each to its own element; older ids report not found; lookups keep working.
    /// </summary>
    /// <remarks>Verified by: Id numbers against the BigView AutomationIds recorded at registration.</remarks>
    [QaCase("S17-008", "More than 4096 registered elements", Priority.P1, Fixture.Wpf,
        Tools = "ui_find_elements ui_get_element", VerifiedBy = typeof(RecordedFactsCheck))]
    public Task MoreThan4096RegisteredElements() => Run(async test =>
    {
        await test.Desktop.StartWpf("--rows", $"{Rows}");

        await test.Step(
            "QaWpf's `ready` record is written; BigView holds 250 list items",
            () => test.Records.HasLargeList(Rows));

        await test.Call(
            new UiFindElements("type=listitem", "${fx.appPid}"),
            expect: "200 elements (the per-lookup cap), each with a ui-NNNNNN id; save the first one's id as "
                + "${firstId} and its AutomationId",
            check: ["ok", "value.success == true", @"..text =~ ^id=ui-\d{6};"],
            capture:
            [
                "firstId",
                @"firstId=..text=~^id=(ui-\d{6});",
                "firstAutomationId=..text=~automationId=\"([^\"]+)\""
            ]);

        await test.Step(
            "repeat the same ui_find_elements call 20 more times (21 calls, 4,200 registrations); the ids are "
                + "distinct and increase by one. Save the last call's last id as ${lastId} with its AutomationId; "
                + "with N its number, set ${keptId} = ui-(N-4095) and ${evictedId} = ui-(N-4096), and note the "
                + "AutomationId each was registered for",
            () => test.Replay.RepeatLookups(times: 20, idsPerCall: 200));

        await test.Call(
            new UiGetElement("${lastId}", "${fx.appPid}"),
            expect: "resolves to the element it was registered for (same AutomationId Row<k>), not to its window",
            check: ["ok", "value.success == true", "..text ~ type=ControlType.ListItem"]);

        await test.Call(
            new UiGetElement("${keptId}", "${fx.appPid}"),
            expect: "resolves to its own element: the 4096th newest id is still registered",
            check: ["ok", "value.success == true", "..text ~ type=ControlType.ListItem"]);

        await test.Call(
            new UiGetElement("${evictedId}", "${fx.appPid}"),
            expect: "not found: the 4097th newest id was evicted",
            check: ["err", "$text ~ No matching UI element"]);

        await test.Call(
            new UiGetElement("${firstId}", "${fx.appPid}"),
            expect: "not found: evicted",
            check: ["err", "$text ~ No matching UI element"]);

        await test.Call(
            new UiFindElements("id=Row249", "${fx.appPid}"),
            expect: "a fresh lookup still works; its id is N+1",
            check: ["ok", "value.success == true", "..text ~ automationId=\"Row249\""]);
    });

    /// <summary>
    /// Only the newest 4096 ids stay registered, current ids resolve to their own elements, and memory stays bounded.
    /// </summary>
    /// <remarks>
    /// Verified by: Id numbers against recorded AutomationIds; devenv private bytes before and after.
    /// </remarks>
    [QaCase("REG-025", "Bounded UI element registry", Priority.P0, Fixture.Wpf,
        Tools = "ui_find_elements ui_get_element", VerifiedBy = typeof(RecordedFactsCheck), Suite = "S17")]
    public Task BoundedUIElementRegistry() => Run(async test =>
    {
        await test.Desktop.StartWpf("--rows", $"{Rows}");

        await test.Step(
            "QaWpf's `ready` record is written; BigView holds 250 list items",
            () => test.Records.HasLargeList(Rows));

        await test.Call(
            new UiFindElements("type=listitem", "${fx.appPid}"),
            expect: "200 elements (the per-lookup cap), each with a ui-NNNNNN id; save the first one's id as "
                + "${firstId} and its AutomationId",
            check: ["ok", "value.success == true", @"..text =~ ^id=ui-\d{6};"],
            capture:
            [
                "firstId",
                @"firstId=..text=~^id=(ui-\d{6});",
                "firstAutomationId=..text=~automationId=\"([^\"]+)\""
            ]);

        await test.Step(
            "repeat the same ui_find_elements call 20 more times (21 calls, 4,200 registrations); the ids are "
                + "distinct and increase by one. Save the last call's last id as ${lastId} with its AutomationId; "
                + "with N its number, set ${keptId} = ui-(N-4095) and ${evictedId} = ui-(N-4096), and note the "
                + "AutomationId each was registered for",
            () => test.Replay.RepeatLookups(times: 20, idsPerCall: 200));

        await test.Call(
            new UiGetElement("${lastId}", "${fx.appPid}"),
            expect: "resolves to the element it was registered for (same AutomationId Row<k>), not to its window",
            check: ["ok", "value.success == true", "..text ~ type=ControlType.ListItem"]);

        await test.Call(
            new UiGetElement("${keptId}", "${fx.appPid}"),
            expect: "resolves to its own element: the 4096th newest id is still registered",
            check: ["ok", "value.success == true", "..text ~ type=ControlType.ListItem"]);

        await test.Call(
            new UiGetElement("${evictedId}", "${fx.appPid}"),
            expect: "not found: the 4097th newest id was evicted",
            check: ["err", "$text ~ No matching UI element"]);

        await test.Call(
            new UiGetElement("${firstId}", "${fx.appPid}"),
            expect: "not found: evicted",
            check: ["err", "$text ~ No matching UI element"]);

        await test.Call(
            new UiFindElements("id=Row249", "${fx.appPid}"),
            expect: "a fresh lookup still works; its id is N+1",
            check: ["ok", "value.success == true", "..text ~ automationId=\"Row249\""]);

        await test.Step(
            "record devenv private bytes, run one more round of 21 lookups (3 with the long option), and record "
                + "them again; ids keep increasing",
            () => test.Replay.LookupRounds(MoreRounds, perRound: 21));

        await test.Call(
            new UiGetElement("${lastId}", "${fx.appPid}"),
            expect: "not found: evicted by the later rounds",
            check: ["err", "$text ~ No matching UI element"]);
    });
}
