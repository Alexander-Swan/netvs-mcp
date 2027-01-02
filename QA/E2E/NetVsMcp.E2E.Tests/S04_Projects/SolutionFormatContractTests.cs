using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S04_Projects;

/// <summary>Solution files other than <c>.slnx</c>. Cleanup returns to the contract solution.</summary>
public sealed class SolutionFormatContractTests(RunFixture fixture) : QaSuite(fixture)
{
    private const string Project = """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFramework>net10.0</TargetFramework>
          </PropertyGroup>
        </Project>
        """;

    /// <summary>The project type of an SDK-style C# project in a <c>.sln</c> file.</summary>
    private const string SdkProject = "{9A19103F-16F7-4668-BE54-9A1E7A4F7556}";

    private const string Solution = """

        Microsoft Visual Studio Solution File, Format Version 12.00
        # Visual Studio Version 17
        Project("SDK") = "FormatApp", "FormatApp\FormatApp.csproj", "{11111111-1111-4111-8111-111111111111}"
        EndProject
        Project("SDK") = "FormatLib", "FormatLib\FormatLib.csproj", "{22222222-2222-4222-8222-222222222222}"
        EndProject
        Global
        	GlobalSection(SolutionConfigurationPlatforms) = preSolution
        		Debug|Any CPU = Debug|Any CPU
        	EndGlobalSection
        	GlobalSection(ProjectConfigurationPlatforms) = postSolution
        		{11111111-1111-4111-8111-111111111111}.Debug|Any CPU.ActiveCfg = Debug|Any CPU
        		{11111111-1111-4111-8111-111111111111}.Debug|Any CPU.Build.0 = Debug|Any CPU
        		{22222222-2222-4222-8222-222222222222}.Debug|Any CPU.ActiveCfg = Debug|Any CPU
        		{22222222-2222-4222-8222-222222222222}.Debug|Any CPU.Build.0 = Debug|Any CPU
        	EndGlobalSection
        EndGlobal

        """;

    private const string Filter = """
        {
          "solution": {
            "path": "Formats.sln",
            "projects": [ "FormatApp\\FormatApp.csproj" ]
          }
        }
        """;

    [QaCase("S04-C014", "Solutions: a .sln file and a solution filter are opened and built", Priority.P1,
        Fixture.Contracts, Tools = "build_solution find_in_files project_list solution_info solution_open")]
    public Task ASlnFileAndAFilterAreOpenedAndBuilt() => Contract(async test =>
    {
        var folder = test.Run.Files.PathOf("Formats");

        foreach (var name in new[] { "FormatApp", "FormatLib" })
        {
            var projectFolder = Path.Combine(folder, name);
            Directory.CreateDirectory(projectFolder);
            await File.WriteAllTextAsync(Path.Combine(projectFolder, name + ".csproj"), Project);
            await File.WriteAllTextAsync(Path.Combine(projectFolder, "Code.cs"), $"class {name}Code {{}}\r\n");
        }

        var solution = Path.Combine(folder, "Formats.sln");
        var filter = Path.Combine(folder, "Formats.slnf");
        await File.WriteAllTextAsync(solution, Solution.Replace("SDK", SdkProject).ReplaceLineEndings("\r\n"));
        await File.WriteAllTextAsync(filter, Filter);

        // The filter comes first, so that only its own build can have made the output.
        foreach (var (path, hasLibrary) in new[] { (filter, false), (solution, true) })
        {
            var name = Path.GetFileName(path);
            await test.Ok(new SolutionOpen(path));
            var info = Json.Write(await test.Ok(new SolutionInfo()));
            test.Check(info.Contains("Formats.sln"), $"{name} is not the open solution: {info}");

            // A project that the filter leaves out is listed as not loaded.
            var projects = await test.Ok(new ProjectList());

            var loaded = projects.Items()
                .Where(project => project.Get("loaded") is not false)
                .Select(project => project.GetString("name"));

            test.Check(
                string.Join(' ', loaded) == (hasLibrary ? "FormatApp FormatLib" : "FormatApp"),
                $"{name} has other projects: {Json.Write(projects)}");

            var found = Json.Write(await test.Ok(new FindInFiles("Code {}", filePattern: "Code.cs")));

            test.Check(
                found.Contains("FormatApp") && found.Contains("FormatLib") == hasLibrary,
                $"The search in {name} covers other projects: {found}");

            await test.Build($"{name} does not build.");

            test.Check(
                IsBuilt(folder, "FormatApp") && IsBuilt(folder, "FormatLib") == hasLibrary,
                $"Building {name} did not build exactly its projects.");
        }
    });

    private static bool IsBuilt(string folder, string name) =>
        File.Exists(Path.Combine(folder, name, "bin", "Debug", "net10.0", name + ".dll"));
}
