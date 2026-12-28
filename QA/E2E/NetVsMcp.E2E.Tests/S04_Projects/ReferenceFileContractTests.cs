using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S04_Projects;

/// <summary>What adding and removing a reference does to the project file. In the contract solution.</summary>
public sealed class ReferenceFileContractTests(RunFixture fixture) : QaSuite(fixture)
{
    private const string Library = """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFramework>net10.0</TargetFramework>
          </PropertyGroup>
        </Project>
        """;

    [QaCase("S04-C001", "References: a project file in another encoding keeps its text", Priority.P1,
        Fixture.Contracts, Tools = "project_add_reference project_remove_reference solution_add_project")]
    public Task AnotherEncodingKeepsItsText() => Contract(async test =>
    {
        const string Head = """<?xml version="1.0" encoding="iso-8859-1"?>""";
        const string Company = "<Company>Café Zürich</Company>";
        var text = Head + "\r\n" + Library.Replace("</PropertyGroup>", Company + "</PropertyGroup>");
        var project = await AddProjectAsync(test, "Encoded", Encoding.Latin1.GetBytes(text));

        await test.Ok(new ProjectAddReference("Encoded", "NoSymbolsFixture", "project"));

        test.Check(
            Encoding.Latin1.GetString(SharedFile.ReadAllBytes(project)).Contains("Café Zürich"),
            "Adding a reference changed letters of a project file that is not UTF-8.");

        test.Check(
            SharedFile.LoadXml(project).Descendants("Company").Single().Value == "Café Zürich",
            "The project file cannot be read any more with the encoding it names.");
    });

    [QaCase("S04-C002", "References: add and remove change nothing else in the project file", Priority.P1,
        Fixture.Contracts, Tools = "project_add_reference project_remove_reference solution_add_project")]
    public Task AddAndRemoveChangeNothingElse() => Contract(async test =>
    {
        const string Text = """
            <Project Sdk='Microsoft.NET.Sdk'>
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
                <NoWarn></NoWarn>
              </PropertyGroup>
              <ItemGroup>
                <Using Include="System.Text"/>
                <Using Include="System.IO"
                       Condition="'2' > '1'" />
              </ItemGroup>
            </Project>
            """;

        var before = Encoding.UTF8.GetBytes(Text);
        var project = await AddProjectAsync(test, "Formatted", before);

        await test.Ok(new ProjectAddReference("Formatted", "NoSymbolsFixture", "project"));
        var added = await SharedFile.ReadAllTextAsync(project);

        var others = added
            .Split('\n')
            .Where(line => !line.Contains("ProjectReference"));

        test.Check(
            string.Join('\n', others) == Text,
            "Adding a reference changed other lines of the project file:\n" + added);

        await test.Ok(new ProjectRemoveReference("Formatted", "NoSymbolsFixture", "project"));

        test.Check(
            SharedFile.ReadAllBytes(project).SequenceEqual(before),
            "Adding and removing a reference did not leave the project file as it was.");
    });

    [QaCase("S04-C003", "References: one spelled with other slashes is not added twice", Priority.P1,
        Fixture.Contracts, Tools = "project_add_reference")]
    public Task OtherSlashesAreTheSameReference() => Contract(async test =>
    {
        var project = test.PathOf("LiveFixture.csproj");

        test.Check(
            (await SharedFile.ReadAllTextAsync(project)).Contains("\"NoSymbols/NoSymbolsFixture.csproj\""),
            "The fixture no longer has its reference with a forward slash.");

        await test.Ok(new ProjectAddReference("LiveFixture", "NoSymbolsFixture", "project"));
        var text = await SharedFile.ReadAllTextAsync(project);

        test.Check(
            Regex.Count(text, "<ProjectReference ") == 1,
            "The project was referenced a second time:\n" + text);
    });

    [QaCase("S04-C004", "References: any path that adds a reference also removes it", Priority.P1,
        Fixture.Contracts, Tools = "project_add_reference project_remove_reference solution_add_project")]
    public Task AnyPathThatAddsAlsoRemoves() => Contract(async test =>
    {
        var text = Library.Replace(
            "</Project>",
            """
              <ItemGroup>
                <ProjectReference Include="../Contracts/NoSymbols/NoSymbolsFixture.csproj" />
              </ItemGroup>
            </Project>
            """);

        var project = await AddProjectAsync(test, "Paths", Encoding.UTF8.GetBytes(text));

        var spellings = new[]
        {
            "NoSymbols/NoSymbolsFixture.csproj",
            @"..\Contracts\NoSymbols\NoSymbolsFixture.csproj",
            test.PathOf(@"NoSymbols\NoSymbolsFixture.csproj"),
        };

        foreach (var spelling in spellings)
        {
            var removed = await test.Try(new ProjectRemoveReference("Paths", spelling, "project"));

            test.Check(
                removed.Succeeded && !(await SharedFile.ReadAllTextAsync(project)).Contains("ProjectReference"),
                $"The reference was not removed by the path {spelling}: {removed.Short()}");

            // The next round starts from the same file again, spelled with forward slashes.
            await File.WriteAllTextAsync(project, text);
            await Task.Delay(TimeSpan.FromSeconds(3));
        }
    });

    [QaCase("S04-C005", "References: a project cannot reference itself", Priority.P2, Fixture.Contracts,
        Tools = "project_add_reference")]
    public Task AProjectCannotReferenceItself() => Contract(async test =>
    {
        var project = test.PathOf(@"NoSymbols\NoSymbolsFixture.csproj");
        var before = await SharedFile.ReadAllTextAsync(project);
        var reply = await test.Try(new ProjectAddReference("NoSymbolsFixture", "NoSymbolsFixture", "project"));

        test.Check(!reply.Succeeded, "A reference of a project to itself was accepted.");
        test.Check(
            await SharedFile.ReadAllTextAsync(project) == before,
            "The refused reference changed the project file.");
    });

    [QaCase("S04-C006", "References: the first one gets its own line and leaves nothing behind", Priority.P2,
        Fixture.Contracts, Tools = "project_add_reference project_remove_reference solution_add_project")]
    public Task TheFirstReferenceGetsItsOwnLine() => Contract(async test =>
    {
        var before = Encoding.UTF8.GetBytes(Library);
        var project = await AddProjectAsync(test, "First", before);

        await test.Ok(new ProjectAddReference("First", "NoSymbolsFixture", "project"));
        var added = await SharedFile.ReadAllTextAsync(project);

        const string Layout =
            @"\n  <ItemGroup>\r?\n    <ProjectReference [^\n]*/>\r?\n  </ItemGroup>\r?\n</Project>";

        test.Check(
            Regex.IsMatch(added, Layout),
            "The first reference is not laid out like the rest of the file:\n" + added);

        await test.Ok(new ProjectRemoveReference("First", "NoSymbolsFixture", "project"));

        test.Check(
            SharedFile.ReadAllBytes(project).SequenceEqual(before),
            "Removing the only reference left something behind:\n" + await SharedFile.ReadAllTextAsync(project));
    });

    /// <summary>An edit on disk and an edit in Visual Studio must not undo each other.</summary>
    [QaCase("S04-C009", "References: a reference and a file added right after it are both kept", Priority.P1,
        Fixture.Contracts, Tools = "execute_command project_add_file project_add_reference solution_add_project")]
    public Task AReferenceAndAFileAddedRightAfterItAreBothKept() => Contract(async test =>
    {
        var project = await AddProjectAsync(test, "Edited", Encoding.UTF8.GetBytes(Library));
        string[] references = ["System.Xml", "System.Data", "System.Drawing"];

        for (var count = 1; count <= references.Length; count++)
        {
            // Outside the project's folder, so that the project file has to name it.
            var file = test.Run.Files.PathOf($"Edited{count}.txt");
            await File.WriteAllTextAsync(file, "edited");

            await test.Ok(new ProjectAddReference("Edited", references[count - 1], "assembly"));
            await test.Ok(new ProjectAddFile("Edited", file));
            await test.Ok(new ExecuteCommand("File.SaveAll"));

            var text = await SharedFile.ReadAllTextAsync(project);

            test.Check(
                references.Take(count).All(name => text.Contains($"\"{name}\"")),
                $"Round {count}: a reference is gone from the project file:\n{text}");

            test.Check(
                text.Contains($"Edited{count}.txt"),
                $"Round {count}: the added file is not in the project file:\n{text}");
        }
    });

    [QaCase("S04-C012", "References: removing one keeps those whose names start with it", Priority.P1,
        Fixture.Contracts, Tools = "project_remove_reference solution_add_project")]
    public Task RemovingOneKeepsLongerNames() => Contract(async test =>
    {
        const string References = """
              <ItemGroup>
                <Reference Include="System" />
                <Reference Include="System.Core" />
                <Reference Include="System.Xml" />
              </ItemGroup>
            </Project>
            """;

        var text = Library.Replace("</Project>", References);
        var project = await AddProjectAsync(test, "Assemblies", Encoding.UTF8.GetBytes(text));

        await test.Ok(new ProjectRemoveReference("Assemblies", "System", "assembly"));

        var left = SharedFile.LoadXml(project)
            .Descendants("Reference")
            .Select(reference => reference.Attribute("Include")!.Value);

        test.Check(
            left.SequenceEqual(["System.Core", "System.Xml"]),
            "Removing System left these references: " + string.Join(", ", left));
    });

    /// <summary>Cleanup removes files the fixture does not have.</summary>
    private static async Task<string> AddProjectAsync(ContractSteps test, string name, byte[] content)
    {
        // Outside the folder of LiveFixture, which would compile the files of this project too.
        var folder = test.Run.Files.PathOf(name);
        var project = Path.Combine(folder, name + ".csproj");
        Directory.CreateDirectory(folder);
        await File.WriteAllBytesAsync(project, content);
        await test.Ok(new SolutionAddProject(project));

        return project;
    }
}
