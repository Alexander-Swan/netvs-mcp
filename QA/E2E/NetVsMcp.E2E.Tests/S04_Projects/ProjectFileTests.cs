using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S04_Projects;

/// <summary>Files of a project and the project file itself.</summary>
public sealed class ProjectFileTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>Comments, whitespace and item order of the .csproj are byte-identical afterwards.</summary>
    /// <remarks>Verified by: Byte diff.</remarks>
    [QaCase("S04-DT01", "Project file formatting is preserved", Priority.P1, Fixture.Full,
        Tools = "project_add_reference project_remove_reference", VerifiedBy = typeof(ProjectReferencesCheck))]
    public Task ProjectFileFormattingIsPreserved() => Run(async test =>
    {
        await test.Call(
            new ProjectAddReference("${fx.testsProject}", "${fx.consoleProject}", "project"),
            check: ["ok", "$ == true"]);

        await test.Call(
            new ProjectRemoveReference("${fx.testsProject}", "${fx.consoleProject}", "project"),
            check: ["ok", "$ == true"]);
    });

    /// <summary>Disk XML and reloaded IDE agree after each step.</summary>
    /// <remarks>Verified by: Read the .csproj and project_info.</remarks>
    [QaCase("S04-004", "Add and remove a project file", Priority.P1, Fixture.Console,
        Tools = "execute_command project_add_file project_remove_file", VerifiedBy = typeof(ProjectItemsCheck))]
    public Task AddAndRemoveAProjectFile() => Run(async test =>
    {
        await test.Call(
            new ProjectAddFile("${fx.consoleProject}", "${run.root}/QaAdded.cs"),
            expect: "added",
            check: ["ok", "$ == true"]);

        await test.Call(
            new ExecuteCommand("File.SaveAll"),
            expect: "persist the owned solution/project metadata before the independent disk XML checkpoint",
            check: ["ok"]);

        await test.Call(
            new ProjectRemoveFile("${fx.consoleProject}", "${run.root}/QaAdded.cs"),
            expect: "removed",
            check: ["ok", "$ == true"]);

        await test.Call(
            new ExecuteCommand("File.SaveAll"),
            expect: "persist the owned solution/project metadata before the independent disk XML checkpoint",
            check: ["ok"]);
    });
}
