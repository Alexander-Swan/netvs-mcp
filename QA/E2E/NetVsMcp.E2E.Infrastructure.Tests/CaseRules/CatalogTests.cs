using NetVsMcp.E2E.Tests.S22_Router;
using NetVsMcp.E2E.Tests.S90_MalformedCalls;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace NetVsMcp.E2E.Infrastructure.Tests.CaseRules;

/// <summary>
/// Every case of the frozen catalog exists exactly once here, with the same steps, checks and captures.
/// </summary>
public sealed class CatalogTests
{
    private static readonly string CatalogPath = Path.Combine(RunSettings.Repository, @"QA\catalog\catalog.json");

    /// <summary>Steps that were shortened on purpose, because the original took minutes.</summary>
    private static readonly HashSet<string> Shortened =
    [
        "S12-DT01 step 7", "S12-DT01 step 8",
        "S17-008 step 2", "S17-008 step 9",
        "REG-025 step 2", "REG-025 step 9", "REG-025 step 10",
    ];

    /// <summary>
    /// Steps that state what debug_continue and debug_step do since 2.5.2: continue waits for the next stop, and both
    /// replies name its line.
    /// </summary>
    private static readonly HashSet<string> StopIsReported =
    [
        "REG-012 step 10", "REG-019 step 8", "REG-020 step 10", "S11-001 step 7",
        "S11-002 step 5", "S11-002 step 6", "S11-002 step 7", "S11-003 step 12", "S11-004 step 5", "S11-005 step 8",
        "S12-005 step 11", "S12-005 step 15", "S12-008 step 10", "S12-010 step 8", "S12-011 step 5",
        "S13-002 step 8", "S13-002 step 11",
        "S13-006 step 8", "S13-006 step 12", "S13-006 step 15", "S14-A02 step 14",
        "S14-D05 step 14", "S14-D05 step 27", "S19-002 step 11", "S19-005 step 21",
    ];

    /// <summary>Visual Studio does not report the column of a caller or in C++; the reply no longer says 0.</summary>
    private static readonly HashSet<string> WithoutColumn = ["S11-014 step 4", "S12-001 step 5"];

    /// <summary>Steps that name the exact pipe of the tested build. The catalog knew only the Debug build.</summary>
    private static readonly HashSet<string> PipeOfTheBuild = ["S01-001 step 2"];

    /// <summary>
    /// Cases that the review of 2026-12-26 made stricter: they read back what they changed, look at real data and name
    /// the error they expect. The catalog's weaker steps are no longer the reference. S12-003 and S12-DT01 read the
    /// members of an expansion in the documented form as well; S12-C022 alone judges the form.
    /// S06-007 first waits until Visual Studio has read the files that an earlier case restored.
    /// </summary>
    private static readonly HashSet<string> Strengthened =
    [
        "S02-006", "S04-008", "S05-005", "S06-002", "S06-007", "S09-001", "S12-003", "S12-006", "S12-DT01",
        "S13-001", "S13-007", "S14-D05", "S14-G04", "S15-005",
        "SMK-008",
        // These wait for the debugger, which leaves the program a moment after its last record.
        "REG-012", "SMK-012",
        // The replies became shorter on 2026-12-29.
        "REG-029", "S02-004", "S04-002", "S06-001", "S06-008", "S08-001", "S08-002", "S08-003",
        "S14-F11", "S14-H05", "S15-003", "S16-003", "S19-001", "S04-001",
    ];

    /// <summary>Cases the catalog never had: functional checks of its performance cases, later behavior.</summary>
    private static readonly HashSet<string> Added =
    [
        "S04-C001", "S04-C002", "S04-C003", "S04-C004", "S04-C005", "S04-C006",
        "S05-011", "S05-012", "S05-013", "S05-C004", "S05-C005", "S05-C006", "S06-011",
        "S07-C006", "S07-C007", "S07-C008", "S07-C009", "S07-C010", "S07-C011", "S07-C012",
        "S08-C001", "S08-C002", "S09-C001", "S09-C002",
        "S13-C006", "S13-C007", "S13-C008", "S13-C009", "S13-C010", "S13-C011", "S13-C012", "S14-C15", "S15-C02",
        "S09-004", "S11-C013", "S11-C014", "S11-C015", "S11-C016", "S11-C017", "S11-C018",
        "S14-C12", "S14-C13", "S14-C14", "S14-I04", "S14-I05", "S15-C01", "S21-005", "S21-006",
        "S03-C002", "S04-C007", "S04-C008", "S04-C009", "S04-C010", "S05-C007", "S08-C003", "S09-C003", "S12-014",
        "S12-015", "S12-016", "S12-C022", "S12-C023", "S16-C002", "S18-007", "S19-007", "S15-C03", "S15-C04",
        "S11-C019", "S11-C020",
        "S04-C011", "S03-C003", "S04-C012", "S04-C013", "S06-C013", "S14-C16", "S02-C002", "S17-C001",
        "S22-C001", "S22-C002", "S22-C003", "S22-C004",
        "S06-C014", "S16-C003", "S01-C001", "S17-C002", "S06-C015", "S01-C002",
        "S12-C024",
        "S14-E09",
        "S13-C013",
        "S13-C014",
        "S11-C021",
        "S05-C008",
        "S05-C009",
        "S06-C016",
        "S10-C007",
        "S10-C008",
        "S07-C013",
        "S06-C017",
        "S12-C025",
        "S05-C010",
        "S06-C018",
        "S04-C014",
        "S11-C022",
        "S06-C019",
    ];

    /// <summary>The catalog calls these performance cases, but they judge routing and settings.</summary>
    private static readonly HashSet<string> Relabelled =
        ["S22-001", "S22-002", "S22-003", "S22-006", "S22-007", "S22-008"];

    private readonly Dictionary<string, object?>[] _catalog;

    public CatalogTests()
    {
        Assert.SkipUnless(File.Exists(CatalogPath), "The QA folder is local and not in this checkout.");
        _catalog = [.. Json.ReadFile(CatalogPath).Items("cases").Cast<Dictionary<string, object?>>()];
    }

    [Fact]
    public void EveryCaseExistsOnce()
    {
        var expected = _catalog
            .Select(item => item.GetString("id")!)
            .Order(StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(513, expected.Length);

        Assert.DoesNotContain(expected, Added.Contains);

        Assert.Equal(expected.Concat(Added).Order(StringComparer.Ordinal), Implemented()
            .Select(check => check.Id)
            .Order(StringComparer.Ordinal));
    }

    [Fact]
    public void MetadataIsUnchanged()
    {
        var catalog = _catalog.ToDictionary(item => item.GetString("id")!);
        var differences = new List<string>();

        foreach (var method in Methods())
        {
            if (method.GetCustomAttribute<QaCaseAttribute>() is not { } info || Added.Contains(info.Id))
            {
                continue;
            }

            var row = catalog[info.Id];

            void Compare(string name, string? expected, string actual)
            {
                if ((expected ?? "") != actual)
                {
                    differences.Add($"{info.Id} {name}: '{actual}', catalog '{expected}'");
                }
            }

            Compare("suite", row.GetString("suite"), info.Suite);
            Compare("area", Relabelled.Contains(info.Id) ? "functional" : row.GetString("area"), info.Area);
            Compare("priority", row.GetString("priority"), info.Priority);
            Compare("fixture", row.GetString("fixture"), info.Fixture);

            // The owner replaced the check of the translations on screen by a check of the text keys (2026-12-24).
            var title = info.Id == "S19-004"
                ? "Every translation key is present"
                : row.GetString("title");

            Compare("title", title, info.Title);

            var tools = info.Tools.Split(' ');
            var catalogTools = row.Items("tools").Cast<string>().ToArray();

            // A stricter case may need more tools, but still covers those it had.
            if (Strengthened.Contains(info.Id))
            {
                tools = [.. tools.Intersect(catalogTools)];
            }

            Compare(
                "tools",
                string.Join(' ', catalogTools.Order(StringComparer.Ordinal)),
                string.Join(' ', tools.Order(StringComparer.Ordinal)));
        }

        Assert.True(differences.Count == 0, string.Join('\n', differences));
    }

    /// <summary>A wrong type here compiles, and the case would fail only in a live run.</summary>
    [Fact]
    public void EveryIndependentCheckCanBeCreated()
    {
        var checks = TestProjects.CaseAssembly.GetTypes()
            .SelectMany(type => type.GetMethods())
            .Select(method => method.GetCustomAttribute<QaCaseAttribute>()?.VerifiedBy)
            .OfType<Type>()
            .ToArray();

        Assert.Equal(191, checks.Length);
        Assert.All(checks, check => Assert.True(check.IsSubclassOf(typeof(IndependentCheck)), check.Name));
        Assert.All(checks, check => Assert.NotNull(check.GetConstructor([typeof(TestCase)])));
    }

    [Fact]
    public void TheManualProceduresAreThoseOfTheCatalog()
    {
        var cases = Json.ReadFile(Path.Combine(RunSettings.Repository, @"QA\catalog\catalog.json")).Items("cases");

        string[] Procedure(string id) =>
            [.. cases.Single(row => row.GetString("id") == id).Items("procedure").Cast<string>()];

        Assert.Equal(Procedure("S22-008"), RouterTests.LegacyUpgrade);
    }

    [Fact]
    public async Task StepsAreUnchanged()
    {
        var differences = new List<string>();

        var (steps, checks, contracts, notPorted) = (0, 0, 0, new List<string>());

        foreach (var (id, plan) in Implemented().Where(item => !Added.Contains(item.Id)))
        {
            var row = _catalog.Single(item => item.GetString("id") == id);
            var expected = row.Items("steps");
            var planned = await plan();

            if (planned.IsContract)
            {
                contracts++;
                continue;
            }

            if (Strengthened.Contains(id))
            {
                Assert.True(planned.Plan.Count >= expected.Count, $"{id} has fewer steps than the catalog.");
                continue;
            }

            var actual = planned.Plan;

            if (actual.Count == 0)
            {
                notPorted.Add(id);

                if (expected.Count > 0)
                {
                    differences.Add($"{id}: not ported, although the catalog has steps");
                }

                continue;
            }

            if (actual.Count != expected.Count)
            {
                differences.Add($"{id}: {actual.Count} steps, catalog {expected.Count}");
                continue;
            }

            foreach (var (number, step) in actual.Index())
            {
                var (left, right) = (Describe(expected[number]), Describe(step));

                var name = $"{id} step {number + 1}";

                var intended = Shortened.Contains(name)
                    || StopIsReported.Contains(name)
                    || WithoutColumn.Contains(name)
                    || PipeOfTheBuild.Contains(name);

                if (left != right && !intended)
                {
                    differences.Add($"{name}:\n  catalog {left}\n  here    {right}");
                }

                steps++;
                checks += step.Checks?.Length ?? 0;
            }
        }

        TestContext.Current.TestOutputHelper?.WriteLine($"{steps} steps and {checks} checks compared; {contracts} "
            + $"contract cases; not ported ({notPorted.Count}): {string.Join(' ', notPorted)}");

        Assert.True(
            differences.Count == 0,
            $"{differences.Count} differences\n" + string.Join('\n', differences.Take(40)));
    }

    [Fact]
    public async Task EveryPlaceholderEnds()
    {
        var (seen, open) = (0, new List<string>());

        foreach (var (id, plan) in Implemented())
        {
            foreach (var text in (await plan()).Plan
                .SelectMany(spec => Texts(spec.Arguments).Concat(spec.Checks ?? []))
                .Where(value => value.Contains("${")))
            {
                seen++;

                if (TestCase.HasOpenPlaceholder(text))
                {
                    open.Add($"{id}: {text}");
                }
            }
        }

        Assert.True(seen > 500, $"Only {seen} texts with placeholders.");
        Assert.True(open.Count == 0, string.Join('\n', open));

        static IEnumerable<string> Texts(object? value) => value switch
        {
            string text => [text],
            Dictionary<string, object?> map => map.Values.SelectMany(Texts),
            List<object?> list => list.SelectMany(Texts),
            _ => [],
        };
    }

    /// <summary>
    /// Every condition of the former PowerShell contracts is still stated, recognized by its message.
    /// </summary>
    [Fact]
    public void ContractConditionsAreUnchanged()
    {
        // A long message is written as several texts joined with "+".
        var source = Regex.Replace(TestSource(), """
            "\s*\+\s*\$?"
            """, "");

        var (compared, missing) = (0, new List<string>());

        foreach (var contract in _catalog.Where(item => item.Get("executor") is not null))
        {
            foreach (var assertion in contract.Get("executor").Items("assertions").Cast<string>())
            {
                // The message is the last quoted argument. Compare up to its first inserted value.
                var message = Regex.Match(assertion, """(?:'(?<m>(?:[^']|'')+)'|"(?<m>[^"]+)")\)?\s*\z""")
                    .Groups["m"].Value
                    .Replace("''", "'");

                var parts = message.Split('$');
                var text = parts[0].Length >= 12 ? parts[0] : parts.MaxBy(part => part.Length)!;
                text = Regex.Replace(text, @"\A(?:tool|index|scoped)\b", "").Trim('(', ')', '.', ':', ' ');
                compared++;

                if (text.Length < 12 || !source.Contains(text))
                {
                    missing.Add($"{contract.GetString("id")}: {assertion}");
                }
            }
        }

        TestContext.Current.TestOutputHelper?.WriteLine($"{compared} conditions compared");

        Assert.True(
            compared > 100 && missing.Count == 0,
            $"{missing.Count} of {compared} conditions are missing:\n" + string.Join('\n', missing.Distinct()));
    }

    /// <summary>The cases, with the files outside their project that hold conditions of several cases.</summary>
    private static string TestSource() =>
        string.Concat(
            TestProjects.SourceFiles(TestProjects.Cases)
                .Concat(Directory.EnumerateFiles(Path.Combine(TestProjects.Infrastructure, "Running"), "*Suite.cs"))
                .Append(Path.Combine(TestProjects.Infrastructure, @"Steps\ContractSteps.cs"))
                .Select(File.ReadAllText));

    /// <summary>The catalog says "oracle" where the tests say "independent record" or "independent check".</summary>
    private static string WithoutJargon(string text) =>
        Regex.Replace(
            text,
            @"\b(?:oracle|independent record|independent check)(?=s?\b)",
            "oracle",
            RegexOptions.IgnoreCase);

    /// <summary>The catalog knows breakpoint names in English only.</summary>
    private static string InEnglish(string check) => check
        .Replace("${run.line}", "line")
        .Replace("${run.buildPane}", "Build")
        .Replace("${run.debugPane}", "Debug")
        .Replace("${run.solutionExplorer}", "Solution Explorer")
        .Replace("${run.errorList}", "Error List")
        .Replace("${run.outputWindow}", "Output");

    /// <summary>
    /// The catalog dates from replies with a success/value wrapper. Only the UI and web tools still have it; for the
    /// others "ok" says the same.
    /// </summary>
    private static List<object?> WithoutWrapper(string? tool, IEnumerable<string> checks) =>
        tool is null || tool.StartsWith("ui_") || tool.StartsWith("web_")
            ? [.. checks]
            :
            [
                .. checks
                    .Where(check => !Regex.IsMatch(check, @"^(?:\.\.|value\.)success == true$"))
                    .Select(check => check.StartsWith("value.") ? check["value.".Length..] : check)
            ];

    private static string Describe(object? step) => JsonValue.Text(new Dictionary<string, object?>
    {
        ["tool"] = step.GetString("tool"),
        ["args"] = Sorted(step.Get("args") ?? new Dictionary<string, object?>()), ["expect"] = WithoutJargon(
            step.GetString("expect") ?? ""),
        ["check"] = WithoutWrapper(step.GetString("tool"), step.Items("check").Cast<string>()),
        ["capture"] = step.Items("capture"),
    });

    private static string Describe(StepSpec step) => JsonValue.Text(new Dictionary<string, object?>
    {
        ["tool"] = step.Tool, ["args"] = Sorted(step.Arguments), ["expect"] = WithoutJargon(step.Expect),
        ["check"] = WithoutWrapper(step.Tool, (step.Checks ?? []).Select(InEnglish)),
        ["capture"] = step.Captures.ToList<object?>(),
    });

    private static object? Sorted(object? value) => value switch
    {
        Dictionary<string, object?> map => map
            .OrderBy(pair => pair.Key, StringComparer.Ordinal)
            .ToDictionary(pair => pair.Key, pair => Sorted(pair.Value)),
        List<object?> list => list.Select(Sorted).ToList(),
        _ => value,
    };

    private static IEnumerable<MethodInfo> Methods() => TestProjects.CaseAssembly.GetTypes()
        .Where(type => type.IsSubclassOf(typeof(QaSuite)))
        .SelectMany(type =>
            type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Where(method =>
                method.IsDefined(typeof(FactAttribute))));

    private static IEnumerable<(string Id, Func<Task<TestCase>> Plan)> Implemented()
    {
        foreach (var method in Methods())
        {
            Task<TestCase> Plan(params object[] row) =>
                ((QaSuite)Activator.CreateInstance(method.DeclaringType!, new RunFixture())!).PlanAsync(method, row);

            if (method.GetCustomAttribute<QaCaseAttribute>() is { } info)
            {
                yield return (info.Id, () => Plan());
            }
            else
            {
                foreach (var id in MalformedCallTests.Ids)
                {
                    yield return (id, () => Plan(id));
                }
            }
        }
    }
}
