using NetVsMcp.E2E.Infrastructure.Tools;
using System.Xml.Linq;

namespace NetVsMcp.E2E.Infrastructure.IndependentChecks;

/// <summary>The build pane holds the summary of the build that just ran.</summary>
internal static partial class BuildSummary
{
    [GeneratedRegex(@"Build: (\d+) succeeded, (\d+) failed, (\d+) up-to-date, (\d+) skipped")]
    public static partial Regex Totals();

    [GeneratedRegex(@"Build started at (\d+):(\d+)(?::\d+)? ?([AP]M)?")]
    public static partial Regex Started();
}

internal sealed class FreshBuildCheck(TestCase test) : IndependentCheck(test)
{
    public override Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        if (step.Tool != "output_read")
        {
            return Task.CompletedTask;
        }

        var text = Result.GetString("text")!;

        Require(
            BuildSummary.Started().IsMatch(text) && Regex.IsMatch(text, @"Build: \d+ succeeded, 0 failed"),
            "no start time or summary");

        var output = new FileInfo(PathOf("QaConsole/bin/Debug/net10.0/QaConsole.dll"));
        Require(output.Exists, "the successful build has no output file");
        Proven(new { output.FullName, output.LastWriteTimeUtc });

        return Task.CompletedTask;
    }
}

/// <summary>A rebuild writes the output file anew and a clean deletes it.</summary>
internal sealed class BuildArtifactsCheck(TestCase test) : IndependentCheck(test)
{
    private DateTime _before;

    private FileInfo Output => new(PathOf("QaConsole/bin/Debug/net10.0/QaConsole.dll"));

    public override Task Start()
    {
        _before = Output is { Exists: true } file ? file.LastWriteTimeUtc : DateTime.MinValue;

        return Task.CompletedTask;
    }

    public override Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        var output = Output;

        if (step.Tool == "rebuild_solution")
        {
            Require(output.Exists && output.LastWriteTimeUtc > _before, "the rebuild did not write the output file");
        }

        if (step.Tool == "clean_solution")
        {
            Require(!output.Exists, "the clean left the output file");
        }

        Proven(new { step.Tool, output.Exists });

        return Task.CompletedTask;
    }
}

/// <summary>A separate <c>dotnet build</c> reports the same compiler error, or the same success.</summary>
internal sealed class CompilerAgreesCheck(TestCase test) : IndependentCheck(test)
{
    public override async Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        if (step.Tool != "build_and_get_errors")
        {
            return;
        }

        var visualBasic = Test.Id == "S07-009";
        var (project, code) = visualBasic ? ("QaVb/QaVb.vbproj", "BC30311") : ("QaConsole/QaConsole.csproj", "CS0029");
        var broken = !visualBasic || number == 2;
        var build = await ProcessRunner.RunAsync("dotnet", ["build", PathOf(project), "--no-restore"]);

        Require(
            build.Output.Contains(code) == broken && (build.ExitCode == 0) == !broken,
            $"dotnet build exited {build.ExitCode}: {build.Output}");

        Proven(new { project, code, broken });
    }
}

internal sealed class SmokeBuildCheck(TestCase test) : IndependentCheck(test)
{
    public override Task Finish()
    {
        var summary = BuildSummary.Totals().Match(CallsOf("output_read").Last().Reply.Value.GetString("text")!);
        Require(summary.Success, "no summary");

        var counts = summary.Groups.Values
            .Skip(1)
            .Select(group => int.Parse(group.Value, CultureInfo.InvariantCulture))
            .ToArray();

        var projects = Sources.Attributes(Test.Run.Files.MainSolution, "Project", "Path").Length;

        Require(
            counts[0] + counts[2] == projects && counts[1] == 0 && counts[3] == 0,
            $"{summary.Value} for {projects} projects");

        Proven(new { summary = summary.Value });

        return Task.CompletedTask;
    }
}

/// <summary>
/// Right after a build that was waited for, the pane has that build's summary and not an earlier one.
/// </summary>
internal sealed class OwnBuildSummariesCheck(TestCase test) : IndependentCheck(test)
{
    private readonly List<int> _projects = [];

    public override async Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        if (step.Tool is not ("build_solution" or "build_project"))
        {
            return;
        }

        var text = (await Read(new OutputRead("Build"))).GetString("text")!;
        var (summary, started) = (BuildSummary.Totals().Match(text), BuildSummary.Started().Match(text));
        Require(summary.Success && started.Success, $"no start time or summary right after {step.Tool}");
        var hour = int.Parse(started.Groups[1].Value, CultureInfo.InvariantCulture);

        if (started.Groups[3].Success)
        {
            hour = hour % 12 + (started.Groups[3].Value == "PM" ? 12 : 0);
        }

        var now = DateTime.Now;

        var minutes =
            ((int)now.TimeOfDay.TotalMinutes - hour * 60 - int.Parse(
                started.Groups[2].Value,
                CultureInfo.InvariantCulture)
                + 1440) % 1440;

        Require(minutes <= 2, $"{started.Value}, but it is {now:HH:mm}");
        Require(summary.Groups[2].Value == "0", summary.Value);

        _projects.Add(
            int.Parse(summary.Groups[1].Value, CultureInfo.InvariantCulture)
                + int.Parse(summary.Groups[3].Value, CultureInfo.InvariantCulture));

        Proven(new { step.Tool, summary = summary.Value, started = started.Value });
    }

    public override Task Finish()
    {
        var all = Sources.Attributes(Test.Run.Files.MainSolution, "Project", "Path").Length;

        Require(
            _projects.Count == 2 && _projects[0] == all && _projects[1] < all,
            $"built {string.Join(" and ", _projects)} of {all} projects");

        return Task.CompletedTask;
    }
}

/// <summary>A separate <c>dotnet test</c> finds the outcomes the fixture was written for.</summary>
internal sealed class TestRunnerCheck(TestCase test) : IndependentCheck(test)
{
    public override async Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        if (number != 4)
        {
            return;
        }

        var results = await RunAsync(Test);
        var outcomes = results.CountBy(result => result.Outcome).ToDictionary();

        Require(
            results.Length == 5
                && outcomes.GetValueOrDefault("Passed") == 3
                && outcomes.GetValueOrDefault("Failed") == 1
                && outcomes.GetValueOrDefault("NotExecuted") == 1,
            "dotnet test: " + Json.Write(outcomes));

        Require(
            results.Single(result => result.Outcome == "Failed").Name.Contains("FailingFixed"),
            "another test failed");

        Proven(outcomes);
    }

    public static async Task<(string Name, string Outcome)[]> RunAsync(TestCase test)
    {
        var folder = test.Run.Evidence.PathOf($"checks/{test.Id}");

        var run = await ProcessRunner.RunAsync(
            "dotnet",
            [
                "test",
                test.Run.Files.PathOf("QaTests/QaTests.csproj"),
                "--no-build",
                "--logger",
                "trx;LogFileName=dotnet.trx",
                "--results-directory",
                folder
            ]);

        var file = Path.Combine(folder, "dotnet.trx");
        Require(File.Exists(file), "dotnet test wrote no result: " + run.Output);

        return [.. SharedFile.LoadXml(file).Descendants()
            .Where(element => element.Name.LocalName == "UnitTestResult")
            .Select(element => ((string)element.Attribute("testName")!, (string)element.Attribute("outcome")!))];
    }
}

/// <summary>The skipped count is what the test source says, and no result has an unknown outcome.</summary>
internal sealed class SmokeTestsCheck(TestCase test) : IndependentCheck(test)
{
    public override Task Finish()
    {
        var skipped = Regex.Count(Source("QaTests/CalculatorTests.cs"), @"Skip\s*=");
        var counts = CallsOf("test_run_and_get_results").Last().Reply.Value.Get("counts");

        Require(
            counts.GetInteger("skipped") == skipped && (counts.GetInteger("other") ?? 0) == 0,
            $"{JsonValue.Text(counts)}; the source skips {skipped}");

        Proven(new { skipped });

        return Task.CompletedTask;
    }
}

/// <summary>All pages together are exactly the results of a separate <c>dotnet test</c>.</summary>
internal sealed class PagedTestsCheck(TestCase test) : IndependentCheck(test)
{
    public override async Task Finish()
    {
        static string? OutcomeOf(object? record) =>
            record.GetString("outcome") == "Skipped" ? "NotExecuted" : record.GetString("outcome");

        var expected = (await TestRunnerCheck.RunAsync(Test))
            .Select(result => $"{result.Name}={result.Outcome}")
            .Order(StringComparer.Ordinal)
            .ToArray();

        var paged = CallsOf("test_results_page")
            .SelectMany(call => call.Reply.Value.Items("results"))
            .Select(record => $"{record.GetString("name")}={OutcomeOf(record)}")
            .Order(StringComparer.Ordinal)
            .ToArray();

        Require(
            expected.Length > 0 && paged.SequenceEqual(expected),
            $"pages: {string.Join(", ", paged)}; dotnet test: {string.Join(", ", expected)}");

        Proven(new { results = expected.Length });
    }
}

/// <summary>In a localized environment the discovered tests are those a localized <c>dotnet test</c> lists.</summary>
internal sealed class LocalizedTestsCheck(TestCase test) : IndependentCheck(test)
{
    public override Task Start()
    {
        Localized.Require(Test);

        return Environment.GetEnvironmentVariable("DOTNET_CLI_UI_LANGUAGE") is { Length: > 0 } ? Task.CompletedTask
            : throw new BlockedException("Needs DOTNET_CLI_UI_LANGUAGE set before the run, so that Visual Studio "
                + "inherits it.");
    }

    public override async Task Finish()
    {
        var list = await ProcessRunner.RunAsync(
            "dotnet",
            ["test", PathOf("QaTests/QaTests.csproj"), "--no-build", "--list-tests"]);

        Require(!list.Output.Contains("The following Tests are available"), "the control run answered in English");

        var expected = Sources.Normalize(list.Output).Split('\n')
            .Where(part => part.StartsWith("    ", StringComparison.Ordinal))
            .Select(part => part.Trim())
            .ToHashSet();

        var found = CallsOf("test_discover").Last().Reply.Value.Items("tests")
            .Select(test => test.GetString("name")!)
            .ToHashSet();

        Require(
            expected.Count > 0 && expected.SetEquals(found),
            $"found {string.Join(", ", found)}; dotnet test lists {string.Join(", ", expected)}");

        Proven(new { tests = expected.Count });
    }
}

internal static class Localized
{
    public static void Require(TestCase test)
    {
        if (test.Run.Settings.Lcid == 1033)
        {
            throw new BlockedException("Needs a run in another display language: set NETVSMCP_E2E_LCID.");
        }
    }
}
