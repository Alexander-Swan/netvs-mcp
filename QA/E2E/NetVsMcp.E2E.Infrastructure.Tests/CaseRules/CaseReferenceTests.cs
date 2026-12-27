namespace NetVsMcp.E2E.Infrastructure.Tests.CaseRules;

/// <summary>Names that cases use in code exist, where the catalog check does not see them.</summary>
public sealed class CaseReferenceTests : OfflineRun
{
    private ContractSteps Steps() => new(new TestCase("S99-001", "FX-FULL", Run));

    /// <summary>
    /// Workflows and measurements name fixture values, markers and unit tests in code, where the catalog check does not
    /// see them.
    /// </summary>
    [Fact]
    public void NamesUsedInCodeExist()
    {
        var steps = Steps();

        Assert.All(
            new[]
            {
                "program",
                "debugLine",
                "debugLine2",
                "declLine",
                "declColumn",
                "editLine",
                "tpLine",
                "consoleProject"
            },
            name => Assert.NotNull(steps.Fx(name)));

        var markers = FixtureBindings.ScanMarkers(Run.Files.PathOf("QaTp/Program.cs"));
        Assert.All(new[] { "tpLine", "tpLine2", "tpThreadLine" }, name => Assert.Contains(name, markers));

        foreach (var (project, file) in new[]
        {
            (UnitTests.Vsix, "TracepointResultsStoreTests"),
            (UnitTests.Broker, "BufferedAnalyticsTests")
        })
        {
            var source = File.ReadAllText(
                Directory.EnumerateFiles(
                    Path.Combine(RunSettings.Repository, "tests", project),
                    file + ".cs",
                    SearchOption.AllDirectories).Single());

            var call = Regex.Match(
                SourceOf(),
                file + "\",(?<names>[^)]+)\\)");

            Assert.All(
                Regex.Matches(call.Groups["names"].Value, "\"(\\w+)\"").Select(match => match.Groups[1].Value),
                name => Assert.Contains($" {name}(", source));
        }
    }

    [Fact]
    public void WorkflowRunsReferencedCases()
    {
        var ids = Regex.Matches(
            SourceOf("S20_Agents"),
            "\"((?:S\\d\\d|SMK)-(?:DT|[A-Z])?\\d+)\"")
            .Select(match => match.Groups[1].Value)
            .Where(candidate => !candidate.StartsWith("S20"))
            .Distinct()
            .ToArray();

        var known = TestProjects.CaseAssembly.GetTypes()
            .SelectMany(type => type.GetMethods())
            .SelectMany(method => method.GetCustomAttributes(typeof(QaCaseAttribute), false))
            .Cast<QaCaseAttribute>()
            .Select(attribute => attribute.Id)
            .ToHashSet();

        Assert.True(ids.Length >= 18, $"{ids.Length} cases");
        Assert.All(ids, id => Assert.Contains(id, known));
    }

    /// <summary>The source text of the cases, all of them or those of one folder.</summary>
    private static string SourceOf(string folder = "") =>
        string.Join(
            '\n',
            TestProjects.SourceFiles(Path.Combine(TestProjects.Cases, folder)).Select(File.ReadAllText));
}
