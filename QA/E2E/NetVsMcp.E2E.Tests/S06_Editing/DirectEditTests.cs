using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S06_Editing;

/// <summary>Edits written straight to a document.</summary>
public sealed class DirectEditTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>Each file keeps its BOM state and line endings; only the inserted line differs.</summary>
    /// <remarks>Verified by: Byte diff against the baseline.</remarks>
    [QaCase("S06-DT01", "Line endings and BOM are preserved by edits", Priority.P1, Fixture.Console,
        Tools = "editor_insert", VerifiedBy = typeof(InsertedLineCheck))]
    public Task LineEndingsAndBOMArePreservedByEdits() => Run(async test =>
    {
        await test.Call(
            new EditorInsert("${fx.crlfBomFile}", line: 2, column: 1, "// d01\r\n", saveAfterEdit: true),
            check: ["ok"]);

        await test.Call(
            new EditorInsert("${fx.lfNoBomFile}", line: 2, column: 1, "// d01\n", saveAfterEdit: true),
            check: ["ok"]);
    });

    /// <summary>Surrogate pairs and combining marks survive.</summary>
    /// <remarks>Verified by: UTF-8 bytes on disk.</remarks>
    [QaCase("S06-DT02", "Unicode round trip through write and read", Priority.P1, Fixture.Console,
        Tools = "document_read document_write", VerifiedBy = typeof(UnicodeBytesCheck))]
    public Task UnicodeRoundTripThroughWriteAndRead() => Run(async test =>
    {
        await test.Call(
            new DocumentWrite("${run.root}/unicode.cs", "// é 漢字 😀 é\n", createIfMissing: true, saveAfterWrite: true),
            check: ["ok"]);

        await test.Call(
            new DocumentRead("${run.root}/unicode.cs"),
            expect: "identical text",
            check: ["ok", @"text =~ ^// é 漢字 😀 é\n\Z"]);
    });

    /// <summary>Disk bytes equal the expected text.</summary>
    /// <remarks>Verified by: Read file bytes.</remarks>
    [QaCase("S06-001", "Direct write, insert, replace, save", Priority.P0, Fixture.Console,
        Tools = "document_save document_write editor_insert editor_replace", VerifiedBy = typeof(SavedTextCheck))]
    public Task DirectWriteInsertReplaceSave() => Run(async test =>
    {
        await test.Call(
            new DocumentWrite("${run.root}/Scratch.cs", "class A {}\n", createIfMissing: true),
            expect: "created unsaved",
            check: ["ok", "..isSaved == false", "..path ~ Scratch.cs"]);

        await test.Call(
            new EditorInsert("${run.root}/Scratch.cs", line: 1, column: 1, "// head\n"),
            expect: "inserted",
            check: ["ok"]);

        await test.Call(
            new EditorReplace("${run.root}/Scratch.cs", startLine: 2, startColumn: 7, endLine: 2, endColumn: 8, "B"),
            expect: "replaced",
            check: ["ok"]);

        await test.Call(
            new DocumentSave("${run.root}/Scratch.cs"),
            expect: "saved",
            check: ["ok", "..isSaved == true"]);
    });

    /// <summary>Selection round-trips.</summary>
    [QaCase("S06-002", "Goto line and selection", Priority.P1, Fixture.Console,
        Tools = "editor_goto_line selection_get selection_set")]
    public Task GotoLineAndSelection() => Run(async test =>
    {
        await test.Call(
            new EditorGotoLine("${fx.program}", line: 11, column: 5),
            expect: "caret moved",
            check: ["ok", "$ == true"]);

        await test.Call(
            new SelectionGet(),
            expect: "the caret is there and nothing is selected",
            check: ["ok", "isEmpty == true", @"location =~ ^${fx.program}:11:5(-11:5)?$"]);

        await test.Call(
            new SelectionSet("${fx.program}", startLine: 10, startColumn: 1, endLine: 12, endColumn: 1),
            expect: "selected",
            check: ["ok", "$ == true"]);

        await test.Call(
            new SelectionGet(),
            expect: "the same range and text",
            check:
            [
                "ok",
                "location == ${fx.program}:10:1-12:1",
                "isEmpty == false",
                @"text =~ ^\{\n    public static int WorkerCount;\n$"
            ]);
    });

    /// <summary>Unsaved edits are never silently lost or saved.</summary>
    /// <remarks>Verified by: Disk unchanged.</remarks>
    [QaCase("S06-009", "Close dirty document policies", Priority.P1, Fixture.Console,
        Tools = "document_close editor_insert", VerifiedBy = typeof(FilesUnchangedCheck))]
    public Task CloseDirtyDocumentPolicies() => Run(async test =>
    {
        await test.Call(
            new EditorInsert("${fx.program}", line: 1, column: 1, "// dirty\n"),
            check: ["ok"]);

        await test.Call(
            new DocumentClose("${fx.program}"),
            expect: "refuses to discard by default",
            check: ["err", "document.isSaved == false", "$text ~ unsaved changes"]);

        await test.Call(
            new DocumentClose("${fx.program}", "discard", allowDirtyDiscard: true),
            expect: "closed without saving",
            check: ["ok", "$ == true"]);
    });
}
