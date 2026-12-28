using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S17_DesktopUi;

/// <summary>Clicks, keys and disabled elements.</summary>
public sealed class InputTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>Invoke raises the click counter once; NameBox ends with exactly "QAabc".</summary>
    /// <remarks>Verified by: QaWinForms independent record file (click counter; text records).</remarks>
    [QaCase("S17-002", "Invoke, set value, send keys", Priority.P0, Fixture.WinForms,
        Tools = "ui_click ui_get_element ui_invoke ui_send_keys ui_set_value", VerifiedBy = typeof(RecordedFactsCheck))]
    public Task InvokeSetValueSendKeys() => Run(async test =>
    {
        await test.Desktop.StartWinForms();

        await test.Step(
            "QaWinForms/oracle-winforms-${fx.appPid}.jsonl has its `ready` record; note the last `click` and `text` "
                + "counters (0 if none)",
            () => test.Records.NoteCounters("QaWinForms/oracle-winforms-${fx.appPid}.jsonl"));

        await test.Call(
            new UiInvoke("id=CountButton", "${fx.appPid}"),
            expect: "success, backend uia-invoke-pattern",
            check: ["ok", "value.success == true", "..backend == uia-invoke-pattern"]);

        await test.Step(
            "exactly one new `click` record in QaWinForms/oracle-winforms-${fx.appPid}.jsonl: the click counter rose "
                + "by 1",
            () => test.Records.OneClick("QaWinForms/oracle-winforms-${fx.appPid}.jsonl"));

        await test.Call(
            new UiSetValue("id=NameBox", "QA", "${fx.appPid}"),
            expect: "success, backend uia-value-pattern",
            check: ["ok", "value.success == true", "..backend == uia-value-pattern"]);

        await test.Call(
            new UiGetElement("id=NameBox", "${fx.appPid}"),
            expect: "the element text includes value=\"QA\"",
            check: ["ok", "value.success == true", "..text ~ value=\"QA\""]);

        await test.Call(
            new UiClick("id=NameBox", "${fx.appPid}"),
            expect: "success: NameBox has keyboard focus",
            check: ["ok", "value.success == true"]);

        await test.Call(
            new UiSendKeys("^{END}", "${fx.appPid}"),
            expect: "success: the caret is at the end of NameBox",
            check: ["ok", "value.success == true"]);

        await test.Call(
            new UiSendKeys("abc", "${fx.appPid}"),
            expect: "success",
            check: ["ok", "value.success == true"]);

        await test.Call(
            new UiGetElement("id=NameBox", "${fx.appPid}"),
            expect: """the element text includes value="QAabc" exactly""",
            check: ["ok", "value.success == true", """..text =~ value="QAabc"(;|$)"""]);

        await test.Step(
            """QaWinForms/oracle-winforms-${fx.appPid}.jsonl has new `text` records "QA", "QAa", "QAab", "QAabc" in """
                + """that order (one per change), and no new `click` record after the invoke's""",
            () => test.Records.TextsAre("QaWinForms/oracle-winforms-${fx.appPid}.jsonl", "QA", "QAa", "QAab", "QAabc"));
    });

    /// <summary>
    /// A tool window lies above the main window that owns it, but the keys belong to the window that is active.
    /// </summary>
    [QaCase("S17-C001", "Keys go to the active window, not to a tool window above it", Priority.P1, Fixture.WinForms,
        Tools = "ui_click ui_get_element ui_send_keys")]
    public Task KeysGoToTheActiveWindow() => Run(async test =>
    {
        await test.Desktop.StartWinForms("--tool-window");

        await test.Call(
            new UiClick("id=NameBox", "${fx.appPid}"),
            expect: "the main window is active",
            check: ["ok", "value.success == true"]);

        await test.Call(
            new UiSendKeys("main", "${fx.appPid}"),
            expect: "the main window takes the keys",
            check: ["ok", "value.success == true"]);

        await test.Call(
            new UiClick("id=ToolBox", "${fx.appPid}"),
            expect: "the tool window is active",
            check: ["ok", "value.success == true"]);

        await test.Call(
            new UiSendKeys("tool", "${fx.appPid}"),
            expect: "the tool window takes the keys",
            check: ["ok", "value.success == true"]);

        await test.Call(
            new UiGetElement("id=NameBox", "${fx.appPid}"),
            expect: "the box of the main window has only the first text",
            check: ["ok", "value.success == true", "..text =~ value=\"main\"(;|$)"]);

        await test.Call(
            new UiGetElement("id=ToolBox", "${fx.appPid}"),
            expect: "the box of the tool window has only the second text",
            check: ["ok", "value.success == true", "..text =~ value=\"tool\"(;|$)"]);
    });

    /// <summary>Each counter increments exactly once.</summary>
    [QaCase("S17-003", "Mouse actions on the target", Priority.P0, Fixture.WinForms,
        Tools = "ui_click ui_double_click ui_drag ui_right_click")]
    public Task MouseActionsOnTheTarget() => Run(async test =>
    {
        await test.Desktop.StartWinForms();

        await test.Call(
            new UiClick("id=CountButton", "${fx.appPid}"),
            expect: "click counter +1",
            check: ["ok", "value.success == true"]);

        await test.Call(
            new UiDoubleClick("id=List", "${fx.appPid}"),
            expect: "double-click counter +1",
            check: ["ok", "value.success == true"]);

        await test.Call(
            new UiRightClick("id=List", "${fx.appPid}"),
            expect: "context menu",
            check: ["ok", "value.success == true"]);

        await test.Call(
            new UiDrag("id=DragSource", "${fx.dropX}", "${fx.dropY}", "${fx.appPid}"),
            expect: "dropped",
            check: ["ok", "value.success == true"]);
    });

    /// <summary>
    /// Removed elements report not found; input to a disabled element is refused with reason disabled and nothing is
    /// sent.
    /// </summary>
    /// <remarks>Verified by: WPF independent record unchanged.</remarks>
    [QaCase("S17-007", "Disabled and removed elements", Priority.P1, Fixture.Wpf,
        Tools = "ui_click ui_double_click ui_get_element ui_invoke ui_right_click",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task DisabledAndRemovedElements() => Run(async test =>
    {
        await test.Desktop.StartWpf();

        await test.Step(
            "wait (max 10 s) for the `removed` record in QaWpf/oracle-wpf-${fx.appPid}.jsonl: QaWpf removes "
                + "RemovedLater 3 s after `ready`, so the absence checks below may only run after this record",
            () => test.Records.Appears("QaWpf/oracle-wpf-${fx.appPid}.jsonl", "removed", seconds: 10));

        await test.Call(
            new UiGetElement("id=DisabledButton", "${fx.appPid}"),
            expect: "success; the element text includes enabled=false",
            check: ["ok", "value.success == true", "..text ~ enabled=false"]);

        await test.Call(
            new UiClick("id=DisabledButton", "${fx.appPid}"),
            expect: """failure: "The element is disabled, so the click was not sent. …"; reason=disabled; """
                + """backend=uia-input""",
            check: ["err", "$text ~ The element is disabled, so the click was not sent"]);

        await test.Call(
            new UiDoubleClick("id=DisabledButton", "${fx.appPid}"),
            expect: "failure; reason=disabled",
            check: ["err", "$text ~ The element is disabled, so the"]);

        await test.Call(
            new UiRightClick("id=DisabledButton", "${fx.appPid}"),
            expect: "failure; reason=disabled",
            check: ["err", "$text ~ The element is disabled, so the"]);

        await test.Call(
            new UiInvoke("id=DisabledButton", "${fx.appPid}"),
            expect: """failure: "The element is disabled, so the invoke was not sent. …"; reason=disabled; """
                + """backend=uia""",
            check: ["err", "$text ~ The element is disabled, so the invoke was not sent"]);

        await test.Call(
            new UiGetElement("id=RemovedLater", "${fx.appPid}"),
            expect: "failure: \"No matching UI element was found.\"",
            check: ["err", "$text ~ No matching UI element was found."]);

        await test.Call(
            new UiClick("id=RemovedLater", "${fx.appPid}"),
            expect: "failure: \"No matching UI element was found for click.\"",
            check: ["err", "$text ~ No matching UI element was found for click."]);

        await test.Step(
            "no new `click` or other input record in QaWpf/oracle-wpf-${fx.appPid}.jsonl",
            () => test.Records.NoInput("QaWpf/oracle-wpf-${fx.appPid}.jsonl"));
    });

    /// <summary>Disabled elements receive no input and the call fails with reason disabled.</summary>
    /// <remarks>Verified by: WPF independent record unchanged.</remarks>
    [QaCase("REG-031", "Input to disabled elements is refused", Priority.P0, Fixture.Wpf,
        Tools = "ui_click ui_drag", VerifiedBy = typeof(RecordedFactsCheck), Suite = "S17")]
    public Task InputToDisabledElementsIsRefused() => Run(async test =>
    {
        await test.Desktop.StartWpf();

        await test.Step(
            "wait (max 10 s) for the `removed` record in QaWpf/oracle-wpf-${fx.appPid}.jsonl (the window is settled)",
            () => test.Records.Appears("QaWpf/oracle-wpf-${fx.appPid}.jsonl", "removed", seconds: 10));

        await test.Call(
            new UiClick("id=DisabledButton", "${fx.appPid}"),
            expect: "failure; reason=disabled",
            check: ["err", "$text ~ The element is disabled, so the"]);

        await test.Call(
            new UiDrag("id=DisabledButton", x: 10, y: 10, "${fx.appPid}"),
            expect: "failure; reason=disabled",
            check: ["err", "$text ~ The element is disabled, so the"]);

        await test.Step(
            "no new input record in QaWpf/oracle-wpf-${fx.appPid}.jsonl",
            () => test.Records.NoInput("QaWpf/oracle-wpf-${fx.appPid}.jsonl"));
    });

    /// <summary>
    /// A target disabled while the tool activates its window receives no input; the call fails with reason disabled.
    /// </summary>
    /// <remarks>Verified by: WPF and cover independent records (no click records).</remarks>
    [QaCase("REG-032", "Enabled state is rechecked after activation", Priority.P0, Fixture.Wpf,
        Tools = "ui_click ui_get_element", VerifiedBy = typeof(RecordedFactsCheck), Suite = "S17")]
    public Task EnabledStateIsRecheckedAfterActivation() => Run(async test =>
    {
        await test.Step(
            "start a fresh QaWpf with the argument --disable-on-activate (outside the debugger); wait for its `ready` "
                + "record in QaWpf/oracle-wpf-<pid>.jsonl, bind appPid and keep its countButton rectangle "
                + "x,y,width,height; record its start time as ${appStart}",
            () => test.Desktop.Start("QaWpf", "--disable-on-activate"));

        await test.Step(
            "start QaCover <x> <y> <width> <height> 120 normal over that rectangle: an ordinary (not topmost) window "
                + "of another process that takes the foreground, so QaWpf is deactivated and arms its handler",
            () => test.Desktop.CoverButton(seconds: 120, topmost: false));

        await test.Call(
            new UiGetElement("id=CountButton", "${fx.appPid}"),
            expect: "found; no enabled=false (still enabled)",
            check: ["ok", "value.success == true", "..text !~ enabled=false"]);

        await test.Call(
            new UiClick("id=CountButton", "${fx.appPid}"),
            expect: """failure: "The element is disabled, so the click was not sent. …"; reason=disabled: the tool """
                + """activated QaWpf to reach the covered button, the Activated handler disabled it, and the state """
                + """was read again before any input""",
            check: ["err", "$text ~ The element is disabled, so the click was not sent"]);

        await test.Step(
            "QaWpf/oracle-wpf-${fx.appPid}.jsonl has the `disabled-on-activate` record and no `click` record; the "
                + "QaCover independent record has no `cover-click` record: no mouse input was sent anywhere",
            () => test.Records.DisabledWithoutClick("QaWpf/oracle-wpf-${fx.appPid}.jsonl"));

        await test.Call(
            new UiGetElement("id=CountButton", "${fx.appPid}"),
            expect: "the element text includes enabled=false",
            check: ["ok", "value.success == true", "..text ~ enabled=false"]);
    });
}
