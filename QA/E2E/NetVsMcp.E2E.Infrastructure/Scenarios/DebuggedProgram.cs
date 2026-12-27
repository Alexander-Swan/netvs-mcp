using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Infrastructure.Scenarios;

/// <summary>What the program recorded during one command, and how long the batch took.</summary>
internal sealed record TimedBatch(List<object?> Records, double Seconds)
{
    public List<object?> Visits { get; } = Records.OfKind("visit", "thread-visit");
}

/// <summary>
/// QaTp under the debugger, for batches of many thousand hits: its record file is read piece by piece instead of from
/// the
/// start each time.
/// </summary>
internal sealed class DebuggedProgram
{
    /// <summary>Seven values of different types, as one message.</summary>
    public const string SevenValues = "{i} {dbl} {flag} {byteMax} {ch} {en} {token}";

    /// <summary>Twenty values: the seven three times, without the last token.</summary>
    public const string TwentyValues = $"{SevenValues} {SevenValues} {{i}} {{dbl}} {{flag}} {{byteMax}} {{ch}} {{en}}";

    private readonly ContractSteps _test;
    private readonly GatedProgram _program;
    private readonly string _path;
    private readonly Dictionary<string, long> _markers;
    private long _position;

    private DebuggedProgram(ContractSteps test, GatedProgram program, long pid)
    {
        (_test, _program, _path) = (test, program, program.RecordPath(pid));
        _markers = FixtureBindings.ScanMarkers(Source);
        _position = new FileInfo(_path).Length;
    }

    public string Source => Path.Combine(_program.Folder, "Program.cs");

    public static async Task<DebuggedProgram> StartAsync(ContractSteps test)
    {
        var program = test.Run.Console;
        program.CreateGate();
        await test.Ok(new StartupProjectSet("QaTp"));
        program.MarkKnown();
        await test.Ok(new DebugStart());

        return new DebuggedProgram(test, program, await program.WaitReadyAsync());
    }

    /// <summary>Sets a tracepoint at a <c>QA:</c> marker.</summary>
    public Task SetTracepoint(string marker, string message, string group, string? filePath = null) =>
        _test.Ok(new TracepointSet(Source, _markers[marker], message, filePath: filePath, groupName: group));

    public long LineOf(string marker) => _markers[marker];

    /// <summary>How many visits the program has recorded since it started.</summary>
    public int CountVisits() => RecordFile.Read(_path).OfKind("visit").Count;

    public Task SendAsync(string command) => _program.SendAsync(command);

    /// <summary>The complete records written since the last call.</summary>
    public List<object?> ReadNew()
    {
        using var stream = SharedFile.Open(_path);
        stream.Position = _position;
        var bytes = new byte[stream.Length - _position];
        stream.ReadExactly(bytes);
        var length = Array.LastIndexOf(bytes, (byte)'\n') + 1;
        _position += length;

        return RecordFile.Parse(
            Encoding.UTF8.GetString(bytes, 0, length).Split('\n', StringSplitOptions.RemoveEmptyEntries));
    }

    /// <summary>Runs one command and measures from its first record to its last.</summary>
    public async Task<TimedBatch> RunAsync(string command)
    {
        ReadNew();
        await SendAsync(command);
        var limit = Stopwatch.StartNew();
        Stopwatch? batch = null;
        List<object?> records = [];

        while (true)
        {
            var written = ReadNew();
            records.AddRange(written);

            if (written.Any(record => record.Is("batch-begin")))
            {
                batch ??= Stopwatch.StartNew();
            }

            if (written.Any(record => record.Is("batch-end")))
            {
                return new TimedBatch(
                    records,
                    batch?.Elapsed.TotalSeconds ?? throw new StepFailedException("The batch has no beginning."));
            }

            if (limit.Elapsed > TimeSpan.FromMinutes(10))
            {
                throw new StepFailedException($"The batch did not end: {command}");
            }

            await Task.Delay(3);
        }
    }

    /// <summary>Lets the program end and waits for design mode.</summary>
    public async Task ExitAsync()
    {
        await SendAsync("exit");

        if (!await Wait.UntilAsync(() => _test.Client.InDesignModeAsync(), TimeSpan.FromSeconds(180)))
        {
            throw new StepFailedException("The program did not exit.");
        }
    }

    /// <summary>All records of a group, page by page, and the last page.</summary>
    public static async Task<(List<object?> Records, object? LastPage)> ReadGroupAsync(ContractSteps test, string group)
    {
        List<object?> records = [];
        var after = 0L;

        while (true)
        {
            var page = await test.Ok(new TracepointData(afterSequence: after, maxRecords: 500, groupName: group));
            records.AddRange(page.Items("records"));
            after = page.RequiredNumber("nextSequence");

            if (!page.IsTrue("hasMore"))
            {
                return (records, page);
            }
        }
    }

    /// <summary>
    /// As <see cref="ReadGroupAsync"/>, once the expected number of records arrived or 20 seconds passed.
    /// </summary>
    public static async Task<(List<object?> Records, object? LastPage)> ReadSettledAsync(
        ContractSteps test,
        string group,
        int expected)
    {
        var clock = Stopwatch.StartNew();

        while (true)
        {
            var read = await ReadGroupAsync(test, group);

            if (read.Records.Count >= expected || clock.Elapsed > TimeSpan.FromSeconds(20))
            {
                return read;
            }

            await Task.Delay(200);
        }
    }
}
