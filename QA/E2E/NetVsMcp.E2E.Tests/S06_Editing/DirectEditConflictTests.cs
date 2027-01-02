using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S06_Editing;

/// <summary>A direct edit never overwrites what another program saved. In the contract solution.</summary>
public sealed class DirectEditConflictTests(RunFixture fixture) : QaSuite(fixture)
{
    [QaCase("S06-C017", "Direct edits: a change by another program to an open file is not overwritten",
        Priority.P0, Fixture.Contracts,
        Tools = "document_open document_read editor_insert editor_replace")]
    public Task AChangeByAnotherProgramIsNotOverwritten() => Contract(async test =>
    {
        const string Other = "class ChangedByAnotherProgram {}\r\n";
        var path = test.PathOf(Scratch);

        var edits = new (ToolCall Edit, string Expected)[]
        {
            (new EditorInsert(Scratch, 1, 1, "// edit\r\n", saveAfterEdit: true), "// edit\r\n" + Other),
            (new EditorReplace(Scratch, 1, 1, 1, 6, "struct", saveAfterEdit: true), "struct" + Other[5..]),
        };

        foreach (var (edit, expected) in edits)
        {
            await test.Reset();
            await test.Ok(new DocumentOpen(Scratch));
            await File.WriteAllTextAsync(path, Other);

            var refused = await test.Try(edit);

            test.Check(
                await SharedFile.ReadAllTextAsync(path) == Other,
                $"{edit.Tool} overwrote the change of another program.");

            test.Check(
                !refused.Succeeded && refused.Text.Contains("changed on disk", StringComparison.OrdinalIgnoreCase),
                $"{edit.Tool} does not say that the file changed: {refused.Short()}");

            test.Check(await test.Text() == Other, $"After {edit.Tool} the document does not show the new text.");

            await test.Ok(edit);

            test.Check(
                await SharedFile.ReadAllTextAsync(path) == expected,
                $"{edit.Tool} could not be repeated on the new text.");
        }
    });
}
