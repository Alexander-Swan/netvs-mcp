namespace NetVsMcp.E2E.Infrastructure.Fixtures;

/// <summary>
/// What is new in the record files. Each file's mark starts at its end when the case starts and moves on every time a
/// step has looked at it, so "no new click" followed by "one new click" counts only the second step's records.
/// </summary>
internal sealed class RecordCursor
{
    private readonly Dictionary<string, int> _marks = new(StringComparer.OrdinalIgnoreCase);

    public RecordCursor(string fixtures)
    {
        foreach (var folder in Directory.EnumerateDirectories(fixtures))
        {
            foreach (var file in Directory.EnumerateFiles(folder, "oracle*.jsonl"))
            {
                _marks[file] = RecordFile.Lines(file).Length;
            }
        }
    }

    public List<object?> Peek(string path) =>
        RecordFile.Parse(RecordFile.Lines(path).Skip(_marks.GetValueOrDefault(path)));

    public List<object?> Take(string path)
    {
        var records = Peek(path);

        _marks[path] = RecordFile.Lines(path).Length;

        return records;
    }

    /// <summary>Waits for a condition on the new records, then takes them whether it was met or not.</summary>
    public async Task<(bool Met, List<object?> Records)> TakeWhenAsync(
        string path,
        Func<List<object?>, bool> condition,
        TimeSpan timeout,
        TimeSpan settle = default)
    {
        var met = await Wait.UntilAsync(() => condition(Peek(path)), timeout);

        // An extra, wrong record would arrive right after the expected one.
        if (settle > TimeSpan.Zero)
        {
            await Task.Delay(settle);
        }

        return (met, Take(path));
    }
}
