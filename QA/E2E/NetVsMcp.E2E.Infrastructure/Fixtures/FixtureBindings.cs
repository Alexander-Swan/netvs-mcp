namespace NetVsMcp.E2E.Infrastructure.Fixtures;

/// <summary>
/// The <c>${fx.*}</c> values of each fixture: fixed values from <c>fixtures.json</c>, and line and column numbers of
/// the
/// <c>QA:</c> markers in the fixture sources, so cases never contain line numbers.
/// </summary>
internal sealed partial class FixtureBindings
{
    /// <summary>Fixtures that open QaFull.slnx and therefore also see its console and tracepoint values.</summary>
    private static readonly string[] FullSolution =
        ["FX-FULL", "FX-TESTS", "FX-WINFORMS", "FX-WPF", "FX-WEB", "FX-BLAZOR", "FX-VB", "FX-FS", "FX-LOCALE"];

    private readonly Dictionary<string, Dictionary<string, object?>> _fixtures = [];

    [GeneratedRegex(@"(?<open>/\*|//|')\s*QA:(?<names>[A-Za-z0-9_.]+(?:,[A-Za-z0-9_.]+)?)"
        + @"(?:@(?<token>\w+))?(?<close>\*/)?")]
    private static partial Regex Marker();

    public FixtureBindings(string root)
    {
        var definitions =
            (Dictionary<string, object?>)Json.ReadFile(Path.Combine(root, "fixtures.json")).Get("fixtures")!;

        foreach (var name in definitions.Keys)
        {
            _fixtures[name] = Build(root, definitions, name);
        }

        var copies = Json.ReadFile(Path.Combine(root, "multi", "multi.json")).Items("copies");
        var multi = _fixtures["FX-MULTI"];
        multi["copies"] = copies;
        multi["solutionPath"] = copies[0].Get("solutionPath");
        multi["second.solutionPath"] = copies[1].Get("solutionPath");
    }

    /// <summary>
    /// Values bound while a case runs, such as the PID of a program it started. They win over everything else.
    /// </summary>
    public Dictionary<string, object?> Runtime { get; } = [];

    public object? Find(string fixture, string name)
    {
        if (Runtime.TryGetValue(name, out var bound))
        {
            return bound;
        }

        IEnumerable<string> order = FullSolution.Contains(fixture)
            ? [fixture, "FX-CONSOLE", fixture == "FX-LOCALE" ? "FX-TP" : "FX-FULL"]
            : [fixture];

        return order.Select(file => _fixtures.GetValueOrDefault(file)?.GetValueOrDefault(name)).FirstOrDefault(value =>
            value is not null);
    }

    public IReadOnlyDictionary<string, Dictionary<string, object?>> All => _fixtures;

    public static Dictionary<string, long> ScanMarkers(string path)
    {
        var found = new Dictionary<string, long>();
        var number = 0;

        foreach (var line in SharedFile.ReadAllLines(path))
        {
            number++;

            foreach (Match match in Marker().Matches(line))
            {
                var block = match.Groups["open"].Value == "/*";

                if (block && !match.Groups["close"].Success)
                {
                    continue;
                }

                var names = match.Groups["names"].Value.Split(',');
                found[names[0]] = number;

                if (names.Length == 1)
                {
                    continue;
                }

                var column = block ? match.Index + match.Length
                    : match.Groups["token"].Success ? line.IndexOf(
                        match.Groups["token"].Value,
                        StringComparison.Ordinal)
                    : -1;

                found[names[1]] = column >= 0
                    ? column + 1
                    : throw new InvalidDataException($"{path}:{number}: marker {names[1]} has no column.");
            }
        }

        return found;
    }

    private static Dictionary<string, object?> Build(string root, Dictionary<string, object?> definitions, string name)
    {
        var definition = definitions[name];
        var values = new Dictionary<string, object?>();

        var parents = definition.Get("inherits") is string single
            ? [single]
            : definition.Items("inherits").Cast<string>();

        foreach (var parent in parents)
        {
            Merge(values, Build(root, definitions, parent));
        }

        if (definition.Get("values") is Dictionary<string, object?> fixedValues)
        {
            Merge(values, fixedValues);
        }

        foreach (var file in definition.Items("scan").Cast<string>())
        {
            foreach (var (marker, position) in ScanMarkers(Path.Combine(root, file)))
            {
                values[marker] = position;
            }
        }

        if (definition.GetString("solution") is { } solution)
        {
            values["solutionPath"] = Path.GetFullPath(Path.Combine(root, solution));
            values["solutionName"] = Path.GetFileNameWithoutExtension(solution);
        }

        return values;
    }

    private static void Merge(Dictionary<string, object?> target, Dictionary<string, object?> source)
    {
        foreach (var (key, value) in source)
        {
            target[key] = value;
        }
    }
}
