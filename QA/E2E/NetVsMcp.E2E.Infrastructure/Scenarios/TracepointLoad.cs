using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Scenarios.DebuggedProgram;

namespace NetVsMcp.E2E.Infrastructure.Scenarios;

/// <summary>
/// Many tracepoint hits. The functional cases fail for lost, repeated or silently cut records. The performance cases
/// judge the time of a hit and of a read; wrong records only make their measurement invalid.
/// </summary>
internal sealed class TracepointLoad(ContractSteps test)
{
    internal const string NoNativeVariant =
        "The native Visual Studio tracepoint was not measured: the former runner had no such variant either. The "
            + "overhead is relative to a run without any point.";

    private const string EvaluationError = "<EVALUATION ERROR>";

    /// <summary>What the extension writes in place of a value it could not evaluate.</summary>
    private const string ExtensionError = "<error: ";

    /// <summary>
    /// A message for one thread, one for four, and how many points write to one file. Four threads name each visit in
    /// the message.
    /// </summary>
    private sealed record Variant(string Name, string? Message, string? ThreadMessage = null, int PointsPerFile = 0);

    private static readonly Variant[] Variants =
    [
        new("no point", null),
        new("literal", "hit", "{i} {thread}"),
        new("7 primitives", SevenValues, "{i} {thread} {token} {generation} {count} {total} {idx}"),
        new("DateTimeOffset", "{whenOff}", "{Evaluated(i, thread)} {thread} {whenOff}"),
        new("side effect", "{count++}", "{i} {thread} {count++}"),
        new("one file", "{i}", "{i} {thread}", PointsPerFile: 1),
        new("shared file", "{i}", "{i} {thread}", PointsPerFile: 2),
    ];

    private readonly List<string> _problems = [];
    private readonly string _folder = Directory.CreateDirectory(test.Run.Evidence.PathOf("perf")).FullName;

    // --- S14-G05

    /// <summary>
    /// Dumps and removes one group while hits keep coming. The file holds exactly the records up to the reported one,
    /// and
    /// a second group keeps every hit.
    /// </summary>
    public async Task DumpDuringHits()
    {
        const int Visits = 1500;
        var other = test.Group + "-other";

        for (var attempt = 1; attempt <= 2; attempt++)
        {
            var program = await StartAsync(test);
            await program.SetTracepoint("tpLine", "{i}", test.Group);
            await program.SetTracepoint("tpLine2", "{i}", other);
            var batch = program.RunAsync($"run {Visits}");

            var started = await Wait.UntilAsync(
                () => program.CountVisits() >= 300,
                TimeSpan.FromSeconds(60),
                TimeSpan.FromMilliseconds(20));

            test.Check(started, "The program is hitting the points.");
            var path = Path.Combine(_folder, $"g05-{DateTime.UtcNow:HHmmssfff}.jsonl");
            var removed = await test.Ok(new TracepointRemove(groupName: test.Group, filePath: path));

            test.Check(program.CountVisits() < Visits, "The program was still running when the dump returned.");
            test.Check((await batch).Visits.Count == Visits, "The program made all its visits.");

            var (memory, _) = await ReadGroupAsync(test, test.Group);
            var (survivor, _) = await ReadSettledAsync(test, other, Visits);
            var text = await SharedFile.ReadAllTextAsync(path);
            test.Check(text.EndsWith('\n'), "The file ends in a complete line.");

            var dumped = text.Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(part =>
                    JsonValue.TryParse(part, out var row)
                        ? row.GetInteger("sequence")
                        : throw new StepFailedException("Not a record: " + part))
                .ToArray();

            var through = removed.GetInteger("throughSequence");

            test.Check(
                dumped.Length > 0 && dumped.SequenceEqual(memory
                    .Select(record => record.GetInteger("sequence"))
                    .Where(value => value <= through)),
                $"The file holds the {dumped.Length} records up to sequence {through}.");

            test.Check(
                Messages(memory).SequenceEqual(Numbers(memory.Count)),
                $"No hit before the removal is missing in {memory.Count} records.");

            test.Check(
                Messages(survivor).SequenceEqual(Numbers(Visits)),
                $"The other group has {survivor.Count} of {Visits} hits.");

            var groups = (Dictionary<string, object?>)(await test.Ok(new BreakpointGroupList()))!;

            test.Check(
                groups.ContainsKey(other) && !groups.ContainsKey(test.Group),
                "Only the points of the removed group are gone.");

            await program.ExitAsync();
            await test.Ok(new TracepointRemove(groupName: other));
            await test.Ok(new TracepointDataClear(all: true));
        }
    }

    // --- S14-I01 and S14-I04

    /// <summary>
    /// S14-I04: every kind of point on one and on four threads, once each. A block of lost records on four threads was
    /// seen in few of the rounds with 10,000 visits, so only the long form has a real chance to show it.
    /// </summary>
    public Task RecordEveryHit() => RunSettings.LongEnabled
        ? HitEveryPointAsync(oneThread: 10_000, fourThreads: 10_000, repeats: 1)
        : HitEveryPointAsync(oneThread: 100, fourThreads: 160, repeats: 1);

    /// <summary>
    /// S14-I01: the time a hit costs, from the same number of visits with and without a point, three times each.
    /// </summary>
    public async Task MeasureOverhead()
    {
        test.NotCovered(NoNativeVariant);

        test.Run.Evidence.Append(
            "perf/tracepoints.jsonl",
            new
            {
                @case = test.Id,
                variant = "native Visual Studio tracepoint",
                measured = false,
                reason = NoNativeVariant
            });

        await HitEveryPointAsync(oneThread: 10_000, fourThreads: 10_000, repeats: 3);
        test.Performance.Judge(test);
    }

    private async Task HitEveryPointAsync(int oneThread, int fourThreads, int repeats)
    {
        var program = await StartAsync(test);

        foreach (var threads in new[] { 1, 4 })
        {
            var visits = threads == 1 ? oneThread : fourThreads;
            var withoutPoint = 0.0;

            foreach (var variant in Variants)
            {
                var seconds = new List<double>();

                for (var repeat = 1; repeat <= repeats; repeat++)
                {
                    seconds.Add(await MeasureAsync(program, variant, threads, repeat, visits, withoutPoint));
                }

                if (variant.Message is null)
                {
                    withoutPoint = Median(seconds);
                }
                else
                {
                    var name = $"{variant.Name}, {threads} threads";
                    var median = Median(seconds);
                    var cost = (median - withoutPoint) * 1000 / visits;
                    test.Performance.Measure($"{name}: cost of a hit", cost, "ms", noise: 0.2);
                    test.Performance.Measure($"{name}: rate", visits / median, "hits/s");
                }
            }
        }

        await program.ExitAsync();

        test.Check(
            _problems.Count == 0,
            _problems.Count == 0 ? "No record was lost silently, repeated or wrong." : string.Join("; ", _problems));
    }

    private async Task<double> MeasureAsync(
        DebuggedProgram program,
        Variant variant,
        int threads,
        int repeat,
        int visits,
        double withoutPoint)
    {
        await test.Ok(new TracepointDataClear(all: true));
        var message = threads == 1 ? variant.Message : variant.ThreadMessage;

        var file = variant.PointsPerFile > 0
            ? Path.Combine(_folder, $"i01-{threads}-{variant.PointsPerFile}-{repeat}-{DateTime.UtcNow:HHmmssfff}.jsonl")
            : null;

        var points = threads == 1 && variant.PointsPerFile == 2 ? 2 : 1;

        if (message is not null)
        {
            await program.SetTracepoint(threads == 1 ? "tpLine" : "tpThreadLine", message, test.Group, file);

            if (points == 2)
            {
                await program.SetTracepoint("tpLine2", message, test.Group, file);
            }
        }

        var batch = await program.RunAsync(threads == 1 ? $"run {visits}" : $"threads 4 {visits / 4}");

        test.Check(
            batch.Visits.Count == visits,
            $"{variant.Name}, {threads} threads, round {repeat}: the program made {batch.Visits.Count} visits.");

        var row = new Dictionary<string, object?>
        {
            ["case"] = test.Id,
            ["variant"] = variant.Name,
            ["threads"] = threads, ["repeat"] = repeat, ["visits"] = visits, ["wallSeconds"] = Math.Round(
                batch.Seconds,
                3),
        };

        if (message is not null)
        {
            row["overheadPerHitMs"] = Math.Round((batch.Seconds - withoutPoint) * 1000 / visits, 4);
            await JudgeAsync(variant, threads, batch, visits * points, file, row);
            await test.Ok(new TracepointRemove(groupName: test.Group));
        }

        test.Run.Evidence.Append("perf/tracepoints.jsonl", row);

        return batch.Seconds;
    }

    private async Task JudgeAsync(
        Variant variant,
        int threads,
        TimedBatch batch,
        int expected,
        string? file,
        Dictionary<string, object?> row)
    {
        var name = $"{variant.Name}/{threads}";
        List<object?> records;
        object? page;

        if (file is null)
        {
            (records, page) = await ReadSettledAsync(test, test.Group, expected);
        }
        else
        {
            records = await ReadFileWhenStillAsync(file);
            page = await test.Ok(new TracepointData(maxRecords: 1, groupName: test.Group));
        }

        var messages = Messages(records);
        var errors = records.Count(record => record.Get("evaluationError") is not (null or false));
        var reported = page.Get("collectionError");

        (row["captured"], row["expected"], row["collectionError"], row["evaluationErrors"]) =
            (records.Count, expected, reported, errors);

        test.Performance.Count("tracepoint records", expected, records.Count);

        if (file is null)
        {
            var times = records
                .Select(record => DateTimeOffset.Parse(record.GetString("receivedAt")!, CultureInfo.InvariantCulture))
                .Order()
                .ToArray();

            row["hitIntervalMs"] =
                Quantiles(times.Zip(times.Skip(1), (first, second) => (second - first).TotalMilliseconds));
        }

        if (threads == 1)
        {
            JudgeOneThread(variant, name, batch, messages, expected, reported);
        }
        else
        {
            JudgeSeveralThreads(variant, name, batch, messages, errors, row);
        }
    }

    private void JudgeOneThread(
        Variant variant,
        string name,
        TimedBatch batch,
        IReadOnlyList<string> messages,
        int expected,
        object? reported)
    {
        if (messages.Count != expected && reported is null)
        {
            _problems.Add($"{name}: {messages.Count} of {expected} records, no error reported");
        }

        if (variant.Name == "7 primitives"
            && !messages.Select(text => text.Split(' ')[0]).SequenceEqual(
                batch.Visits.Select(visit => $"{visit.GetInteger("i")}")))
        {
            _problems.Add($"{name}: values differ from the program's");
        }
    }

    /// <summary>
    /// On four threads Visual Studio alone skips some hits and evaluates some late (see LateValues). What it evaluated
    /// has to be recorded exactly once.
    /// </summary>
    private void JudgeSeveralThreads(
        Variant variant,
        string name,
        TimedBatch batch,
        IReadOnlyList<string> messages,
        int errors,
        Dictionary<string, object?> row)
    {
        static string FirstTwo(string message) =>
            string.Join(' ', message.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2)).Replace("\"", "");

        var named = messages
            .Where(text => !text.Contains(EvaluationError) && !text.Contains(ExtensionError))
            .Select(FirstTwo)
            .Order(StringComparer.Ordinal)
            .ToArray();

        var distinct = messages.Select(FirstTwo).ToHashSet();

        var visits = batch.Visits
            .Select(visit => $"{visit.GetInteger("i")} {visit.GetString("thread")}")
            .ToArray();

        var lost = visits.Where(visit => !distinct.Contains(visit)).ToArray();

        var (late, missing, repeated) = LateValues(visits, named);
        row["lost"] = lost.Length;
        (row["late"], row["missing"], row["repeated"]) = (late, missing, repeated);
        row["firstLost"] = lost.Take(50);

        var countsEvaluations = variant.Name == "DateTimeOffset";

        if (countsEvaluations)
        {
            var evaluated = batch.Records.OfKind("evaluated")
                .Select(record => record.GetString("value")!)
                .Order(StringComparer.Ordinal)
                .ToArray();

            row["evaluatedByVisualStudio"] = evaluated.Length;

            if (!named.SequenceEqual(evaluated) || messages.Count != named.Length + errors)
            {
                _problems.Add($"{name}: {named.Length} records for {evaluated.Length} evaluations, {errors} errors");
            }
        }
        else
        {
            if (repeated > 0)
            {
                _problems.Add($"{name}: {repeated} repeated records");
            }

            if (WithoutValues(messages) is { } failed)
            {
                _problems.Add($"{name}: {failed}");
            }
        }

        if (MissesTooMany(missing, batch.Visits.Count, countsEvaluations))
        {
            _problems.Add($"{name}: {missing} of {batch.Visits.Count} hits are missing, more than Visual Studio "
                + "alone skips");
        }
    }

    /// <summary>
    /// Visual Studio alone skips the first hits of some threads, up to 3 in a small round. Where the program counts the
    /// evaluations, that count shows a lost record, and this limit only finds a point that hardly works. Elsewhere it
    /// has to be strict.
    /// </summary>
    internal static bool MissesTooMany(int missing, int visits, bool countsEvaluations) =>
        missing > (countsEvaluations ? visits / 10 : Math.Max(2, visits / 100));

    // --- S14-I02 and S14-I05

    /// <summary>S14-I05: no reader and no dump misses, repeats or cuts a record while hits keep coming.</summary>
    public Task ReadDuringHits() => SweepAsync(everything: RunSettings.LongEnabled);

    /// <summary>S14-I02: the time of hits and of reads for every message size.</summary>
    public async Task SweepSizesAndRates()
    {
        await SweepAsync(everything: true);
        test.Performance.Judge(test);
    }

    /// <summary>
    /// Message sizes and rates while three clients read, and another client sets, dumps and clears a second group all
    /// the time.
    /// </summary>
    private async Task SweepAsync(bool everything)
    {
        var visits = everything ? 2000 : 100;

        (string Name, string Message, int Visits, bool OnThreads)[] sizes =
        [
            ("literal", "hit", visits, true),
            ("1 value", "{i}", visits, true),
            // The other values exist only on the main thread's line.
            ("7 values", SevenValues, visits, false),
            ("20 values", TwentyValues, everything ? visits : 50, false),
            ("1 KiB", new string('k', 1021) + "{i}", visits, true),
            ("64 KiB", "{big64k}", everything ? 300 : 30, false),
        ];

        var program = await StartAsync(test);

        test.Client.Connection.RecordReplies = false;

        try
        {
            foreach (var size in sizes)
            {
                await SweepAsync(program, size.Name, size.Message, size.Visits, threads: 1);

                if (size.OnThreads)
                {
                    await SweepAsync(program, size.Name, size.Message, size.Visits, threads: 4);
                }
            }
        }
        finally
        {
            test.Client.Connection.RecordReplies = true;
        }

        // Four threads at full speed into a file: it is complete, or the reply says that it is not.
        var file = Path.Combine(_folder, $"i02-file-{DateTime.UtcNow:HHmmssfff}.jsonl");
        await program.SetTracepoint("tpThreadLine", "{i} {thread}", test.Group, file);
        var batch = await program.RunAsync($"threads 4 {(everything ? 5000 : 100)}");

        await program.ExitAsync();
        var lines = Messages(await ReadFileWhenStillAsync(file));
        var written = lines.Count;
        test.Performance.Count("lines of the file", batch.Visits.Count, written);

        test.Performance.Measure(
            "file, 4 threads: time per hit",
            batch.Seconds * 1000 / batch.Visits.Count,
            "ms",
            noise: 1);

        var (late, _, repeated) = LateValues(
            batch.Visits.Select(visit => $"{visit.GetInteger("i")} {visit.GetString("thread")}"),
            lines
                .Where(line => !line.Contains(ExtensionError))
                .Select(line => line.Replace("\"", "")));

        var error = (await test.Ok(new TracepointData(maxRecords: 1, groupName: test.Group))).Get("collectionError");

        test.Run.Evidence.Append(
            "perf/tracepoints.jsonl",
            new
            {
                @case = test.Id,
                size = "file, 4 threads",
                visits = batch.Visits.Count,
                captured = written,
                late,
                repeated,
                hitsPerSecond = batch.Visits.Count / batch.Seconds,
                collectionError = error
            });

        if (repeated > 0)
        {
            _problems.Add($"file: {repeated} repeated lines");
        }

        if (WithoutValues(lines) is { } failed)
        {
            _problems.Add($"file: {failed}");
        }

        if (!IsComplete(written, batch.Visits.Count, MissedStops(batch.Visits)) && error is null)
        {
            _problems.Add($"file: {written} of {batch.Visits.Count} lines, no error reported");
        }

        test.Check(
            _problems.Count == 0,
            _problems.Count == 0 ? "No record was lost silently or changed." : string.Join("; ", _problems));
    }

    private async Task SweepAsync(DebuggedProgram program, string name, string message, int visits, int threads)
    {
        var problems = new System.Collections.Concurrent.ConcurrentQueue<string>();

        await test.Ok(new TracepointDataClear(all: true));
        await program.SetTracepoint(threads == 1 ? "tpLine" : "tpThreadLine", message, test.Group);
        using var done = new CancellationTokenSource();

        var readers = new[] { 1, 100, 500 }
            .Select(size => (Size: size, Reads: ReadWhileRunningAsync(size, problems, done.Token)))
            .ToArray();

        var dumps = threads == 1 ? DumpWhileRunningAsync(program, name, problems, done.Token) : Task.FromResult((0, 0));
        TimedBatch batch;

        try
        {
            batch = await program.RunAsync(threads == 1 ? $"run {visits}" : $"threads 4 {visits / 4}");
        }
        finally
        {
            await Task.Delay(TimeSpan.FromSeconds(1));
            await done.CancelAsync();
            await Task.WhenAll([.. readers.Select(reader => (Task)reader.Reads), dumps]);
        }

        var (records, page) = await ReadSettledAsync(test, test.Group, batch.Visits.Count);
        var messages = Messages(records);
        var error = page.Get("collectionError");
        var missed = threads == 1 ? 0 : MissedStops(batch.Visits);

        if (!IsComplete(records.Count, batch.Visits.Count, missed) && error is null)
        {
            problems.Enqueue($"{records.Count} of {batch.Visits.Count} captured, no error reported");
        }

        if (WithoutValues(messages) is { } failed)
        {
            problems.Enqueue(failed);
        }

        var numbers = batch.Visits.Select(visit => $"{visit.GetInteger("i")}");

        if (name == "1 value" && threads == 1 && !messages.SequenceEqual(numbers))
        {
            problems.Enqueue("values differ from the program's");
        }

        if (name == "1 KiB"
            && threads == 1
            && !messages.SequenceEqual(numbers.Select(index => new string('k', 1021) + index)))
        {
            problems.Enqueue("1 KiB messages differ");
        }

        // 64 KiB of text and its two quotes.
        if (name == "64 KiB" && messages.Any(text => text.Length != 65_538))
        {
            problems.Enqueue("a 64 KiB message has another length");
        }

        foreach (var (size, reads) in readers.Where(reader => reader.Size != 1))
        {
            if ((await reads).Records != records.Count)
            {
                problems.Enqueue($"the reader with pages of {size} saw {(await reads).Records} of {records.Count}");
            }
        }

        var measured = $"{name}, {threads} threads";
        test.Performance.Count("tracepoint records", batch.Visits.Count, records.Count);

        test.Performance.Measure(
            $"{measured}: time per hit",
            batch.Seconds * 1000 / batch.Visits.Count,
            "ms",
            noise: 1);

        test.Performance.Measure($"{measured}: rate", batch.Visits.Count / batch.Seconds, "hits/s");

        foreach (var (size, reads) in readers)
        {
            test.Performance.Measure(
                $"{measured}: read of {size}, p95",
                Percentile((await reads).Milliseconds, 0.95),
                "ms",
                noise: 20);
        }

        test.Run.Evidence.Append("perf/tracepoints.jsonl", new
        {
            @case = test.Id,
            size = name,
            threads,
            visits = batch.Visits.Count,
            captured = records.Count,
            missedStops = missed, hitsPerSecond = batch.Visits.Count / batch.Seconds, collectionError = error,
            readers = readers.Select(reader =>
                new
                {
                    pageSize = reader.Size,
                    records = reader.Reads.Result.Records,
                    milliseconds = Quantiles(reader.Reads.Result.Milliseconds)
                }),
            dumps = (await dumps).Item1, dumpedRecords = (await dumps).Item2,
        });

        _problems.AddRange(problems.Select(problem => $"{name}/{threads}: {problem}"));
        await test.Ok(new TracepointRemove(groupName: test.Group));
    }

    /// <summary>
    /// Follows the group during a batch. The reader with pages of one only samples; the others have to catch up.
    /// </summary>
    private async Task<(int Records, List<double> Milliseconds)> ReadWhileRunningAsync(
        int size,
        System.Collections.Concurrent.ConcurrentQueue<string> problems,
        CancellationToken done)
    {
        await Task.Yield();
        List<long> sequences = [];
        List<double> milliseconds = [];
        var after = 0L;

        while (true)
        {
            var last = done.IsCancellationRequested;

            var reply = await test.Client.CallAsync(
                new TracepointData(afterSequence: after, maxRecords: size, groupName: test.Group),
                client: $"e2e-reader-{size}");

            if (!reply.Succeeded)
            {
                problems.Enqueue($"reader {size}: {reply.Short()}");
                break;
            }

            milliseconds.Add(reply.Milliseconds);
            sequences.AddRange(reply.Value.Items("records").Select(record => record.GetInteger("sequence") ?? -1));
            after = reply.Value.RequiredNumber("nextSequence");

            if (last && (size == 1 || !reply.Value.IsTrue("hasMore")))
            {
                break;
            }
        }

        if (sequences.Zip(sequences.Skip(1)).Any(pair => pair.First >= pair.Second))
        {
            problems.Enqueue($"reader {size}: repeated or unordered records");
        }

        return (sequences.Count, milliseconds);
    }

    private async Task<(int Dumps, int Records)> DumpWhileRunningAsync(
        DebuggedProgram program,
        string name,
        System.Collections.Concurrent.ConcurrentQueue<string> problems,
        CancellationToken done)
    {
        const string Client = "e2e-dumper";
        var group = test.Group + "-other";

        var (dumps, records) = (0, 0);

        while (!done.IsCancellationRequested)
        {
            var path = Path.Combine(_folder, $"i02-{name.Replace(" ", "")}-{DateTime.UtcNow:HHmmssfff}.jsonl");

            var replies = new List<ToolReply> { await test.Client.CallAsync(
                new TracepointSet(program.Source, program.LineOf("tpLine2"), "{i}", groupName: group),
                client: Client) };

            await Task.Delay(300, CancellationToken.None);

            replies.Add(
                await test.Client.CallAsync(new TracepointRemove(groupName: group, filePath: path), client: Client));

            if (File.Exists(path))
            {
                var lines = SharedFile.ReadAllLines(path);

                if (lines.Any(line => !JsonValue.TryParse(line, out _)))
                {
                    problems.Enqueue($"a line of {path} is not a record");
                }

                records += lines.Length;
                dumps++;
            }

            replies.Add(await test.Client.CallAsync(new TracepointDataClear(groupName: group), client: Client));

            if (replies.FirstOrDefault(reply => !reply.Succeeded) is { } failed)
            {
                problems.Enqueue("dumper: " + failed.Short());
                break;
            }
        }

        return (dumps, records);
    }

    /// <summary>Every visit has a record, or exactly the ones the debugger never saw are missing.</summary>
    internal static bool IsComplete(
        int records,
        int visits,
        int missedStops) => records == visits || records + missedStops == visits;

    /// <summary>
    /// Compares the visits "number thread", in order, with the recorded ones. When a thread runs on before Visual
    /// Studio
    /// evaluates its hits, each of these hits shows the value the thread has by then: N visits are missing and the next
    /// one is
    /// there up to N times more. Visual Studio does this without NetVsMcp too (288 in a row of 10,000 visits), so such
    /// hits are late, not lost. Everything else is missing or repeated.
    /// </summary>
    internal static (int Late, int Missing, int Repeated) LateValues(
        IEnumerable<string> visits,
        IEnumerable<string> recorded)
    {
        var counts = recorded.CountBy(text => text).ToDictionary();

        var (late, missing, repeated) = (0, 0, 0);

        foreach (var thread in visits.GroupBy(text => text.Split(' ')[1]))
        {
            var gap = 0;

            foreach (var visit in thread)
            {
                if (!counts.Remove(visit, out var count))
                {
                    gap++;
                    continue;
                }

                var explained = Math.Min(gap, count - 1);

                (late, missing, repeated, gap) =
                    (late + explained, missing + gap - explained, repeated + count - 1 - explained, 0);
            }

            missing += gap;
        }

        // Records of visits the program never made.
        return (late, missing, repeated + counts.Values.Sum());
    }

    /// <summary>
    /// Visits a thread ran straight through while other threads were still stopping. The debugger never saw these, with
    /// native tracepoints either, so they are not lost records.
    /// </summary>
    internal static int MissedStops(List<object?> visits)
    {
        var threads = visits.Select(visit => visit.GetInteger("osTid")).ToArray();

        var lastVisit = threads
            .Select((thread, i) => (t: thread, i))
            .GroupBy(entry => entry.t)
            .Select(group => (Thread: group.Key, Last: group.Max(entry => entry.i)))
            .ToArray();

        var (missed, start) = (0, 0);

        for (var end = 1; end <= threads.Length; end++)
        {
            if (end < threads.Length && threads[end] == threads[start])
            {
                continue;
            }

            if (end - start >= 5 && lastVisit.Any(line => line.Thread != threads[start] && line.Last > end))
            {
                missed += end - start - 1;
            }

            start = end;
        }

        return missed;
    }

    // --- S14-I03

    /// <summary>
    /// Four hours of finite batches, each counted, removed and cleared. What Visual Studio holds after a cleanup may
    /// not
    /// grow by more than 20% and 64 MiB of private memory, or 20% and 50 handles.
    /// </summary>
    public async Task GrowsWithinBounds()
    {
        const int FullMinutes = 240;

        var minutes = int.TryParse(Environment.GetEnvironmentVariable(RunSettings.SoakMinutesVariable), out var set)
            ? set
            : FullMinutes;

        using var process = Process.GetProcessById(test.Run.Main.Identity.Id);
        using var done = new CancellationTokenSource();

        var sampling = Task.Run(async () =>
        {
            while (!done.IsCancellationRequested)
            {
                TakeSample(process, "running");
                await Task.Delay(TimeSpan.FromSeconds(1));
            }
        });

        List<ResourceSample> clean;

        test.Client.Connection.RecordReplies = false;

        try
        {
            clean = await RepeatBatchesAsync(process, TimeSpan.FromMinutes(minutes));
        }
        finally
        {
            test.Client.Connection.RecordReplies = true;
            await done.CancelAsync();
            await sampling;
        }

        CheckGrowth(clean);

        if (minutes < FullMinutes)
        {
            throw new BlockedException(
                $"A trial of {minutes} minutes with {clean.Count} correct batches. The case needs {FullMinutes}.");
        }
    }

    private sealed record ResourceSample(long Memory, long Handles);

    private ResourceSample TakeSample(Process process, string phase)
    {
        process.Refresh();
        var sample = new ResourceSample(process.PrivateMemorySize64, process.HandleCount);

        test.Run.Evidence.Append(
            "perf/i03-resources.jsonl",
            new
            {
                utc = DateTime.UtcNow.ToString("O"),
                phase,
                privateBytes = sample.Memory,
                handles = sample.Handles,
            });

        return sample;
    }

    /// <summary>
    /// Collects batch after batch, in memory and in a file by turns. Returns a sample after each cleanup.
    /// </summary>
    private async Task<List<ResourceSample>> RepeatBatchesAsync(Process process, TimeSpan duration)
    {
        const int Visits = 2000;

        var clean = new List<ResourceSample>();
        var program = await StartAsync(test);

        // One file for all batches: the product keeps it open, and appends, until debugging ends.
        var path = Path.Combine(_folder, "i03.jsonl");
        var end = 0L;
        var clock = Stopwatch.StartNew();

        for (var number = 0; clock.Elapsed < duration; number++)
        {
            var file = number % 2 == 1 ? path : null;
            await program.SetTracepoint("tpLine", "{i}", test.Group, file);
            var batch = await program.RunAsync($"run {Visits}");

            var records = file is null
                ? (await ReadSettledAsync(test, test.Group, Visits)).Records
                : await ReadFileWhenStillAsync(file, end);

            if (file is not null)
            {
                end = new FileInfo(file).Length;
            }

            var expected = batch.Visits.Select(visit => $"{visit.GetInteger("i")}");

            if (batch.Visits.Count != Visits || !Messages(records).SequenceEqual(expected))
            {
                throw new StepFailedException(
                    $"Batch {number}: {records.Count} records for {batch.Visits.Count} visits, or other values.");
            }

            test.Performance.Count("tracepoint records", Visits, records.Count);
            await test.Ok(new TracepointRemove(groupName: test.Group));
            await test.Ok(new TracepointDataClear(all: true));
            clean.Add(TakeSample(process, "clean"));
        }

        await program.ExitAsync();

        return clean;
    }

    /// <summary>The first tenth is warm-up. The median of the next tenth is compared with that of the last.</summary>
    private void CheckGrowth(List<ResourceSample> clean)
    {
        var tenth = clean.Count / 10;
        test.Check(tenth >= 3, $"{clean.Count} batches are enough to compare.");

        var first = clean.Skip(tenth).Take(tenth).ToArray();
        var last = clean.TakeLast(tenth).ToArray();

        Compare("private memory", sample => sample.Memory, 64 * 1024 * 1024, "bytes");
        Compare("handles", sample => sample.Handles, 50, "handles");

        void Compare(string what, Func<ResourceSample, double> read, double allowed, string unit)
        {
            var (from, to) = (Median(first.Select(read)), Median(last.Select(read)));
            test.Performance.Measure($"{what} at the start", from, unit);
            test.Performance.Measure($"{what} at the end", to, unit);
            test.Limit(to - from <= allowed || to - from <= from * 0.2, $"The {what} went from {from:0} to {to:0}.");
        }
    }

    // --- helpers

    /// <summary>
    /// Records that hold an error of the extension in place of values that exist on the line, or null when there are
    /// none.
    /// </summary>
    internal static string? WithoutValues(IReadOnlyCollection<string> messages) =>
        messages
            .Where(message => message.Contains(ExtensionError))
            .ToArray() is { Length: > 0 } failed
            ? $"{failed.Length} of {messages.Count} records hold an evaluation error: {failed[0]}"
            : null;

    private static List<string> Messages(List<object?> records) =>
        [.. records.Select(record => record.GetString("message") ?? "")];

    private static IEnumerable<string> Numbers(int count) => Enumerable.Range(0, count).Select(i => $"{i}");

    /// <summary>The file is written on a thread of its own: read it once it stopped growing.</summary>
    private static async Task<List<object?>> ReadFileWhenStillAsync(string path, long from = 0)
    {
        var length = -1L;

        await Wait.UntilAsync(() =>
        {
            var before = length;

            length = File.Exists(path) ? new FileInfo(path).Length : 0;

            return length == before;
        }, TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(1.5));

        return RecordFile.Parse(
            (await SharedFile.ReadAllTextAsync(path, from)).Split('\n', StringSplitOptions.RemoveEmptyEntries));
    }

    internal static double Median(IEnumerable<double> values)
    {
        var sorted = values.Order().ToArray();

        return (sorted[(sorted.Length - 1) / 2] + sorted[sorted.Length / 2]) / 2;
    }

    internal static double Percentile(IEnumerable<double> values, double part)
    {
        var sorted = values.Order().ToArray();

        return sorted.Length == 0 ? 0 : sorted[Math.Min(sorted.Length - 1, (int)(sorted.Length * part))];
    }

    internal static object? Quantiles(IEnumerable<double> values)
    {
        var sorted = values.Order().ToArray();
        double At(double part) => Math.Round(sorted[Math.Min(sorted.Length - 1, (int)(sorted.Length * part))], 3);

        return sorted.Length == 0
            ? null
            : new { n = sorted.Length, p50 = At(.5), p95 = At(.95), p99 = At(.99), max = Math.Round(sorted[^1], 3) };
    }
}
