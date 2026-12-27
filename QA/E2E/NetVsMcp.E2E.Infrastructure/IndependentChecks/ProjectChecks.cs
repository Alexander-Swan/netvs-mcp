using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Infrastructure.IndependentChecks;

/// <summary>The listed projects are those in the solution file, and their details those in the project files.</summary>
internal sealed class SolutionFileCheck(TestCase test) : IndependentCheck(test)
{
    public override Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        if (step.Tool == "project_list")
        {
            var paths =
                Sources.Attributes(Test.Run.Files.MainSolution, "Project", "Path").Select(Sources.Slashes).ToHashSet();

            Require(
                paths.Count > 0 && paths.All(path => File.Exists(PathOf(path))),
                "the solution names a missing project");

            var listed = Result.Items()
                .Select(point => Sources.Slashes(point.GetString("path")!))
                .ToList();

            Require(listed.Count == paths.Count && paths.SetEquals(listed), "listed " + string.Join(", ", listed));
            Proven(new { projects = listed.Count });
        }

        if (step.Tool == "project_dependencies")
        {
            var project = SharedFile.LoadXml(PathOf("QaConsole/QaConsole.csproj"));

            var frameworks = project.Descendants("TargetFramework")
                .Select(element => element.Value)
                .ToArray();

            Require(
                Result.Items("targetFrameworks").Cast<string>().SequenceEqual(frameworks),
                "another target framework");

            Require(
                Result.Items("projectReferences").Count == project.Descendants("ProjectReference").Count(),
                "another number of project references");

            Proven(new { frameworks });
        }

        return Task.CompletedTask;
    }
}

/// <summary>Looks at the files on disk once a change to a solution or project has been saved.</summary>
internal abstract class SavedChangeCheck(TestCase test, params string[] tools) : IndependentCheck(test)
{
    private CompletedCall? _change;

    public override async Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        if (tools.Contains(step.Tool))
        {
            _change = Test.LastCall;
        }

        if (_change is null || step.Tool != "execute_command" || Sent.GetString("commandName") != "File.SaveAll")
        {
            return;
        }

        var change = _change;

        _change = null;
        await Saved(change);
    }

    protected abstract Task Saved(CompletedCall change);
}

internal sealed class SolutionProjectsCheck(TestCase test) : SavedChangeCheck(
    test,
    "solution_add_project",
    "solution_remove_project")
{
    private byte[] _before = [];

    public override Task Start()
    {
        _before = SharedFile.ReadAllBytes(Test.Run.Files.MainSolution);

        return Task.CompletedTask;
    }

    protected override Task Saved(CompletedCall change)
    {
        var solution = Test.Run.Files.MainSolution;
        var added = change.Tool == "solution_add_project";

        var present =
            Sources.Attributes(solution, "Project", "Path").Any(attribute => attribute.Contains("Scratch.csproj"));

        Require(present == added, $"after {change.Tool} the solution file {(present ? "has" : "lacks")} the project");

        Require(
            added || SharedFile.ReadAllBytes(solution).SequenceEqual(_before),
            "removing the project did not restore the solution file");

        Proven(new { change.Tool, present });

        return Task.CompletedTask;
    }
}

internal sealed class ProjectItemsCheck(TestCase test) : SavedChangeCheck(
    test,
    "project_add_file",
    "project_remove_file")
{
    protected override async Task Saved(CompletedCall change)
    {
        var target = PathOf(change.Arguments.GetString("filePath")!);

        var present =
            Sources.Attributes(PathOf("QaConsole/QaConsole.csproj"), "Compile").Any(attribute =>
                VisualStudioInstance.SamePath(PathOf("QaConsole/" + attribute), target));

        Require(
            present == (change.Tool == "project_add_file"),
            $"after {change.Tool} the project file {(present ? "has" : "lacks")} the item");

        Require(
            (await Read(new ProjectInfo("QaConsole"))).GetString("name") == "QaConsole",
            "the project changed its identity");

        Proven(new { change.Tool, present });
    }
}

/// <summary>The reference appears in the project file and disappears again without a trace.</summary>
internal sealed class ProjectReferencesCheck(TestCase test) : IndependentCheck(test)
{
    private const string Project = "QaTests/QaTests.csproj";

    private byte[] _before = [];

    public override Task Start()
    {
        _before = SharedFile.ReadAllBytes(PathOf(Project));

        return Task.CompletedTask;
    }

    public override Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        if (step.Tool is not ("project_add_reference" or "project_remove_reference"))
        {
            return Task.CompletedTask;
        }

        var added = step.Tool == "project_add_reference";

        var present =
            Sources.Attributes(PathOf(Project), "ProjectReference").Any(attribute =>
                attribute.Contains("QaConsole.csproj"));

        Require(present == added, $"after {step.Tool} the project file {(present ? "has" : "lacks")} the reference");

        Require(
            added || SharedFile.ReadAllBytes(PathOf(Project)).SequenceEqual(_before),
            "removing the reference did not restore the project file");

        Proven(new { step.Tool, present });

        return Task.CompletedTask;
    }

    public override Task Finish()
    {
        Require(Proofs.Count >= 2, "the reference was not both added and removed");

        Require(
            Test.Run.Files.DescribeDifferences() is null,
            "the fixture changed: " + Test.Run.Files.DescribeDifferences());

        return Task.CompletedTask;
    }
}

/// <summary>
/// After every package change the project file names exactly the requested version, or nothing after an uninstall.
/// </summary>
internal sealed class PackageReferencesCheck(TestCase test) : IndependentCheck(test)
{
    public override Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        if (step.Tool is not ("nuget_install" or "nuget_update" or "nuget_uninstall") || !reply!.Succeeded)
        {
            return Task.CompletedTask;
        }

        var package = Sent.GetString("packageId")!;
        var present = Sources.Packages(PathOf("QaConsole/QaConsole.csproj")).TryGetValue(package, out var version);

        Require(
            step.Tool == "nuget_uninstall" ? !present : version == Sent.GetString("version"),
            $"after {step.Tool} the project file has {package} {version ?? "(none)"}");

        Proven(new { step.Tool, package, version });

        return Task.CompletedTask;
    }

    public override Task Finish()
    {
        Require(Proofs.Count >= 3, $"only {Proofs.Count} package changes were observed");

        return Task.CompletedTask;
    }
}

/// <summary>The listed packages and versions are those of the project file.</summary>
internal sealed class PackageListCheck(TestCase test) : IndependentCheck(test)
{
    public override Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        if (step.Tool != "nuget_list")
        {
            return Task.CompletedTask;
        }

        var project = Sent.GetString("projectName")!;

        var expected = Sources.Packages(PathOf($"{project}/{project}.csproj"))
            .Select(package => $"{package.Key} {package.Value}")
            .Order()
            .ToArray();

        var listed = Result.Items("packages")
            .Select(package => $"{package.GetString("id")} {package.GetString("version")}")
            .Order()
            .ToArray();

        Require(
            listed.SequenceEqual(expected),
            $"{project} has {string.Join(", ", expected)}, the reply {string.Join(", ", listed)}");

        Proven(new { project, expected });

        return Task.CompletedTask;
    }

    public override Task Finish()
    {
        Require(
            CallsOf("nuget_list").Any(call => call.Reply.Value.Items("packages").Count > 0),
            "only projects without packages were listed");

        return Task.CompletedTask;
    }
}

/// <summary>Nothing in the fixture changed on disk.</summary>
internal sealed class FilesUnchangedCheck(TestCase test) : IndependentCheck(test)
{
    public override Task Finish()
    {
        var difference = Test.Run.Files.DescribeDifferences();
        Require(difference is null, "the fixture changed: " + difference);
        Proven(new { unchanged = Test.Run.Files.Hashes().Count });

        return Task.CompletedTask;
    }
}
