namespace NetVsMcp.E2E.Infrastructure.Running;

/// <summary>The run folder. JSON line files are only ever appended to, and case logs are never overwritten.</summary>
internal sealed class Evidence(string root)
{
    private readonly Lock _gate = new();

    public string Root { get; } = Directory.CreateDirectory(root).FullName;

    public string PathOf(string relative) => relative.Contains("${")
        ? throw new StepFailedException($"The placeholder in the path '{relative}' was not resolved.")
        : Path.GetFullPath(Path.Combine(Root, relative));

    public void Append(string file, object row)
    {
        var line = Json.Write(row) + "\n";
        lock (_gate) File.AppendAllText(PathOf(file), line);
    }

    public string WriteNew(string relative, string text)
    {
        var path = PathOf(relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
        stream.Write(Encoding.UTF8.GetBytes(text));

        return path;
    }

    public void WriteJson(
        string relative,
        object value) => File.WriteAllText(PathOf(relative), Json.Write(value, indented: true));
}
