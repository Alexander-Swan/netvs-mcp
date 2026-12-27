namespace NetVsMcp.E2E.Infrastructure.Fixtures;

/// <summary>
/// The JSON line files the fixture programs write about themselves. They are the independent account of what a program
/// really did, whatever the tools report.
/// </summary>
internal static class RecordFile
{
    public static string[] Lines(string path)
    {
        string text;

        try
        {
            text = SharedFile.ReadAllText(path);
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            return [];
        }

        return text.Length == 0 ? [] : text.TrimEnd('\n').Split('\n');
    }

    /// <summary>
    /// Every complete record. Only the last line can be incomplete, while the program still writes it.
    /// </summary>
    public static List<object?> Read(string path) => Parse(Lines(path));

    public static List<object?> Parse(IEnumerable<string> lines) =>
        [.. lines
            .Select(line => JsonValue.TryParse(line, out var row) ? row : null)
            .Where(record => record is Dictionary<string, object?>)];

    public static bool Is(this object? record, string kind) => record.GetString("kind") == kind;

    public static List<object?> OfKind(this IEnumerable<object?> records, params string[] kinds) =>
        [.. records.Where(record => kinds.Contains(record.GetString("kind")))];

    public static List<object?> Values(
        this IEnumerable<object?> records,
        string key) => [.. records.Select(record => record.Get(key))];

    /// <summary>The records from the last <c>start</c> on: the files are appended to, and PIDs come back.</summary>
    public static List<object?> LastRun(this List<object?> records, long? pid = null)
    {
        var start =
            records.FindLastIndex(record => record.Is("start") && (pid is null || record.GetInteger("pid") == pid));

        if (start < 0)
        {
            return [];
        }

        var next = pid is null
            ? -1
            : records.FindIndex(start + 1, record => record.Is("start") && record.GetInteger("pid") != pid);

        return next < 0 ? records[start..] : records[start..next];
    }
}
