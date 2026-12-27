using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S05_Navigation;

/// <summary>Searching files and the editor.</summary>
public sealed class SearchTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>Counts equal a ripgrep search.</summary>
    /// <remarks>Verified by: rg over the fixture root.</remarks>
    [QaCase("S05-006", "Find in files and editor find", Priority.P1, Fixture.Console,
        Tools = "editor_find find_in_files", VerifiedBy = typeof(SourceSearchCheck))]
    public Task FindInFilesAndEditorFind() => Run(async test =>
    {
        await test.Call(
            new FindInFiles("${fx.searchText}", filePattern: "*.cs", maxResults: 50, contextLines: 1),
            expect: "every occurrence",
            check:
            [
                "ok",
                "#$ >= 2",
                "$.all*.matchText == IShape",
                """$ has {"position":"QaConsole/Shapes.cs:3:54"}"""
            ]);

        await test.Call(
            new FindInFiles(@"Debugger\w+", useRegex: true),
            expect: "regex matches",
            check: ["ok", """$ has {"matchText":"DebuggerDisplay"}""", @"$.all*.matchText =~ ^Debugger\w+$"]);

        await test.Call(
            new EditorFind("Main", "${fx.program}", matchCase: true, wholeWord: true),
            expect: "matches in the document",
            check: ["ok", "file == ${fx.program}", "#matches == 1", "matches.[0].position == 13:23"]);
    });
}
