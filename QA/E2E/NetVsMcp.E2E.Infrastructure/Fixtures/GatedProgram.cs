namespace NetVsMcp.E2E.Infrastructure.Fixtures;

/// <summary>One batch of a gated program: the records from its <c>batch-begin</c> to its <c>batch-end</c>.</summary>
internal sealed record Batch(List<object?> Records)
{
    public List<object?> Visits => Records.OfKind("visit", "thread-visit");

    /// <summary>How much a counter of the program grew during the batch.</summary>
    public long Growth(string counter) =>
        (Records.LastOrDefault(record => record.Is("batch-end")).GetInteger(counter)
            ?? 0) - (Records.FirstOrDefault(record => record.Is("batch-begin")).GetInteger(counter) ?? 0);
}

/// <summary>
/// QaTp or QaVb: a program that waits for lines in its gate file and writes one record file per process.
/// </summary>
internal sealed class GatedProgram(string folder, string gateFile, string recordPrefix)
{
    private Dictionary<string, int> _known = [];
    private int _endedBatches;

    public string Folder => folder;

    public string Gate { get; } = Path.Combine(folder, gateFile);

    public string RecordPath(long pid) => Path.Combine(folder, $"{recordPrefix}{pid}.jsonl");

    public List<object?> Records(long pid) => RecordFile.Read(RecordPath(pid));

    /// <summary>
    /// Creates the gate if it is missing. Lines already in it are ignored by a program that starts later.
    /// </summary>
    public void CreateGate()
    {
        if (!File.Exists(Gate))
        {
            File.WriteAllText(Gate, "");
        }
    }

    /// <summary>From now on only a <c>ready</c> record written later counts.</summary>
    public void MarkKnown() => _known = RecordFiles().ToDictionary(file => file, file => RecordFile.Read(file).Count);

    /// <summary>Waits for a process to report that it is ready, and returns its PID.</summary>
    public async Task<long> WaitReadyAsync(TimeSpan? timeout = null, long[]? except = null)
    {
        long? pid = null;

        await Wait.UntilAsync(() =>
        {
            pid = RecordFiles()
                .Where(file =>
                    RecordFile.Read(file).Skip(_known.GetValueOrDefault(file)).Any(record => record.Is("ready")))
                .Select(PidOf)
                .Where(candidate => except?.Contains(candidate) != true)
                .Cast<long?>()
                .FirstOrDefault();

            return pid is not null;
        }, timeout ?? TimeSpan.FromSeconds(40));

        return pid ?? throw new InvalidOperationException($"No new ready record in {folder}.");
    }

    public async Task SendAsync(string line)
    {
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                using var stream = new FileStream(Gate, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
                stream.Write(Encoding.UTF8.GetBytes(line + "\n"));

                return;
            }
            catch (IOException) when (attempt < 50)
            {
                // The program may have the gate open at this moment.
                await Task.Delay(100);
            }
        }
    }

    /// <summary>Sends a command and returns everything the program wrote up to the record that ends it.</summary>
    public async Task<Batch> RunAsync(long pid, string line, string until = "batch-end", TimeSpan? timeout = null)
    {
        var before = Records(pid).Count;

        await SendAsync(line);
        List<object?> written = [];

        return await Wait.UntilAsync(
            () => (written = [.. Records(pid).Skip(before)]).Any(record => record.Is(until)),
            timeout ?? TimeSpan.FromSeconds(120))
            ? new Batch(written)
            : throw new InvalidOperationException($"The program wrote no {until} record after '{line}'.");
    }

    /// <summary>Sends a command without waiting, for a program that is paused or will stop on the way.</summary>
    public async Task SendWithoutWaitingAsync(long pid, params string[] lines)
    {
        _endedBatches = Records(pid).OfKind("batch-end").Count;

        foreach (var line in lines)
        {
            await SendAsync(line);
        }
    }

    /// <summary>Waits for the batch a command sent without waiting started.</summary>
    public async Task<Batch> WaitForBatchAsync(long pid)
    {
        if (!await Wait.UntilAsync(
            () => Records(pid).OfKind("batch-end").Count > _endedBatches,
            TimeSpan.FromSeconds(90)))
        {
            throw new InvalidOperationException("The program did not finish the batch.");
        }

        var records = Records(pid);

        var end = records
            .Select((record, i) => (r: record, i))
            .Where(entry => entry.r.Is("batch-end"))
            .ElementAt(_endedBatches).i;

        return new Batch(records[records.FindLastIndex(end, record => record.Is("batch-begin"))..(end + 1)]);
    }

    private string[] RecordFiles() => Directory.GetFiles(folder, recordPrefix + "*.jsonl");

    private static long PidOf(string file) =>
        long.Parse(Path.GetFileNameWithoutExtension(file).Split('-')[^1], CultureInfo.InvariantCulture);
}
