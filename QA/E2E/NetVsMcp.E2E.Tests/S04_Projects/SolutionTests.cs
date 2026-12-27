using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S04_Projects;

/// <summary>The solution, its projects and its settings.</summary>
public sealed class SolutionTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>IDE view matches the solution and project files.</summary>
    /// <remarks>Verified by: Parse .slnx/.csproj from disk.</remarks>
    [QaCase("S04-001", "Solution info, overview and project list", Priority.P0, Fixture.Full,
        Tools = "project_dependencies project_info project_list solution_info solution_overview",
        VerifiedBy = typeof(SolutionFileCheck))]
    public Task SolutionInfoOverviewAndProjectList() => Run(async test =>
    {
        await test.Call(
            new SolutionInfo(),
            expect: "path and project count",
            check:
            [
                "ok",
                "..name == QaFull",
                "..path ~ QaFull.slnx",
                "..projectCount == ${fx.projectCount}",
                "..isOpen == true"
            ]);

        await test.Call(
            new SolutionOverview(),
            expect: "project names and solution-relative paths match the solution file; compact rows need not repeat "
                + "framework/type metadata",
            check:
            [
                "ok",
                "solution.name == QaFull",
                "#projects == ${fx.projectCount}",
                """projects has {"name":"QaConsole","path":"QaConsole/QaConsole.csproj"}"""
            ]);

        await test.Call(
            new ProjectList(),
            expect: "names match the .slnx",
            check:
            [
                "ok",
                "#$ == ${fx.projectCount}",
                """$ has {"name":"QaConsole","path":"QaConsole/QaConsole.csproj"}"""
            ]);

        await test.Call(
            new ProjectInfo("${fx.consoleProject}"),
            expect: "the requested project identity, full path, loaded state and output file match disk",
            check:
            [
                "ok",
                "..name == QaConsole",
                @"..uniqueName == QaConsole\QaConsole.csproj",
                @"..fullName ~ fixtures\QaConsole\QaConsole.csproj"
            ]);

        await test.Call(
            new ProjectDependencies("${fx.consoleProject}"),
            expect: "targetFrameworks, project references and packages match the project XML",
            check: ["ok", """targetFrameworks == ["net10.0"]""", "#projectReferences == 0", "#packageReferences == 0"]);
    });

    /// <summary>Session stays registered across close/open.</summary>
    [QaCase("S04-002", "Close and reopen the solution", Priority.P0, Fixture.Console,
        Tools = "solution_close solution_info solution_open")]
    public Task CloseAndReopenTheSolution() => Run(async test =>
    {
        await test.Call(
            new SolutionClose(),
            expect: "closed",
            check: ["ok", "..isOpen == false", "..projectCount == 0"]);

        await test.Call(
            new SolutionOpen("${fx.solutionPath}"),
            expect: "reopened",
            check: ["ok", "..isOpen == true", "..path == ${fx.solutionPath}"]);

        await test.Call(
            new SolutionInfo(),
            expect: "same solution",
            check: ["ok", "..path == ${fx.solutionPath}", "..isOpen == true"]);
    });

    /// <summary>Solution file returns byte-identical to its baseline.</summary>
    /// <remarks>Verified by: Diff .slnx against baseline.</remarks>
    [QaCase("S04-003", "Add and remove a project", Priority.P1, Fixture.Console,
        Tools = "execute_command solution_add_project solution_remove_project",
        VerifiedBy = typeof(SolutionProjectsCheck))]
    public Task AddAndRemoveAProject() => Run(async test =>
    {
        await test.Step(
            "dotnet new classlib -o ${run.root}/Scratch -n Scratch -f net10.0 (a project outside the solution); save "
                + "the .slnx bytes as the baseline",
            () => test.Session.CreateProject("classlib", "${run.root}/Scratch", "Scratch", "net10.0"),
            check: []);

        await test.Call(
            new SolutionAddProject("${run.root}/Scratch/Scratch.csproj"),
            expect: "added",
            check: ["ok"]);

        await test.Call(
            new ExecuteCommand("File.SaveAll"),
            expect: "persist the owned solution/project metadata before the independent disk XML checkpoint",
            check: ["ok"]);

        await test.Call(
            new SolutionRemoveProject("Scratch"),
            expect: "removed",
            check: ["ok"]);

        await test.Call(
            new ExecuteCommand("File.SaveAll"),
            expect: "persist the owned solution/project metadata before the independent disk XML checkpoint",
            check: ["ok"]);
    });

    /// <summary>Startup project round-trips.</summary>
    [QaCase("S04-007", "Startup project get/set", Priority.P1, Fixture.Full,
        Tools = "startup_project_get startup_project_set")]
    public Task StartupProjectGetSet() => Run(async test =>
    {
        await test.Call(
            new StartupProjectGet(),
            expect: "current startup",
            check: ["ok", "#..projects == 1"],
            capture: ["startup", "startup=..projects.[0]"]);

        await test.Call(
            new StartupProjectSet("${fx.winformsProject}"),
            expect: "changed",
            check: ["ok", "..projects.[0] ~ QaWinForms"]);

        await test.Call(
            new StartupProjectGet(),
            expect: "${fx.winformsProject}",
            check: ["ok", "..projects.[0] ~ QaWinForms", "..isMultiStartup == false"]);

        await test.Call(
            new StartupProjectSet("${startup}"),
            expect: "restored",
            check: ["ok", "..projects.[0] ~ QaConsole"]);
    });

    /// <summary>Configuration changes apply and invalid names are rejected.</summary>
    [QaCase("S04-008", "Build configuration get/set", Priority.P1, Fixture.Console,
        Tools = "build_configuration_get build_configuration_set")]
    public Task BuildConfigurationGetSet() => Run(async test =>
    {
        await test.Call(
            new BuildConfigurationGet(),
            expect: "Debug|Any CPU",
            check: ["ok", "configuration == Debug", "platform == Any CPU"],
            capture: ["configuration"]);

        await test.Call(
            new BuildConfigurationSet("Release"),
            expect: "changed",
            check: ["ok", "$ == true"]);

        await test.Call(
            new BuildConfigurationGet(),
            expect: "Release|Any CPU",
            check: ["ok", "configuration == Release", "platform == Any CPU"]);

        await test.Call(
            new BuildConfigurationSet("${configuration}"),
            expect: "restored",
            check: ["ok", "$ == true"]);

        await test.Call(
            new BuildConfigurationGet(),
            expect: "Debug|Any CPU again",
            check: ["ok", "configuration == Debug", "platform == Any CPU"]);

        await test.Call(
            new BuildConfigurationSet("NoSuchConfig"),
            expect: "rejected",
            check: ["err:invalid_request", "$text ~ NoSuchConfig"]);

        await test.Call(
            new BuildConfigurationGet(),
            expect: "the rejected name changed nothing",
            check: ["ok", "configuration == Debug", "platform == Any CPU"]);
    });

    /// <summary>No change is reverted by a stale IDE model save.</summary>
    /// <remarks>Verified by: Disk XML after each step.</remarks>
    [QaCase("S04-009", "Rapid successive project changes", Priority.P1, Fixture.Console,
        Tools = "execute_command project_add_file project_remove_file", VerifiedBy = typeof(ProjectItemsCheck))]
    public Task RapidSuccessiveProjectChanges() => Run(async test =>
    {
        await test.Call(
            new ProjectAddFile("${fx.consoleProject}", "${run.root}/A.cs"),
            check: ["ok", "$ == true"]);

        await test.Call(
            new ExecuteCommand("File.SaveAll"),
            expect: "persist the owned solution/project metadata before the independent disk XML checkpoint",
            check: ["ok"]);

        await test.Call(
            new ProjectAddFile("${fx.consoleProject}", "${run.root}/B.cs"),
            check: ["ok", "$ == true"]);

        await test.Call(
            new ExecuteCommand("File.SaveAll"),
            expect: "persist the owned solution/project metadata before the independent disk XML checkpoint",
            check: ["ok"]);

        await test.Call(
            new ProjectRemoveFile("${fx.consoleProject}", "${run.root}/A.cs"),
            check: ["ok", "$ == true"]);

        await test.Call(
            new ExecuteCommand("File.SaveAll"),
            expect: "persist the owned solution/project metadata before the independent disk XML checkpoint",
            check: ["ok"]);

        await test.Call(
            new ProjectRemoveFile("${fx.consoleProject}", "${run.root}/B.cs"),
            check: ["ok", "$ == true"]);

        await test.Call(
            new ExecuteCommand("File.SaveAll"),
            expect: "persist the owned solution/project metadata before the independent disk XML checkpoint",
            check: ["ok"]);
    });
}
