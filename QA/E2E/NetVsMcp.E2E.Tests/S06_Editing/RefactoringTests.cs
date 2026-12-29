using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S06_Editing;

/// <summary>Rename, code actions, format and cleanup.</summary>
public sealed class RefactoringTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>All references renamed and the build stays clean.</summary>
    /// <remarks>Verified by: Grep old/new names.</remarks>
    [QaCase("S06-006", "Rename preview and apply", Priority.P0, Fixture.Console,
        Tools = "build_and_get_errors rename_symbol_apply rename_symbol_preview",
        VerifiedBy = typeof(RenamedTextCheck))]
    public Task RenamePreviewAndApply() => Run(async test =>
    {
        await test.Call(
            new RenameSymbolPreview("${fx.program}", "${fx.declLine}", "${fx.declColumn}", "RenamedQa"),
            expect: "every reference listed",
            check:
            [
                "ok",
                """#changes.["${fx.program}"] == 2""",
                """changes.["${fx.program}"] has {"start":"${fx.callLine}:${fx.callColumn}","newText":"RenamedQa"}""",
                """changes.["${fx.program}"] has {"start":"${fx.declLine}:${fx.declColumn}","newText":"RenamedQa"}"""]);

        await test.Call(
            new RenameSymbolApply("${fx.program}", "${fx.declLine}", "${fx.declColumn}", "RenamedQa"),
            expect: "applied",
            check: ["ok", "outcome == applied", """files == ["${fx.program}"]"""]);

        await test.Call(
            new BuildAndGetErrors(),
            expect: "0 errors",
            check: ["ok", "build.outcome == completed", "build.lastBuildInfo == 0", "..errors !exists"]);
    });

    /// <summary>Revert restores byte-identical text.</summary>
    /// <remarks>Verified by: Hash before/after.</remarks>
    [QaCase("S06-007", "Code actions list, preview, apply, revert", Priority.P0, Fixture.Console,
        Tools = "code_actions_apply code_actions_list code_actions_preview code_actions_revert code_workspace_symbols",
        VerifiedBy = typeof(FilesUnchangedCheck))]
    public Task CodeActionsListPreviewApplyRevert() => Run(async test =>
    {
        await test.Call(
            new CodeWorkspaceSymbols("RenamedQa"),
            expect: "none: Visual Studio has read the files that were restored after the rename case; until then every "
                + "action is refused as stale",
            check: ["poll:20", "ok", "$text !~ Program.cs"]);

        await test.Call(
            new CodeActionsList("${fx.actionFile}", "${fx.actionLine}", "${fx.actionColumn}"),
            expect: "wait up to 30 seconds for the C# workspace; select the Convert to hex action at the marked "
                + "numeric literal, never an assumed first index",
            check: ["ok", """$ has {"title":"Convert number > Convert to hex"}"""],
            capture: ["actionId"],
            select: new("actionId", "title", "Convert number > Convert to hex"));

        await test.Call(
            new CodeActionsPreview("${fx.actionFile}", "${fx.actionLine}", "${fx.actionColumn}", "${actionId}"),
            expect: "diff converts 123 to 0x7B without applying",
            check: ["ok", "title == Convert number > Convert to hex", "$text ~ 0x7B", "$text ~ 123"]);

        await test.Call(
            new CodeActionsApply("${fx.actionFile}", "${fx.actionLine}", "${fx.actionColumn}", actionId: "${actionId}"),
            expect: "applied",
            check: ["ok", "outcome == applied", """files == ["${fx.actionFile}"]"""],
            capture: ["recoveryId"]);

        await test.Call(
            new CodeActionsRevert("${recoveryId}"),
            expect: "reverted",
            check: ["ok", "outcome == reverted", """files == ["${fx.actionFile}"]"""]);
    });

    /// <summary>
    /// Formatting is effective, idempotent and preserves source; command/status reporting is honest about
    /// organize-import support.
    /// </summary>
    /// <remarks>
    /// Verified by: Compare the two live-buffer reads, the fixture's non-whitespace tokens and unchanged disk hash.
    /// </remarks>
    [QaCase("S06-008", "Format, organize and cleanup", Priority.P1, Fixture.Console,
        Tools = "document_cleanup document_read format_and_organize", VerifiedBy = typeof(FormattedTextCheck))]
    public Task FormatOrganizeAndCleanup() => Run(async test =>
    {
        await test.Call(
            new FormatAndOrganize("${fx.messyFile}", saveAfterCleanup: false),
            expect: "reports the format and organize-imports commands it ran, without saving",
            check:
            [
                "ok",
                "cleanup.command == Edit.FormatDocument, Edit.RemoveAndSort",
                "cleanup.importsOrganized == true",
                @"$text =~ (?i)Edit\.FormatDocument|command"
            ]);

        await test.Call(
            new DocumentRead("${fx.messyFile}"),
            expect: "the buffer is formatted (Sum on its own indented lines) and the usings are gone: implicit usings "
                + "make all four unnecessary, so Remove and Sort drops them; the code is unchanged",
            check:
            [
                "ok",
                "@nsha:text != ${nsha:file:${fx.messyFile}}",
                "text !~ using System",
                @"text =~ \n    public static int Sum\(List<int> values\)\r?\n    \{",
                "text ~ return values.Sum();",
                """text ~ public static string Join(IEnumerable<string> parts) => string.Join(",", parts);"""],
            capture: ["formattedText=text"]);

        await test.Call(
            new DocumentCleanup("${fx.messyFile}", saveAfterCleanup: false),
            expect: "reports the command actually executed; a second formatting pass is idempotent",
            check: ["ok", "command == Edit.FormatDocument"]);

        await test.Call(
            new DocumentRead("${fx.messyFile}"),
            expect: "same buffer text as after the first pass; disk bytes still equal the bound baseline",
            check: ["ok", "@nsha:text == ${nsha:formattedText}"]);
    });

    /// <summary>VB rename lists all references and only them.</summary>
    /// <remarks>Verified by: Fixture markers vbDecl*/vbCall*.</remarks>
    [QaCase("S06-010", "VB edits and rename", Priority.P1, Fixture.VisualBasic,
        Tools = "code_find_references rename_symbol_preview", VerifiedBy = typeof(VisualBasicSourcesCheck))]
    public Task VBEditsAndRename() => Run(async test =>
    {
        await test.Call(
            new RenameSymbolPreview("${fx.vbDeclFile}", "${fx.vbDeclLine}", "${fx.vbDeclColumn}", "RenamedVb"),
            expect: "renames Twice: the declaration ${fx.vbDeclFile}:${fx.vbDeclLine} and the call site "
                + "${fx.vbFile}:${fx.vbCallLine}; no other edits",
            check:
            [
                "ok",
                """changes.["${fx.vbDeclFile}"] == """
                    + """[{"start":"${fx.vbDeclLine}:${fx.vbDeclColumn}","end":"${fx.vbDeclLine}:26","""
                    + "\"newText\":\"RenamedVb\"}]",
                """#changes.["${fx.vbFile}"] == 1""",
                "#changes == 2"]);

        await test.Call(
            new CodeFindReferences("${fx.vbDeclFile}", "${fx.vbDeclLine}", "${fx.vbDeclColumn}"),
            expect: "the same two locations",
            check: ["ok", """references == [{"location":"${fx.vbFile}:${fx.vbCallLine}:${fx.vbCallColumn}"}]"""]);
    });
}
