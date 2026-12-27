namespace NetVsMcp.E2E.Infrastructure.Steps;

/// <summary>
/// Compares collected tracepoint records with what the program itself recorded: its visits, tokens, threads and
/// counters.
/// </summary>
internal sealed class TraceSteps(TestCase test)
{
    private const string When = "12/31/2026 11:59:58 PM";
    private const string WhenOff = When + " +03:00";

    // --- the two sides

    private List<object?> Records(int read = -1) => At(test.TraceReads, read).Items("records");

    private List<string?> Messages(int read = -1) => [.. Records(read).Select(record => record.GetString("message"))];

    private List<Visit> Visits(
        int batch = -1,
        string kind = "visit") => [.. At(test.Batches, batch).Records.OfKind(kind).Select(Visit.Read)];

    private Batch LastBatch => At(test.Batches, -1);

    private static T At<T>(List<T> list, int index) => list[index < 0 ? list.Count + index : index];

    private static string Quoted(string text) => $"\"{text}\"";

    private sealed record Visit(long I, string Token, long ThreadId)
    {
        public static Visit Read(object? record) =>
            new(record.GetInteger("i") ?? -1, record.GetString("token") ?? "", record.GetInteger("osTid") ?? -1);
    }

    // --- one record per visit

    /// <summary>One record per visit, in order, with the message the template gives for that visit.</summary>
    public Task<Observation> OnePerVisit(string template = "{i}", int batch = -1) =>
        Same(
            Messages(),
            Visits(batch).Select(visit => template.Replace("{i}", $"{visit.I}").Replace("{token}", visit.Token)));

    /// <summary>Records of every batch, in order.</summary>
    public Task<Observation> EveryBatch(params string[] templates) =>
        Same(
            Messages(),
            test.Batches.SelectMany((_, index) => Visits(index).Select(visit => Fill(templates[index], visit))));

    public Task<Observation> EveryVisitTwice(int batch) =>
        Same(Messages(), Visits(batch).SelectMany(visit => new[] { $"{visit.I}", $"{visit.I}" }));

    public Task<Observation> OnlyVisits(Func<long, bool> hit) =>
        Same(Messages(), Visits()
            .Where(visit => hit(visit.I))
            .Select(visit => $"{visit.I}"));

    /// <summary>The first batch hit one point, the second batch both.</summary>
    public Task<Observation> SecondPointJoinsInSecondBatch() =>
        Same(Messages().Take(30), Visits(0)
            .Select(visit => $"i={visit.I}")
            .Concat(Visits(1).SelectMany(visit => new[] { $"i={visit.I}", $"j={visit.I}" })));

    /// <summary>A group is found in any letter case, and a different name finds nothing.</summary>
    public Task<Observation> GroupNamesIgnoreCase()
    {
        var expected = Visits().Select(visit => $"{visit.I}").ToList();

        return Holds(
            test.TraceReads.Count >= 3
                && Messages(-3).SequenceEqual(expected)
                && Messages(-2).SequenceEqual(expected)
                && Messages(-1).Count == 0,
            new { mixed = Messages(-3), upper = Messages(-2), suffixed = Messages(-1) });
    }

    // --- values

    /// <summary>
    /// Visual Studio has no escape for braces: the unterminated one is reported inline, once per visit.
    /// </summary>
    public Task<Observation> UnterminatedBraceIsReported() =>
        Holds(
            Messages().Count == Visits().Count && Messages().All(message => message?.Contains("Unterminated") == true),
            Messages());

    public Task<Observation> PseudoVariables()
    {
        // The main thread has no name, so $TNAME is empty or left out.
        var got =
            Messages().Select(message =>
                message is null ? null : new Regex(@" (\S*) QaTp").Replace(message, "  QaTp", 1));

        return Same(
            got,
            Visits().Select(visit =>
                $"QaTp.Program.Visit(i, token) {visit.ThreadId} {test.ProcessId}  QaTp.Program.Batch(threads, n)"));
    }

    public Task<Observation> PrimitiveValues()
    {
        string[] colors = ["Red", "Green", "Blue"];

        return Same(
            Messages(),
            Visits().Select(visit =>
                $"255 {visit.I}.5 {(visit.I % 2 == 0 ? "true" : "false")} 1046 'Ж' "
                    + $"{colors[visit.I % 3]} null {visit.I + 1} 2 \"prop-value\""));
    }

    public Task<Observation> ObjectValues() =>
        Same(Messages(), Visits().Select(_ => $"{{QaTp.Plain}} {{Custom<8>}} Disp X=9 {{{When}}} {{{WhenOff}}}"));

    public Task<Observation> ErrorsHaveNoSideEffects()
    {
        var grown = new[] { "count", "total", "idx", "getterCalls", "methodCalls", "mutCalls" }
            .Where(check => LastBatch.Growth(check) != 0)
            .ToArray();

        return Holds(
            Messages().Count == Visits().Count
                && Messages().Count > 0
                && Messages().All(message => message?.Contains("CS0103") == true)
                && grown.Length == 0,
            new { messages = Messages(), grown });
    }

    public Task<Observation> LongTextIsCompleteOrMarked()
    {
        var full = new string('x', 65536);

        var wrong =
            Messages().Count(message =>
                message?.Trim('"') != full && message?.Contains("truncat", StringComparison.OrdinalIgnoreCase) != true);

        return Holds(
            Messages().Count == Visits().Count && Messages().Count > 0 && wrong == 0,
            new { records = Messages().Count, visits = Visits().Count, wrong });
    }

    public Task<Observation> FormattedAsNative() => Same(Messages(), Visits().Select(visit =>
        $"{visit.I}.5 {{{When}}} <error: {test.Run.Settings.UnknownName("missing")}>"));

    public Task<Observation> FullDates() => Same(Messages(), Visits().Select(_ => $"{{{WhenOff}}}"));

    /// <summary>The value has a different type at every visit, yet is always complete.</summary>
    public Task<Observation> ValueOfChangingType() =>
        Same(Messages(), Visits().Select(visit => "value=" + (visit.I % 5) switch
        {
            0 => "null",
            1 => $"{visit.I}",
            2 => $"{{{WhenOff}}}",
            3 => "{Custom<8>}",
            _ => $"\"text{visit.I}\"",
        }));

    // --- side effects run exactly once per hit

    public Task<Observation> IncrementsRunOnce() =>
        SameAndGrown(
            Visits().Select((_, index) => $"{2 * index} {2 * index + 2} {2 * index + 2}"),
            ("count", 20),
            ("total", 20));

    public Task<Observation> IndexerRunsOnce() => SameAndGrown(Visits().Select(_ => "{QaTp.Plain}"), ("idx", 10));

    public Task<Observation> TwoPointsShareOneCounter() =>
        SameAndGrown(
            Visits().SelectMany((_, index) => new[] { $"{2 * index} {{{WhenOff}}}", $"{{{WhenOff}}} {2 * index + 1}" }),
            ("count", 20));

    public Task<Observation> MutationRunsOnce() =>
        Holds(
            Messages().Count > 0
                && Messages().All(message => Regex.IsMatch(message ?? "", @"\A\{Mut#\d+\}\z"))
                && LastBatch.Growth("mutCalls") == Visits().Count,
            new { messages = Messages(), mutCalls = LastBatch.Growth("mutCalls") });

    public Task<Observation> StringIsRealFromFirstHit() =>
        SameAndGrown(
            Visits().SelectMany((_, index) => new[] { $"s=\"{WhenOff}\"", $"{index} \"{WhenOff}\"" }),
            ("count", 10));

    public Task<Observation> FirstHitIsNoError() => Same(Messages(), Visits().Select(_ => $"s=\"{WhenOff}\""));

    public Task<Observation> CounterRoseTwicePerVisit() =>
        Holds(
            LastBatch.Growth("count") == 20 && Messages().Count == 20,
            new { count = LastBatch.Growth("count"), records = Messages().Count });

    public Task<Observation> EditedMessageAppliesToSecondBatch() => Same(Messages(), Visits(0)
        .Select(_ => $"{{{WhenOff}}}")
        .Concat(Visits(1).Select(visit => $"{visit.I}")));

    // --- threads and order

    /// <summary>Each thread's records carry that thread's ID, and no token is lost or repeated.</summary>
    public Task<Observation> ThreadsKeepTheirRecords()
    {
        var threads = Visits(kind: "thread-visit").ToDictionary(visit => visit.Token, visit => visit.ThreadId);

        var got = Records()
            .Select(record => (
                Token: Regex.Match(record.GetString("message") ?? "", "\"([^\"]+)\"$").Groups[1].Value,
                Thread: record.GetInteger("threadId")))
            .ToList();

        var wrong = got
            .Where(entry => !threads.TryGetValue(entry.Token, out var thread) || thread != entry.Thread)
            .ToList();

        return Holds(
            got.Count == threads.Count && got.Count > 0 && got
                .Select(entry => entry.Token)
                .ToHashSet()
                .SetEquals(threads.Keys) && wrong.Count == 0
                && Messages().All(message => message?.StartsWith("{" + WhenOff, StringComparison.Ordinal) == true),
            new
                {
                    records = got.Count,
                    visits = threads.Count,
                    wrong = wrong.Count
                });
    }

    public Task<Observation> NoForeignOutput() => Messages().Any(message => message?.Contains("qa-noise") == true)
        ? Holds(false, Messages())
        : Same(Messages(), Visits().Select(visit => $"{{{WhenOff}}} {Quoted(visit.Token)}"));

    /// <summary>The program wrote at least this many unrelated debug lines per visit while the batch ran.</summary>
    public Task<Observation> OutputWasFlooded(int linesPerVisit)
    {
        var lines = LastBatch.Growth("floodLines");
        var visits = Visits().Count;

        return Holds(visits > 0 && lines >= linesPerVisit * visits, new { lines, visits });
    }

    /// <summary>
    /// The lines take different routes, so their records interleave. Each line on its own is complete and in order.
    /// </summary>
    public Task<Observation> BothLinesAreComplete()
    {
        var records = Enumerable.Range(0, test.TraceReads.Count).SelectMany(Records);

        var lines = records
            .GroupBy(
                record => Regex.Replace(record.GetString("location") ?? "", @":[^:]*\z", ""),
                record => record.GetString("message"))
            .Select(group => group.ToList())
            .OrderBy(items => items[0]?.Contains('{') == true ? 0 : 1)
            .ToList();

        return Holds(
            lines.Count == 2
                && lines[0].SequenceEqual(Visits().Select(visit => $"{Quoted(visit.Token)} {{{WhenOff}}}"))
                && lines[1].SequenceEqual(Visits().Select(visit => $"{Quoted(visit.Token)} {visit.I}")),
            new { lines = lines.Select(line =>
                new { count = line.Count, first = line.FirstOrDefault(), last = line.LastOrDefault() }) });
    }

    /// <summary>Two points left to Visual Studio: both texts of every visit, in order, each at one line only.</summary>
    public Task<Observation> HandedOffPointsKeepTheirText() =>
        TextStaysAtItsLine() == 2
            ? Same(
                Messages(),
                Visits().SelectMany(visit => new[] { "first", "second" }
                    .Select(name => $"{name} {Quoted(visit.Token)} {{{WhenOff}}}")))
            : Holds(false, Messages());

    /// <summary>The outer point has its own text at every visit, whether or not the inner one was hit.</summary>
    public Task<Observation> CalledPointKeepsItsText()
    {
        // The number is Visual Studio's: with a point inside the method it repeats an old one.
        var outer = Messages()
            .Where(message => message?.StartsWith("outer", StringComparison.Ordinal) == true)
            .Select(message => Regex.Replace(message!, @" \d+\z", ""));

        var others = Messages().Count(message => !Regex.IsMatch(message ?? "", @"\A(outer|inner) "));

        return others == 0 && TextStaysAtItsLine() is (1 or 2)
            ? Same(outer, Visits().Select(visit => $"outer {Quoted(visit.Token)}"))
            : Holds(false, Messages());
    }

    /// <summary>How many pairs of line and first word there are: one per point when no text is misplaced.</summary>
    private int TextStaysAtItsLine() => Records()
        .Select(record => (record.GetString("location"), record.GetString("message")?.Split(' ')[0]))
        .Distinct()
        .Count();

    /// <summary>The dependent point collected only once its prerequisite was hit in the first five visits.</summary>
    public Task<Observation> OnlyAfterPrerequisite() =>
        Same(Messages(), test.Program.Records(test.ProcessId).OfKind("visit")
            .Take(5)
            .Select(Visit.Read)
            .Where(visit => visit.I is 3 or 4)
            .Select(visit => $"dep {visit.I}"));

    // --- reading back

    public Task<Observation> SelectorsAgree()
    {
        if (test.TraceReads.Count < 3)
        {
            return Holds(false, new { reads = test.TraceReads.Count });
        }

        List<(long?, string?)> Read(int read) =>
            [.. Records(read).Select(record => (record.GetInteger("sequence"), record.GetString("message")))];

        return Read(1).SequenceEqual(Read(0)) && Read(2).SequenceEqual(Read(0))
            ? Same(Messages(0), Visits().Select(visit => $"{visit.I}"))
            : Holds(false, new { first = Read(0).Count, second = Read(1).Count, third = Read(2).Count });
    }

    /// <summary>All pages together hold every visit once, and the page after the first starts at record 501.</summary>
    public Task<Observation> PagesAreComplete()
    {
        if (test.TraceReads.Count < 3)
        {
            return Holds(false, new { reads = test.TraceReads.Count });
        }

        var expected = Visits().Select(visit => $"{visit.I}").ToList();
        var sequences = Records(0).Values("sequence");

        return expected.Count > 500
            && sequences.Distinct().Count() == sequences.Count
            && Messages(2).SequenceEqual(expected.Skip(500))
            ? Same(Messages(0), expected)
            : Holds(
                false,
                new
                {
                    visits = expected.Count,
                    sequences = sequences.Distinct().Count(),
                    afterFirstPage = Messages(2).Count
                });
    }

    public Task<Observation> ReadingAgainChangesNothing() =>
        test.TraceReads.Count >= 2 && JsonValue.AreEqual(Records(0), Records(1))
            ? Same(Messages(0), Visits().Select(visit => $"{visit.I}"))
            : Holds(false, new { reads = test.TraceReads.Count });

    /// <summary>What is retained is an unbroken run up to the newest visit.</summary>
    public Task<Observation> NewestAreRetained()
    {
        var retained = At(test.TraceReads, -1).GetInteger("retainedRecords") ?? 0;
        var visits = Visits();

        return retained > 1100 && retained <= visits.Count
            ? Same(Messages(), visits
                .Skip(visits.Count - (int)retained)
                .Take(Messages().Count)
                .Select(visit => $"{visit.I}"))
            : Holds(false, new { retained, visits = visits.Count });
    }

    /// <summary>
    /// The visits of each process, in the order the processes ran. Processes that got the same PID share one file,
    /// where
    /// each begins with its <c>ready</c> record.
    /// </summary>
    internal static IEnumerable<List<object?>> VisitsPerProcess(long[] pids, Func<long, List<object?>> recordsOf)
    {
        for (var index = 0; index < pids.Length; index++)
        {
            var laterWithSamePid = pids.Skip(index + 1).Count(pid => pid == pids[index]);
            var records = recordsOf(pids[index]);

            var starts = Enumerable.Range(0, records.Count)
                .Where(i => records[i].Is("ready"))
                .ToList();

            var own = starts.Count - 1 - laterWithSamePid;

            if (own < 0)
            {
                throw new StepFailedException($"Process {pids[index]} has no ready record of its own.");
            }

            var end = own + 1 < starts.Count ? starts[own + 1] : records.Count;

            yield return [.. records.Take(end).Skip(starts[own]).OfKind("visit")];
        }
    }

    public Task<Observation> EveryProcessIsComplete(int processes)
    {
        var pids = test.Values.GetValueOrDefault("restartedPids").Items().Cast<long>().ToArray();
        var records = Enumerable.Range(0, test.TraceReads.Count).SelectMany(Records).ToList();
        var sequences = records.Values("sequence").Cast<long>().ToList();

        return pids.Length == processes && sequences.SequenceEqual(sequences.Order())
            ? Same(records.Select(record => record.GetString("message")), VisitsPerProcess(pids, test.Program.Records)
                .SelectMany(items => items)
                .Select(record => $"{record.GetInteger("i")}"))
            : Holds(false, new { pids, records = records.Count });
    }

    public Task<Observation> MatchesConsoleRun() =>
        Same(
            Messages(),
            RecordFile.Read(test.Run.Files.PathOf("QaConsole/oracle-console.jsonl"))
                .LastRun()
                .OfKind("visit")
                .Select(record =>
                    $"i={record.GetInteger("i")}"));

    // --- Visual Basic

    public Task<Observation> VisualBasicValues() =>
        Same(
            Messages(),
            Visits().Select(visit =>
                $"n=\"vb{visit.I}\" a={visit.I + 1} f={visit.I % 2 == 0} u=\"VB{visit.I}\" t={Quoted(visit.Token)}"));

    public Task<Observation> VisualBasicMethodRunsOnce() =>
        SameAndGrown(Visits().Select((_, index) => $"{index + 1}"), ("methodCalls", 10));

    public Task<Observation> VisualBasicStringIsReal() =>
        SameAndGrown(Visits().Select((_, index) => $"{index + 1} \"{WhenOff}\""), ("methodCalls", 10));

    public Task<Observation> VisualBasicErrorKeepsOtherValues() =>
        Messages().Count > 0 && Messages().All(message => message?.Contains("BC30451") == true)
            ? Same(Messages().Select(message => message!.Split(' ')[^1]), Visits().Select(visit => $"\"vb{visit.I}\""))
            : Holds(false, Messages());

    // --- files

    /// <summary>
    /// The file holds one complete line per visit of every batch, in order, and does not change afterwards.
    /// </summary>
    public async Task<Observation> FileHasEveryVisit(string file, string template = "{i}", int settleSeconds = 0) =>
        await SameLines(
            file,
            test.Batches
                .SelectMany((_, index) => Visits(index))
                .Select(visit => Fill(template, visit)),
            settleSeconds);

    public Task<Observation> FileHas(string file, params (string Template, int Batch)[] parts) =>
        SameLines(file, parts.SelectMany(part => Visits(part.Batch).Select(visit => Fill(part.Template, visit))));

    /// <summary>Two files, each with only its own records of the first batch.</summary>
    public async Task<Observation> BothFilesHave(
        (string File, string Template) first,
        (string File, string Template) second)
    {
        var one = await FileHas(first.File, (first.Template, 0));

        return one.Holds == true ? await FileHas(second.File, (second.Template, 0)) : one;
    }

    public Task<Observation> SharedFileIsNotTorn(string file) =>
        SameLines(file, Visits().SelectMany(_ => new[] { "a", "b" }));

    /// <summary>Lines have camelCase names, a column, and neither null values nor the source path.</summary>
    public async Task<Observation> FileShape(string file)
    {
        var rows = await ReadFileAsync(file);
        var problems = rows.Cast<Dictionary<string, object?>>().SelectMany(Problems).Distinct().ToArray();

        return problems.Length > 0
            ? new Observation(new { problems }, false)
            : await Same(
                rows.Select(entry => entry.GetString("message")),
                Visits().Select(visit => $"{visit.I}"));

        static IEnumerable<string> Problems(Dictionary<string, object?> row)
        {
            if (row.ContainsKey("file"))
            {
                yield return "has a file name";
            }

            if (!row.ContainsKey("column"))
            {
                yield return "has no column";
            }

            if (row.ContainsValue(null))
            {
                yield return "has a null value";
            }

            if (row.Keys.Any(key => !Regex.IsMatch(key, @"\A[a-z][A-Za-z0-9]*\z")))
            {
                yield return "has a name that is not camelCase";
            }
        }
    }

    /// <summary>
    /// As <see cref="FileShape"/>, and the file has no property the reply lacks. The reply leaves out false flags.
    /// </summary>
    public async Task<Observation> FileMatchesReplyShape(string file)
    {
        var rows = await ReadFileAsync(file);
        var first = (Dictionary<string, object?>)rows[0]!;
        var reply = ((Dictionary<string, object?>)Records()[0]!).Keys;

        var unknown = first.Keys
            .Except(["name", "line", "column"])
            .Where(key => rows.Any(row => row.Get(key) is not false))
            .Except(reply)
            .ToArray();

        return unknown.Length > 0 ? new Observation(new { unknown }, false) : await FileShape(file);
    }

    public async Task<Observation> FileSpansTwoRuns(string file)
    {
        var generations = (await ReadFileAsync(file)).Values("generation");
        var half = Visits(0).Count;

        return generations.Take(half).Distinct().Count() == 1
            && generations.Skip(half).Distinct().Count() == 1
            && !Equals(generations[0], generations[^1])
            ? await FileHasEveryVisit(file, "\"{token}\"")
            : new Observation(new { generations = generations.Distinct() }, false);
    }

    /// <summary>
    /// File and reply hold the same text: nothing is cut, and quotes and backslashes are escaped as in the debugger.
    /// </summary>
    public async Task<Observation> UnicodeAndLongTextSurvive(string file)
    {
        const string text = "日本語 中文 Türkçe İı \"q\" \\ {brace} 😀";
        var expected = Quoted(text.Replace("\\", "\\\\").Replace("\"", "\\\"")) + " " + Quoted(new string('x', 65536));

        var lines = (await ReadFileAsync(file))
            .Select(record => record.GetString("message"))
            .ToList();

        return new Observation(
            new { lines = lines.Count, records = Messages().Count, full = lines.Count(line => line == expected) },
            lines.Count == 3 && lines.All(line => line == expected) && Messages().SequenceEqual(lines));
    }

    public async Task<Observation> DumpEndsAtReportedSequence(string file)
    {
        var last = (await ReadFileAsync(file)).LastOrDefault().GetInteger("sequence");
        var through = test.LastCall.Reply.Value.GetInteger("throughSequence");

        return last is not null && last == through
            ? await FileHas(file, ("{i}", 0))
            : new Observation(new { last, through }, false);
    }

    /// <summary>The second dump was appended after the first, whose lines did not change.</summary>
    public async Task<Observation> SecondDumpIsAppended(string file)
    {
        var sequences = (await ReadFileAsync(file)).Values("sequence").Cast<long>().ToList();
        var second = sequences.Skip(5).ToList();

        return sequences.Count == 15
            && sequences.Take(5).SequenceEqual(second.Take(5))
            && second.SequenceEqual(second.Order().Distinct())
            ? await FileHas(file, ("{i}", 0), ("{i}", 0), ("{i}", 1))
            : new Observation(new { sequences }, false);
    }

    /// <summary>Runs a batch and reads the file all the while, as a program that follows it would.</summary>
    public async Task<Observation> ReadFileDuringBatch(string file, string command)
    {
        var path = test.Run.Evidence.PathOf(file);
        var batch = test.Program.RunAsync(test.ProcessId, command, timeout: TimeSpan.FromSeconds(180));
        int reads = 0, torn = 0, grown = 0;
        long size = 0;

        while (!batch.IsCompleted || reads < 5)
        {
            if (File.Exists(path))
            {
                var text = await SharedFile.ReadAllTextAsync(path);

                reads++;

                if (text.Length > size)
                {
                    grown++;
                }

                size = text.Length;

                if ((text.Length > 0 && !text.EndsWith('\n'))
                    || text.Split('\n', StringSplitOptions.RemoveEmptyEntries).Any(part =>
                        !JsonValue.TryParse(part, out _)))
                {
                    torn++;
                }
            }

            await Task.Delay(50);
        }

        test.Batches.Add(await batch);
        test.Values["fileReads"] = Json.From(new { reads, torn, grown });

        return new Observation(new { reads, grown }, reads >= 5);
    }

    public Task<Observation> NoReadWasTorn(string file)
    {
        var reads = test.Values.GetValueOrDefault("fileReads");

        return reads.GetInteger("reads") >= 5 && reads.GetInteger("torn") == 0
            ? FileHasEveryVisit(file, "\"{token}\"", settleSeconds: 1)
            : Holds(false, reads);
    }

    // --- helpers

    private static string Fill(
        string template,
        Visit visit) => template.Replace("{i}", $"{visit.I}").Replace("{token}", visit.Token);

    private Task<Observation> SameAndGrown(IEnumerable<string> expected, params (string Counter, long By)[] growth)
    {
        var wrong = growth
            .Where(entry => LastBatch.Growth(entry.Counter) != entry.By)
            .Select(entry => $"{entry.Counter} +{LastBatch.Growth(entry.Counter)}, expected +{entry.By}")
            .ToArray();

        return wrong.Length > 0 ? Holds(false, new { wrong }) : Same(Messages(), expected);
    }

    private async Task<Observation> SameLines(string file, IEnumerable<string> expected, int settleSeconds = 0) =>
        await Same((await ReadFileAsync(file, settleSeconds)).Select(record => record.GetString("message")), expected);

    /// <summary>
    /// Every line of a tracepoint file. An incomplete line, or a change after it should be complete, fails the step.
    /// </summary>
    private async Task<List<object?>> ReadFileAsync(string file, int settleSeconds = 0)
    {
        var path = test.Run.Evidence.PathOf(file);

        if (!await Wait.UntilAsync(() => File.Exists(path), TimeSpan.FromSeconds(15)))
        {
            throw new StepFailedException($"{file} is missing.");
        }

        var text = await SharedFile.ReadAllTextAsync(path);

        if (settleSeconds > 0)
        {
            await Task.Delay(TimeSpan.FromSeconds(settleSeconds));

            if (await SharedFile.ReadAllTextAsync(path) != text)
            {
                throw new StepFailedException($"{file} changed after it should have been complete.");
            }
        }

        if (text.Length > 0 && !text.EndsWith('\n'))
        {
            throw new StepFailedException($"{file} ends in an incomplete line.");
        }

        return [.. text.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(part =>
            JsonValue.TryParse(part, out var row) && row is Dictionary<string, object?>
                ? row : throw new StepFailedException($"{file} has a line that is not a record: {part}"))];
    }

    private static Task<Observation> Holds(
        bool holds,
        object? values) => Task.FromResult(new Observation(values, holds));

    /// <summary>Both sequences are equal and not empty. Two empty ones prove nothing.</summary>
    internal static Task<Observation> Same(IEnumerable<string?> got, IEnumerable<string> expected)
    {
        var actual = got.ToList();
        var wanted = expected.ToList();

        var at = Enumerable.Range(0, Math.Max(actual.Count, wanted.Count)).FirstOrDefault(
            i => actual.ElementAtOrDefault(i) != wanted.ElementAtOrDefault(i),
            -1);

        return Task.FromResult(at < 0 && wanted.Count > 0
            ? new Observation(new { count = actual.Count }, true)
            : new Observation(
                new
                {
                    count = actual.Count,
                    expected = wanted.Count,
                    firstDifference = at,
                    got = Short(actual.ElementAtOrDefault(at < 0 ? 0 : at)),
                    want = Short(wanted.ElementAtOrDefault(at < 0 ? 0 : at))
                },
                false));

        static string? Short(string? text) => text?.Length > 160 ? text[..160] : text;
    }
}
