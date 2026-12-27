using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S09_Packages;

/// <summary>Files with central versions that are broken or not in use. In the contract solution.</summary>
public sealed class PackageVersionContractTests(RunFixture fixture) : QaSuite(fixture)
{
    private const string Project = """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>
          <ItemGroup><PackageReference Include="xunit" REFERENCE /></ItemGroup>
        </Project>
        """;

    [QaCase("S09-C001", "Packages: one broken file of versions does not hide the other projects", Priority.P1,
        Fixture.Contracts, Tools = "nuget_list solution_add_project")]
    public Task OneBrokenFileDoesNotHideTheOthers() => Contract(async test =>
    {
        await AddAsync(test, "Healthy", "Version=\"2.9.3\"", "<Project />");
        var folder = await AddAsync(test, "Damaged", "Version=\"2.9.2\"", "<Project />");
        await File.WriteAllTextAsync(Path.Combine(folder, "Directory.Packages.props"), "<Project><ItemGroup>");

        var listed = await test.Try(new NugetList());

        test.Check(
            listed.Succeeded && listed.Text.Contains("2.9.3"),
            $"A broken file next to one project hides the packages of the others: {listed.Short()}");
    });

    [QaCase("S09-C002", "Packages: central versions that are not in use are not reported", Priority.P2,
        Fixture.Contracts, Tools = "nuget_list solution_add_project")]
    public Task UnusedCentralVersionsAreNotReported() => Contract(async test =>
    {
        // Without ManagePackageVersionsCentrally NuGet does not read the PackageVersion items.
        const string Versions = """
            <Project><ItemGroup><PackageVersion Include="xunit" Version="2.9.1" /></ItemGroup></Project>
            """;

        await AddAsync(test, "Unmanaged", "", Versions);
        var listed = await test.Ok(new NugetList("Unmanaged"));

        test.Check(JsonValue.Text(listed).Contains("xunit"), "The package is not listed.");

        test.Check(
            !JsonValue.Text(listed).Contains("2.9.1"),
            $"A central version is reported although NuGet ignores it: {Json.Write(listed)}");
    });

    /// <summary>Cleanup removes files the fixture does not have.</summary>
    private static async Task<string> AddAsync(ContractSteps test, string name, string reference, string versions)
    {
        var folder = test.Run.Files.PathOf(name);
        var project = Path.Combine(folder, name + ".csproj");
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, "Directory.Packages.props"), versions);
        await File.WriteAllTextAsync(project, Project.Replace("REFERENCE", reference));
        await test.Ok(new SolutionAddProject(project));

        return folder;
    }
}
