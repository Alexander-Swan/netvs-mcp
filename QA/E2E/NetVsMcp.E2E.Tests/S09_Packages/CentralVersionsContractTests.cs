using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S09_Packages;

/// <summary>Projects whose package versions are in Directory.Packages.props. In the main solution.</summary>
public sealed class CentralVersionsContractTests(RunFixture fixture) : QaSuite(fixture)
{
    [QaCase("S09-004", "Packages: versions of central package management are listed", Priority.P1, Fixture.Console,
        Tools = "nuget_list project_dependencies solution_add_project")]
    public Task VersionsOfCentralPackageManagementAreListed() => Contract(async test =>
    {
        const string Project = """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>
              <ItemGroup>
                <PackageReference Include="xunit" />
                <PackageReference Include="coverlet.collector" />
                <PackageReference Include="xunit.runner.visualstudio" VersionOverride="3.1.4" />
              </ItemGroup>
            </Project>
            """;

        const string Versions = """
            <Project>
              <PropertyGroup>
                <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
                <CoverletVersion>6.0.4</CoverletVersion>
              </PropertyGroup>
              <ItemGroup>
                <PackageVersion Include="xunit" Version="2.9.3" />
                <PackageVersion Include="coverlet.collector" Version="$(CoverletVersion)" />
                <PackageVersion Include="xunit.runner.visualstudio" Version="3.0.0" />
              </ItemGroup>
            </Project>
            """;

        // Cleanup removes files the fixture does not have.
        var folder = test.Run.Files.PathOf("QaCentral");
        var project = Path.Combine(folder, "QaCentral.csproj");
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(project, Project);
        await File.WriteAllTextAsync(Path.Combine(folder, "Directory.Packages.props"), Versions);
        await test.Ok(new SolutionAddProject(project));

        var listed = (await test.Ok(new NugetList("QaCentral"))).Items("packages");
        CheckVersions(test, "nuget_list", listed, "id");

        var dependencies = await test.Ok(new ProjectDependencies("QaCentral"));
        CheckVersions(test, "project_dependencies", dependencies.Items("packageReferences"), "name");
    });

    private static void CheckVersions(ContractSteps test, string tool, List<object?> packages, string nameField)
    {
        string[] expected = ["coverlet.collector 6.0.4", "xunit 2.9.3", "xunit.runner.visualstudio 3.1.4"];

        var actual = packages
            .Select(package => $"{package.GetString(nameField)} {package.GetString("version")}")
            .Order(StringComparer.Ordinal);

        test.Check(
            actual.SequenceEqual(expected),
            $"{tool} does not list the central versions: {Json.Write(packages)}");
    }
}
