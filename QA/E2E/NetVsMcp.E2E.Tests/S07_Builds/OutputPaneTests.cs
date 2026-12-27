using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S07_Builds;

/// <summary>Writing, reading and clearing output panes.</summary>
public sealed class OutputPaneTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>No silent truncation or mangling.</summary>
    [QaCase("S07-DT01", "Output pane Unicode and long text", Priority.P1, Fixture.Console,
        Tools = "output_read output_write", VerifiedBy = typeof(WholePaneCheck))]
    public Task OutputPaneUnicodeAndLongText() => Run(async test =>
    {
        await test.Call(
            new OutputWrite("漢字 😀 " + new string('x', 10000), "QA Data"),
            check: ["ok", "$ == true"]);

        await test.Call(
            new OutputRead("QA Data", maxChars: 20000),
            expect: "identical text; truncation flag false",
            check: ["ok", "text =~ ^漢字 😀 x+", "truncated != true"]);

        await test.Call(
            new OutputRead("QA Data", maxChars: 100),
            expect: "truncation reported",
            check: ["ok", "truncated == true", "#text <= 100"]);
    });

    /// <summary>Reads reflect each write immediately, including identical writes without newline.</summary>
    [DependsOnLanguage]
    [QaCase("S07-006", "Output panes: list, write, read, clear", Priority.P0, Fixture.Console,
        Tools = "output_clear output_list_panes output_read output_write")]
    public Task OutputPanesListWriteReadClear() => Run(async test =>
    {
        await test.Call(
            new OutputListPanes(),
            expect: "Build and Debug present (VS creates General only when something writes to it)",
            check: ["ok", "$ ~ \"${run.buildPane}\"", "$ ~ \"${run.debugPane}\""]);

        await test.Call(
            new OutputWrite("MARKER-1", "QA Pane"),
            expect: "created and visible",
            check: ["ok", "$ == true"]);

        await test.Call(
            new OutputWrite("MARKER-1", "QA Pane"),
            expect: "repeated identical write visible as a second append",
            check: ["ok", "$ == true"]);

        await test.Call(
            new OutputWrite("   ", "QA Pane"),
            expect: "whitespace-only write",
            check: ["ok", "$ == true"]);

        await test.Call(
            new OutputRead("QA Pane"),
            expect: "MARKER-1MARKER-1   ",
            check: ["ok", "text == \"MARKER-1MARKER-1   \""]);

        await test.Call(
            new OutputClear("QA Pane"),
            expect: "cleared",
            check: ["ok", "$ == true"]);
    });

    /// <summary>Unknown panes are rejected, never read as empty.</summary>
    [QaCase("S07-007", "Unknown pane names", Priority.P1, Fixture.Console, Tools = "output_clear output_read")]
    public Task UnknownPaneNames() => Run(async test =>
    {
        await test.Call(
            new OutputRead("No Such Pane"),
            expect: "error listing available panes",
            check: ["err:invalid_request", "$text ~ No Such Pane", "$text ~ Build"]);

        await test.Call(
            new OutputClear("No Such Pane"),
            expect: "error listing available panes",
            check: ["err:invalid_request", "$text ~ No Such Pane", "$text ~ Build"]);
    });

    /// <summary>Each write, including repeats and whitespace, is visible on the next read.</summary>
    /// <remarks>Verified by: Exact pane text.</remarks>
    [QaCase("REG-007", "Output writes are readable immediately", Priority.P0, Fixture.Console,
        Tools = "output_read output_write", VerifiedBy = typeof(WhitespaceOutputCheck), Suite = "S07")]
    public Task OutputWritesAreReadableImmediately() => Run(async test =>
    {
        await test.Call(
            new OutputWrite("M", "QA Reg"),
            check: ["ok", "$ == true"]);

        await test.Call(
            new OutputWrite("M", "QA Reg"),
            check: ["ok", "$ == true"]);

        await test.Call(
            new OutputRead("QA Reg"),
            expect: "MM",
            check: ["ok", "text == \"MM\""]);
    });
}
