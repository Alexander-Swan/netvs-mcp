using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S04_Projects;

/// <summary>What the folder of a solution must not change. In the main solution.</summary>
public sealed class ProjectPathTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>The run's own folder has "test" in its path, and only QaTests has the test SDK.</summary>
    [QaCase("S04-C007", "Overview: only projects with tests are test projects", Priority.P1, Fixture.Full,
        Tools = "solution_overview")]
    public Task OnlyProjectsWithTestsAreTestProjects() => Contract(async test =>
    {
        test.Check(
            test.Run.Files.Root.Contains("test", StringComparison.OrdinalIgnoreCase),
            "The path of the solution contains the word 'test'.");

        var overview = await test.Ok(new SolutionOverview());

        var names = overview.Items("testProjects")
            .Select(project => project as string ?? project.GetString("name"))
            .ToArray();

        test.Check(
            names.SequenceEqual(["QaTests"]),
            "Only QaTests is a test project, but these are listed: " + string.Join(", ", names));
    });

    [QaCase("S04-C008", "Files: the path that added a file also removes it", Priority.P1, Fixture.Full,
        Tools = "project_add_file project_remove_file")]
    public Task ThePathThatAddedAFileAlsoRemovesIt() => Contract(async test =>
    {
        const string Relative = "QaConsole/QaRelative.txt";
        await File.WriteAllTextAsync(test.Run.Files.PathOf(Relative), "relative");
        await test.Ok(new ProjectAddFile("QaConsole", Relative));

        var removed = await test.Try(new ProjectRemoveFile("QaConsole", Relative));

        test.Check(
            removed.Succeeded,
            $"project_remove_file refused the path that project_add_file took: {removed.Short()}");
    });

    /// <summary>Visual Studio answers the second add with a dialog, which would block the instance.</summary>
    [QaCase("S04-C013", "Files: adding a file twice is refused without a dialog", Priority.P1, Fixture.Full,
        Tools = "project_add_file")]
    public Task AddingAFileTwiceIsRefused() => Contract(async test =>
    {
        var file = test.Run.Files.PathOf("QaTwice.txt");
        await File.WriteAllTextAsync(file, "twice");
        await test.Ok(new ProjectAddFile("QaConsole", file));

        await test.Refused(new ProjectAddFile("QaConsole", file), "invalid_request", "already in project");
    });
}
