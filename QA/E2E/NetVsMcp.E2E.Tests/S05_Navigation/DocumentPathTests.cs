using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S05_Navigation;

/// <summary>Opening and reading documents. In the solution with a Unicode path.</summary>
public sealed class DocumentPathTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>Same-name files are never confused.</summary>
    [QaCase("S05-008", "Duplicate file names and Unicode paths", Priority.P1, Fixture.Paths, Tools = "document_read")]
    public Task DuplicateFileNamesAndUnicodePaths() => Run(async test =>
    {
        await test.Call(
            new DocumentRead("${fx.sharedA}"),
            expect: "ProjectA's file: namespace ProjectA; Name => \"ProjectA\"",
            check: ["ok", "path == ${fx.sharedA}", "text ~ namespace ProjectA;", "text ~ Name => \"ProjectA\""]);

        await test.Call(
            new DocumentRead("${fx.sharedB}"),
            expect: "ProjectB's file: namespace ProjectB; Name => \"ProjectB\"",
            check: ["ok", "path == ${fx.sharedB}", "text ~ namespace ProjectB;", "text ~ Name => \"ProjectB\""]);

        await test.Call(
            new DocumentRead("${fx.unicodeFile}"),
            expect: "the file under the Cyrillic/CJK folder and file name is read; its path is echoed unchanged",
            check: ["ok", "path == ${fx.unicodeFile}", "text ~ FX-PATHS unicodeFile"]);
    });
}
