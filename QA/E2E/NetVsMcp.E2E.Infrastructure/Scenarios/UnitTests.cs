using System.Xml.Linq;

namespace NetVsMcp.E2E.Infrastructure.Scenarios;

/// <summary>
/// The repository's own unit tests and drivers, for cases that need a fault or a size no live call can produce.
/// The first case that needs the unit tests builds them, so that no older build is tested.
/// </summary>
internal static class UnitTests
{
    public const string Broker = "NetVsMcp.Broker.Tests";
    public const string Hosting = "NetVsMcp.Hosting.Tests";
    public const string Vsix = "NetVsMcp.Vsix.Tests";

    private const string CultureVariable = "NETVSMCP_TEST_CULTURE";

    private static readonly Lazy<Task> Built = new(BuildUnitTestsAsync);

    /// <summary>Runs a test class. Every named test has to have run and passed.</summary>
    public static async Task Passed(ContractSteps test, string project, string testClass, params string[] names)
    {
        var results = await RunAsync(test, project, testClass);

        foreach (var name in names)
        {
            var outcomes = results
                .Where(result => result.Name == name)
                .Select(result => result.Outcome)
                .ToArray();

            test.Check(
                outcomes.Length > 0 && outcomes.All(outcome => outcome == "Passed"),
                $"{name}: {(outcomes.Length > 0 ? string.Join(", ", outcomes) : "did not run")}");
        }
    }

    /// <summary>Runs all unit tests under one culture.</summary>
    public static async Task PassedUnder(ContractSteps test, string culture)
    {
        string[] projects = [Broker, Hosting, Vsix];
        var runs = await Task.WhenAll(projects.Select(name => RunAsync(test, name, culture: culture)));

        foreach (var (project, results) in projects.Zip(runs))
        {
            var notPassed = results
                .Where(result => result.Outcome is not ("Passed" or "NotExecuted"))
                .Select(result => $"{result.Name} {result.Outcome}")
                .ToArray();

            var passed = results.Count(result => result.Outcome == "Passed");
            var skipped = results.Count(result => result.Outcome == "NotExecuted");

            test.Check(
                notPassed.Length == 0 && passed > 0,
                $"{project} under {culture}: {passed} passed, {skipped} skipped, "
                + $"not passed: {string.Join("; ", notPassed.Take(5))}");

            // The hosting tests start separate processes and have no test of their own for this.
            if (project != Hosting)
            {
                test.Check(
                    results.Contains(("RequestedCultureIsInEffect", "Passed")),
                    $"{project} ran under {culture}.");
            }
        }
    }

    /// <summary>
    /// Builds a project in Release into the run folder, so that neither its own folder nor <c>src</c> is written.
    /// </summary>
    public static async Task<string> BuildAsync(LiveRun run, string project)
    {
        var name = Path.GetFileName(project);
        var output = run.Evidence.PathOf($"drivers/{name}");

        var build = await ProcessRunner.RunAsync(
            "dotnet",
            [
                "build",
                Path.Combine(RunSettings.Repository, project),
                "-c",
                "Release",
                "--artifacts-path",
                output,
                "-v",
                "q",
                "-nologo"
            ]);

        if (build.ExitCode != 0)
        {
            throw new BlockedException($"{name} did not build: {build.Output}");
        }

        return Directory.EnumerateDirectories(Path.Combine(output, "bin", name)).Single();
    }

    /// <summary>One project after the other: they share the projects in <c>src</c>.</summary>
    private static async Task BuildUnitTestsAsync()
    {
        foreach (var project in (string[])[Broker, Hosting, Vsix])
        {
            var build = await ProcessRunner.RunAsync(
                "dotnet",
                [
                    "build",
                    Path.Combine(RunSettings.Repository, "tests", project),
                    "-c",
                    "Debug",
                    "-v",
                    "q",
                    "-nologo"
                ],
                timeout: TimeSpan.FromMinutes(10));

            if (build.ExitCode != 0)
            {
                throw new BlockedException($"{project} did not build: {build.Output}");
            }
        }
    }

    private static async Task<(string Name, string Outcome)[]> RunAsync(
        ContractSteps test,
        string project,
        string? testClass = null,
        string? culture = null)
    {
        await Built.Value;

        var folder =
            test.Run.Evidence.PathOf($"unit/{test.Id}-{DateTime.UtcNow:HHmmssfff}-{project}-{culture}".TrimEnd('-'));

        var result = await ProcessRunner.RunAsync(
            "dotnet",
            [
                "test",
                Path.Combine(RunSettings.Repository, "tests", project),
                "-c",
                "Debug",
                "--no-build",
                "--logger",
                "trx;LogFileName=unit.trx",
                "--results-directory",
                folder,
                .. testClass is null ? Array.Empty<string>() : ["--filter", "FullyQualifiedName~" + testClass]
            ],
            timeout: TimeSpan.FromMinutes(20),
            environment: new Dictionary<string, string?> { [CultureVariable] = culture });

        var file = Path.Combine(folder, "unit.trx");

        if (!File.Exists(file))
        {
            throw new BlockedException($"{project} has no test result: {result.Output}");
        }

        return [.. SharedFile.LoadXml(file).Descendants()
            .Where(element => element.Name.LocalName == "UnitTestResult")
            .Select(element => (
                ((string)element.Attribute("testName")!).Split('(')[0].Split('.')[^1],
                (string)element.Attribute("outcome")!))];
    }
}
