using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S05_Navigation;

/// <summary>Searching files and the editor. In the contract solution.</summary>
public sealed class SearchContractTests(RunFixture fixture) : QaSuite(fixture)
{
    [QaCase("S05-C003", "Documents: solution search finds a known source line", Priority.P0, Fixture.Contracts,
        Tools = "find_in_files")]
    public Task SolutionSearchFindsAKnownSourceLine() => Contract(async test =>
    {
        const string Marker = "REGRESSION_BREAKPOINT";

        test.Check(
            (await SharedFile.ReadAllTextAsync(test.PathOf("Program.cs"))).Contains(Marker),
            "The search marker is missing from the fixture on disk.");

        var found = await test.WaitFor(
            "solution search for the known source line",
            async () =>
                (await test.Ok(new FindInFiles(Marker, filePattern: "*.cs"))).Items().FirstOrDefault(record =>
                    Regex.IsMatch(JsonValue.Text(record), @"Program\.cs.*" + Marker)),
            seconds: 20);

        test.Check(
            Regex.IsMatch(JsonValue.Text(found), @"Program\.cs.*" + Marker),
            "The search found the marker line of Program.cs.");
    });
}
