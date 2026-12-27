using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S05_Navigation;

/// <summary>Opening and reading documents.</summary>
public sealed class DocumentTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>
    /// The pages concatenate to the 20,000-line file byte for byte; no gap, overlap or oversize page.
    /// </summary>
    /// <remarks>Verified by: SHA-256 of the concatenation against the bound hash of Large.txt.</remarks>
    [QaCase("S05-DT01", "Large document read in pages is complete", Priority.P1, Fixture.Console,
        Tools = "document_read", VerifiedBy = typeof(WholeFileCheck))]
    public Task LargeDocumentReadInPagesIsComplete() => Run(async test =>
    {
        await test.Call(
            new DocumentRead("${fx.largeFile}", startLine: 1),
            expect: """page 1: text starts with "line 00001 of 20000\n"; totalLines 20001 (the final newline starts """
                + """an empty last line); truncated, with nextLine/nextColumn (each response is capped at 65536 """
                + """UTF-16 code units, the file has 400,000); save them as ${nextLine} and ${nextColumn}""",
            check:
            [
                "ok",
                @"text =~ ^line 00001 of 20000\n",
                "totalLines == 20001",
                "truncated == true",
                "nextLine exists",
                "#text <= 65536"
            ],
            capture: ["nextLine", "nextColumn"]);

        await test.Call(
            new DocumentRead("${fx.largeFile}", startLine: "${nextLine}", startColumn: "${nextColumn}"),
            expect: "the next page, continuing exactly where page 1 stopped (possibly mid-line); save the new "
                + "nextLine/nextColumn",
            check: ["ok", "startLine == ${nextLine}", "truncated == true", "#text <= 65536"],
            capture: ["nextLine", "nextColumn"]);

        await test.Step(
            "repeat the previous step with the returned nextLine/nextColumn until a response is not truncated (7 "
                + "pages in all for 400,000 characters at 65,536 per page); no page may exceed 65,536 UTF-16 code "
                + "units",
            () => test.Replay.ReadAllTextPages(),
            check: ["lastHasNext == false", "pages == 7", "maxPageUtf16 <= 65536"]);

        await test.Step(
            "concatenate the pages' text in order: it has exactly 20,000 lines `line 00001 of 20000` .. "
                + @"`line 20000 of 20000` in order, each ending with \n, and nothing else; "
                + "its UTF-8 bytes have the SHA-256 that fixture-bindings.json records for QaConsole/Data/Large.txt",
            () => test.Replay.PagesEqualFile("QaConsole/Data/Large.txt"),
            check: ["lines == 20000", "ordered == true", "endsWithNewline == true", "shaMatches == true"]);

        await test.Call(
            new DocumentRead("${fx.largeFile}", startLine: 20002),
            expect: "past EOF: empty text, lineCount 0",
            check: ["ok", "text == \"\"", "lineCount == 0"]);
    });

    /// <summary>Reads return exact disk text and positions.</summary>
    /// <remarks>Verified by: Read the file from disk.</remarks>
    [QaCase("S05-001", "Open, list, activate, read and close a document", Priority.P0, Fixture.Console,
        Tools = "document_active document_close document_list document_open document_read",
        VerifiedBy = typeof(DocumentTextCheck))]
    public Task OpenListActivateReadAndCloseADocument() => Run(async test =>
    {
        await test.Call(
            new DocumentOpen("${fx.program}"),
            expect: "opened",
            check: ["ok", "$ == ${fx.program}"]);

        await test.Call(
            new DocumentList(),
            expect: "contains Program.cs",
            check: ["ok", """$ has {"path":"${fx.program}"}"""]);

        await test.Call(
            new DocumentActive(),
            expect: "Program.cs",
            check: ["ok", "$ == ${fx.program}"]);

        await test.Call(
            new DocumentRead("${fx.program}", startLine: 1, lineCount: 20),
            expect: "matches disk lines 1-20",
            check:
            [
                "ok",
                "path == ${fx.program}",
                "startLine == 1",
                "lineCount == 20",
                "text =~ ^using System",
                "text =~ namespace QaConsole;"
            ]);

        await test.Call(
            new DocumentClose("${fx.program}"),
            expect: "closed",
            check: ["ok", "$ == true"]);
    });

    /// <summary>Requested files open; missing paths reported.</summary>
    [QaCase("S05-007", "Open relevant files", Priority.P1, Fixture.Console,
        Tools = "document_list open_relevant_files")]
    public Task OpenRelevantFiles() => Run(async test =>
    {
        await test.Call(
            new OpenRelevantFiles(new[] { "${fx.program}", "${fx.interfaceFile}" }),
            expect: "both opened",
            check: ["ok", """$ == ["${fx.program}","${fx.interfaceFile}"]"""]);

        await test.Call(
            new DocumentList(),
            expect: "both listed",
            check: ["ok", """$ has {"path":"${fx.program}"}""", """$ has {"path":"${fx.interfaceFile}"}"""]);
    });

    /// <summary>Invalid ranges and missing files are actionable.</summary>
    [QaCase("S05-009", "Read boundaries", Priority.P1, Fixture.Console, Tools = "document_read")]
    public Task ReadBoundaries() => Run(async test =>
    {
        await test.Call(
            new DocumentRead("${fx.program}", startLine: 0),
            expect: "rejected: lines are 1-based; buffer and disk unchanged",
            check: ["err", "$text ~ greater than zero"]);

        await test.Call(
            new DocumentRead("${fx.program}", startLine: 100000),
            expect: "empty text with lineCount 0 past EOF; buffer and disk unchanged",
            check: ["ok", "text == \"\"", "lineCount == 0", "startLine == 100000", "totalLines >= 1"]);

        await test.Call(
            new DocumentRead("Missing/File.cs"),
            expect: "not-found error",
            check: ["err:invalid_request", "$text ~ not found on disk"]);
    });
}
