using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S05_Navigation;

/// <summary>The labels of the symbols of a document.</summary>
public sealed class SymbolLabelTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>The program has anonymous types, which have no name of their own.</summary>
    [QaCase("S05-C007", "Document symbols: each has a name, a kind and a full path", Priority.P2,
        Fixture.Console, Tools = "code_document_symbols")]
    public Task EachSymbolHasANameAndAFullPath() => Contract(async test =>
    {
        var program = test.FixtureText("program");
        var fullPath = test.Run.Files.PathOf(program);

        var labels = (await test.Ok(new CodeDocumentSymbols(program)))
            .Items()
            .OfType<string>()
            .ToArray();

        test.Check(labels.Length > 0, "The program has symbols.");

        var wrong = labels
            .Where(label => !Regex.IsMatch(label, @"^\S.* \(\w+\) " + Regex.Escape(fullPath) + @":\d+:\d+$"))
            .ToArray();

        test.Check(
            wrong.Length == 0,
            $"{wrong.Length} of {labels.Length} labels have no name or no full path, the first: "
                + wrong.FirstOrDefault());
    });
}
