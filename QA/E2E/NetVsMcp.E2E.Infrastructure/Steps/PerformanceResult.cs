namespace NetVsMcp.E2E.Infrastructure.Steps;

/// <summary>A performance limit was exceeded. Nothing else makes a performance case fail.</summary>
internal sealed class LimitExceededException(string message) : Exception(message);

/// <summary>One measured number. A higher one is worse when it has a limit.</summary>
/// <param name="Noise">A difference up to this is never a regression. Null: the number is only reported.</param>
internal sealed record Measurement(string Name, double Value, string Unit, double? Noise)
{
    /// <summary>The median of the baseline runs.</summary>
    public double? Baseline { get; init; }

    public double? Limit => Baseline is { } before && Noise is { } noise
        ? Math.Max(before * PerformanceResult.MaxFactor, before + noise)
        : null;
}

/// <summary>How much data a case expected and how much arrived.</summary>
internal sealed record DataCount(string Name, long Expected, long Received);

/// <summary>
/// What a performance case measured: numbers, data and the resources of Visual Studio. It is in the result whatever the
/// outcome. A baseline is a folder with at least three earlier runs on the same computer.
/// </summary>
internal sealed class PerformanceResult
{
    public const string FileName = "perf/measured.jsonl";

    /// <summary>More than this times the baseline is too slow or too large.</summary>
    internal const double MaxFactor = 1.5;

    private const int BaselineRuns = 3;
    private const double MemoryNoise = 64;

    private readonly List<Measurement> _measurements = [];
    private readonly List<DataCount> _data = [];

    public IReadOnlyList<Measurement> Measurements => _measurements;

    public IReadOnlyList<DataCount> Data => _data;

    /// <summary>The run's own Visual Studio, watched while the case runs.</summary>
    public ResourceWatch? Watch { get; set; }

    /// <summary>A number was compared with its limit. Without that a performance case does not pass.</summary>
    public bool IsJudged { get; set; }

    public void Measure(string name, double value, string unit, double? noise = null) =>
        _measurements.Add(new Measurement(name, Math.Round(value, 3), unit, noise));

    /// <summary>Adds to the data of this name.</summary>
    public void Count(string name, long expected, long received)
    {
        var index = _data.FindIndex(count => count.Name == name);

        if (index < 0)
        {
            _data.Add(new DataCount(name, expected, received));

            return;
        }

        var sum = _data[index];
        _data[index] = new DataCount(name, sum.Expected + expected, sum.Received + received);
    }

    /// <summary>
    /// Compares every measurement that has a limit with the baseline. Call it once the data is known to be correct:
    /// only then do the numbers go into the file that a later run can use as its baseline.
    /// </summary>
    public void Judge(ContractSteps test, bool visualStudio = true, string? baseline = null)
    {
        if (visualStudio && Watch is { } watch)
        {
            Measure("memory growth of Visual Studio at its peak", watch.PeakGrowth, "MiB", MemoryNoise);
        }

        Directory.CreateDirectory(Path.GetDirectoryName(test.Run.Evidence.PathOf(FileName))!);

        foreach (var measured in _measurements.Where(measured => measured.Noise is not null))
        {
            test.Run.Evidence.Append(
                FileName,
                new
                {
                    @case = test.Id,
                    machine = Environment.MachineName,
                    name = measured.Name,
                    value = measured.Value,
                    unit = measured.Unit,
                });
        }

        baseline ??= Environment.GetEnvironmentVariable(RunSettings.BaselineVariable);

        if (string.IsNullOrEmpty(baseline))
        {
            throw new BlockedException("Measured, but not judged: there is no baseline. "
                + $"Set {RunSettings.BaselineVariable} to a folder with {BaselineRuns} earlier runs.");
        }

        var compared = Compare(test.Id, _measurements, ReadBaseline(baseline));
        _measurements.Clear();
        _measurements.AddRange(compared);

        var exceeded = compared
            .Where(measured => measured.Value > measured.Limit)
            .Select(measured => $"{measured.Name}: {measured.Value} {measured.Unit}, "
                + $"baseline {measured.Baseline}, limit {measured.Limit:0.###}")
            .ToArray();

        test.Limit(
            exceeded.Length == 0,
            exceeded.Length == 0 ? "Every measurement is within its limit." : string.Join("; ", exceeded));
    }

    internal static object?[] ReadBaseline(string folder) => !Directory.Exists(folder)
        ? throw new BlockedException($"The baseline folder {folder} does not exist.")
        : [.. Directory.EnumerateFiles(folder, Path.GetFileName(FileName), SearchOption.AllDirectories)
            .SelectMany(RecordFile.Read)];

    /// <summary>The measurements with their baselines. Blocks when the two cannot be compared.</summary>
    internal static List<Measurement> Compare(
        string id,
        IEnumerable<Measurement> measurements,
        IEnumerable<object?> baseline)
    {
        var earlier = baseline
            .Where(row => row.GetString("case") == id)
            .ToArray();

        if (earlier.Any(row => row.GetString("machine") != Environment.MachineName))
        {
            throw new BlockedException("The baseline was measured on another computer.");
        }

        return [.. measurements.Select(measured =>
        {
            if (measured.Noise is null)
            {
                return measured;
            }

            var values = earlier
                .Where(row => row.GetString("name") == measured.Name && row.GetString("unit") == measured.Unit)
                .Select(row => JsonValue.ToDouble(row.Get("value")))
                .ToArray();

            return values.Length >= BaselineRuns
                ? measured with { Baseline = TracepointLoad.Median(values) }
                : throw new BlockedException($"The baseline has {values.Length} runs of '{measured.Name}', "
                    + $"{BaselineRuns} are needed.");
        })];
    }

    /// <summary>The form of the ledger.</summary>
    public object ToRecord(TimeSpan duration) => new
    {
        seconds = Math.Round(duration.TotalSeconds, 1),
        resources = Watch?.ToRecord(),
        data = _data.Select(count => new { name = count.Name, expected = count.Expected, received = count.Received }),
        measurements = _measurements.Select(measured =>
            new
            {
                name = measured.Name,
                value = measured.Value,
                unit = measured.Unit,
                baseline = measured.Baseline,
                limit = measured.Limit,
            }),
    };
}
