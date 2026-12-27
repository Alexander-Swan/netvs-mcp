namespace NetVsMcp.E2E.Infrastructure.Running;

/// <summary>
/// Summary of a run, computed from its ledger. A case counts as passed only when all its attempts passed, and a tool
/// counts as covered only through a successful call in a passing case. Covered does not mean that its effect was
/// judged.
/// </summary>
internal sealed record RunReport(
    IReadOnlyDictionary<string, string> Outcomes,
    IReadOnlyList<string> CoveredTools,
    IReadOnlyList<string> UncoveredTools)
{
    /// <summary>Parts of a procedure that its case left out, whatever its status.</summary>
    public IReadOnlyList<string> NotCovered { get; private init; } = [];

    /// <summary>Unexpected dialogs that were answered while a case ran.</summary>
    public IReadOnlyList<string> Dialogs { get; private init; } = [];

    /// <summary>
    /// Cases over their time limit. They do not fail for it, because the time depends on the machine.
    /// </summary>
    public IReadOnlyList<string> TooSlow { get; private init; } = [];

    /// <summary>The time of every attempt in seconds, the slowest first.</summary>
    public IReadOnlyList<(string Id, double Seconds)> Times { get; private init; } = [];

    /// <summary>What each performance case measured.</summary>
    public IReadOnlyList<(string Id, string Status, object? Measured)> Performance { get; private init; } = [];

    public static RunReport Create(IEnumerable<object?> ledger, IEnumerable<string> tools)
    {
        var cases = ledger
            .GroupBy(record => record.GetString("caseId")!)
            .ToDictionary(group => group.Key, group => group.ToArray());

        var outcomes = cases.ToDictionary(
            row => row.Key,
            row =>
                row.Value.Select(record => record.GetString("status")!).FirstOrDefault(text =>
                    text != CaseStatus.Passed)
                    ?? CaseStatus.Passed);

        var covered = cases
            .Where(row => outcomes[row.Key] == CaseStatus.Passed)
            .SelectMany(row => row.Value.SelectMany(record => record.Items("provenTools").Cast<string>()))
            .ToHashSet();

        var all = tools.Order(StringComparer.Ordinal).ToArray();

        return new RunReport(
            outcomes,
            [.. all.Where(covered.Contains)],
            [.. all.Where(text => !covered.Contains(text))])
        {
            NotCovered = [.. cases.SelectMany(row =>
                row.Value
                    .SelectMany(record => record.Items("notCovered"))
                    .Distinct()
                    .Select(node => $"{row.Key}: {node}"))],
            Dialogs = [.. cases.SelectMany(row =>
                row.Value
                    .SelectMany(record => record.Items("dialogs"))
                    .Distinct()
                    .Select(dialog => $"{row.Key}: {dialog}"))],
            Times = [.. cases
                .SelectMany(row => row.Value.Select(record =>
                    (row.Key, Seconds: (record.GetInteger("durationMs") ?? 0) / 1000.0)))
                .OrderByDescending(entry => entry.Seconds)],
            Performance = [.. cases.SelectMany(row =>
                row.Value
                    .Where(record => record.Get("performance") is not null)
                    .Select(record => (row.Key, record.GetString("status")!, record.Get("performance"))))],
            TooSlow = [.. cases.SelectMany(row =>
                row.Value
                    .Select(record => record.GetString("tooSlow"))
                    .OfType<string>()
                    .Select(reason => $"{row.Key}: {reason}"))],
        };
    }

    public string ToMarkdown()
    {
        var text = new StringBuilder("# Live run\n\n| Status | Cases |\n|---|---:|\n");

        foreach (var group in Outcomes
            .GroupBy(outcome => outcome.Value)
            .OrderBy(entry => entry.Key))
        {
            text.Append($"| {group.Key} | {group.Count()} |\n");
        }

        text.Append($"\nTools called successfully in a passing case: {CoveredTools.Count} of "
            + $"{CoveredTools.Count + UncoveredTools.Count}\n");

        if (UncoveredTools.Count > 0)
        {
            text.Append($"\nNot called successfully in this run: {string.Join(", ", UncoveredTools)}\n");
        }

        foreach (var (id, status) in Outcomes.Where(outcome => outcome.Value != CaseStatus.Passed))
        {
            text.Append($"\n- {id}: {status}");
        }

        if (NotCovered.Count > 0)
        {
            text.Append("\n\nNot covered:\n" + string.Concat(NotCovered.Select(name => $"\n- {name}")));
        }

        if (Dialogs.Count > 0)
        {
            text.Append("\n\nDialogs answered during a case:\n"
                + string.Concat(Dialogs.Select(name => $"\n- {name}")));
        }

        if (TooSlow.Count > 0)
        {
            text.Append("\n\nOver the time limit:\n" + string.Concat(TooSlow.Select(name => $"\n- {name}")));
        }

        foreach (var (id, status, measured) in Performance)
        {
            text.Append($"\n\n## {id}: {status}\n");
            AppendPerformance(text, measured);
        }

        if (Times.Count > 0)
        {
            text.Append("\n\n| Case | Seconds |\n|---|---:|\n");

            foreach (var (id, seconds) in Times)
            {
                text.Append(CultureInfo.InvariantCulture, $"| {id} | {seconds:0.0} |\n");
            }
        }

        return text.Append('\n').ToString();
    }

    private static void AppendPerformance(StringBuilder text, object? measured)
    {
        static string Show(object? value) => value is null ? "-" : JsonValue.Text(value);

        text.Append($"\nTime: {Show(measured.Get("seconds"))} s\n");

        if (measured.Get("resources") is { } resources)
        {
            text.Append("\n| The run's Visual Studio | Before | After | Peak |\n|---|---:|---:|---:|\n");

            foreach (var (name, key) in new[] { ("Private memory, MiB", "memoryMiB"), ("Handles", "handles") })
            {
                var row = resources.Get(key);

                text.Append(
                    $"| {name} | {Show(row.Get("before"))} | {Show(row.Get("after"))} | {Show(row.Get("peak"))} |\n");
            }
        }

        if (measured.Items("data") is { Count: > 0 } data)
        {
            text.Append("\n| Data | Expected | Received |\n|---|---:|---:|\n");

            foreach (var row in data)
            {
                text.Append(
                    $"| {row.GetString("name")} | {Show(row.Get("expected"))} | {Show(row.Get("received"))} |\n");
            }
        }

        if (measured.Items("measurements") is { Count: > 0 } measurements)
        {
            text.Append("\n| Measurement | Value | Unit | Baseline | Limit |\n|---|---:|---|---:|---:|\n");

            foreach (var row in measurements)
            {
                text.Append($"| {row.GetString("name")} | {Show(row.Get("value"))} | {row.GetString("unit")} "
                    + $"| {Show(row.Get("baseline"))} | {Show(row.Get("limit"))} |\n");
            }
        }
    }
}
