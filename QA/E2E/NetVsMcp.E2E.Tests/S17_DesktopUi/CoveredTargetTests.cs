using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S17_DesktopUi;

/// <summary>A click never lands on something that covers the target.</summary>
public sealed class CoveredTargetTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>No click lands on the covering window or control; an uncovered click still works.</summary>
    /// <remarks>Verified by: Counters of both apps.</remarks>
    [QaCase("S17-004", "Covered target refuses the click", Priority.P0, Fixture.Wpf,
        Tools = "ui_click ui_invoke ui_wait_for_element", VerifiedBy = typeof(RecordedFactsCheck))]
    public Task CoveredTargetRefusesTheClick() => Run(async test =>
    {
        await test.Step(
            "start QaWpf (owned, outside the debugger) and wait for its `ready` record in "
                + "QaWpf/oracle-wpf-${fx.appPid}.jsonl; bind appPid and keep its countButton rectangle "
                + "x,y,width,height; record its start time as ${appStart}",
            () => test.Desktop.Start("QaWpf"));

        await test.Step(
            "start QaCover <x> <y> <width> <height> 120 from another process over that rectangle (a topmost window) "
                + "and wait until it shows",
            () => test.Desktop.CoverButton(seconds: 120, topmost: true));

        await test.Call(
            new UiClick("id=CountButton", "${fx.appPid}"),
            expect: """failure: "The element is covered by another window, so the click was not sent. Bring the """
                + """target window to the front and retry, or use ui_invoke."; reason=covered (activating QaWpf """
                + """cannot lift it above a topmost window)""",
            check: ["err", "$text ~ The element is covered by another window, so the click was not sent"]);

        await test.Step(
            "no new `click` record in QaWpf/oracle-wpf-${fx.appPid}.jsonl and no `cover-click` in QaCover's "
                + "independent record; close QaCover",
            () => test.Records.NothingClicked("QaWpf/oracle-wpf-${fx.appPid}.jsonl"));

        await test.Call(
            new UiInvoke("id=OpenDialog", "${fx.appPid}"),
            expect: "success; backend=uia-invoke-pattern (the modal opens; invoke uses no mouse input)",
            check: ["ok", "value.success == true", "..backend == uia-invoke-pattern"]);

        await test.Call(
            new UiWaitForElement("name=QA Dialog", "${fx.appPid}", timeoutMilliseconds: 5000),
            expect: "success: the same-process dialog window",
            check: ["ok", "value.success == true", "..text ~ name=\"QA Dialog\""]);

        await test.Step(
            "compare the dialog's bounds with the countButton rectangle: this run's next step is only meaningful if "
                + "the dialog covers the button's centre; if it does not, record the geometry and mark the next step "
                + "not applicable",
            () => test.Desktop.DialogOverButton());

        await test.Call(
            new UiClick("id=CountButton", "${fx.appPid}"),
            expect: """failure: "The element is covered by another window, so the click was not sent. Bring the """
                + """target window to the front and retry, or use ui_invoke."; reason=covered (another window of """
                + """the same process is at the point)""",
            check: ["err", "$text =~ (covered by another window|window is disabled, usually by an open modal dialog)"]);

        await test.Call(
            new UiInvoke("name=Cancel", "${fx.appPid}"),
            expect: "success: the dialog closes",
            check: ["ok", "value.success == true"]);

        await test.Step(
            "a `dialog` record with text Cancel in QaWpf/oracle-wpf-${fx.appPid}.jsonl; still no new `click` record",
            () => test.Records.DialogClosedWith("QaWpf/oracle-wpf-${fx.appPid}.jsonl", "Cancel"));

        await test.Call(
            new UiClick("id=CoveredButton", "${fx.appPid}"),
            expect: """failure: "The element is covered by another window, so the click was not sent. Bring the """
                + """target window to the front and retry, or use ui_invoke."; reason=covered (the sibling Overlay """
                + """is the element at the point)""",
            check: ["err", "$text ~ The element is covered by another window, so the click was not sent"]);

        await test.Step(
            "no `covered-click` and no `overlay-click` record",
            () => test.Records.NoCoveredClick());

        await test.Call(
            new UiClick("id=CountButton", "${fx.appPid}"),
            expect: "success (positive control: nothing covers it now)",
            check: ["ok", "value.success == true"]);

        await test.Step(
            "exactly one new `click` record",
            () => test.Records.OneClick());
    });

    /// <summary>Covered targets refuse input; covering app counters unchanged.</summary>
    /// <remarks>Verified by: Counters of both apps.</remarks>
    [QaCase("REG-008", "Clicks never reach a covering window or control", Priority.P0, Fixture.Wpf,
        Tools = "ui_click", VerifiedBy = typeof(NoClickRecordedCheck), Suite = "S17")]
    public Task ClicksNeverReachACoveringWindowOrControl() => Run(async test =>
    {
        await test.Desktop.StartWpf();

        await test.Call(
            new UiClick("id=CoveredButton", "${fx.appPid}"),
            expect: "'covered' error",
            check: ["err", "$text ~ The element is covered by another window, so the click was not sent"]);
    });
}
