using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Infrastructure.IndependentChecks;

/// <summary>
/// Has the current program's own record file and compares collected records with it, including process and thread.
/// </summary>
internal abstract class TraceCheck(TestCase test) : IndependentCheck(test)
{
    protected List<object?> Records() => Test.Program.Records(Test.ProcessId).LastRun();

    protected List<object?> Visits(int count)
    {
        var records = Records();
        var visits = records.OfKind("visit");

        Require(
            visits.Values("i").SequenceEqual(Enumerable.Range(0, count).Select(i => (object?)(long)i)),
            $"the program recorded {visits.Count} visits, not {count}");

        Require(visits.Values("token").Distinct().Count() == count, "visit tokens repeat");
        Require(records.OfKind("batch-end").Count == 1, "the program did not finish exactly one batch");

        return visits;
    }

    /// <summary>The records match the visits one to one. Returns their sequence numbers.</summary>
    protected long[] Match(object? reply, List<object?> visits, string group)
    {
        var records = reply.Items("records");

        Require(
            records.Select(record => record.GetString("message")).SequenceEqual(
                visits.Select(visit => $"{visit.GetInteger("i")}")),
            "the messages are not those of the visits");

        Require(
            records.Zip(visits).All(pair =>
                pair.First.GetInteger("processId") == Test.ProcessId
                    && pair.First.GetInteger("threadId") == pair.Second.GetInteger("osTid")),
            "a record names another process or thread");

        Require(
            records.All(record => group.Equals(record.GetString("groupName"), StringComparison.OrdinalIgnoreCase)),
            "a record belongs to another group");

        var sequences = records.Values("sequence").Cast<long>().ToArray();
        Require(sequences.SequenceEqual(sequences.Order().Distinct()), "the sequence does not increase");

        return sequences;
    }

    protected void RequireEnded() => Require(ProcessFacts.Find(Test.ProcessId) is null, "the program still runs");

    /// <summary>The records without their location, whose form depends on the open solution.</summary>
    protected static List<object?> WithoutLocation(object? reply) =>
        [.. reply.Items("records")
            .Cast<Dictionary<string, object?>>()
            .Select(record => (object?)record.Where(pair => pair.Key != "location").ToDictionary())];
}

/// <summary>
/// Clearing one group removes its records only; clearing all removes the rest, but neither the points nor the sequence.
/// </summary>
internal sealed class ScopedClearCheck(TestCase test) : TraceCheck(test)
{
    private object? _points;
    private long[]? _kept;

    public override async Task BeforeStep(int number, StepSpec step)
    {
        if (step.Tool == "tracepoint_data_clear")
        {
            _points ??= await Read(new BreakpointList());
        }
    }

    public override async Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        if (step.Tool == "tracepoint_data_clear" && Sent.GetString("groupName") is not null)
        {
            var visits = Visits(5);

            Require(
                Records().OfKind("visit2").Values("token").SequenceEqual(visits.Values("token")),
                "the two lines did not run once per visit");

            Require(Result.GetInteger("removed") == visits.Count, $"{Result.Get("removed")} records were cleared");

            Require(
                (await Read(new TracepointData(maxRecords: 500, groupName: Test.Group))).Items("records").Count == 0,
                "the cleared group still has records");

            Proven(new { removed = visits.Count });
        }

        if (step.Tool != "tracepoint_data")
        {
            return;
        }

        if (_kept is null)
        {
            _kept = Match(Result, Visits(5), Test.Group + "-other");
            Proven(new { kept = _kept });

            return;
        }

        Require(Result.Items("records").Count == 0, "records are left after everything was cleared");
        Require(Result.GetInteger("nextSequence") >= _kept[^1], "clearing reset the sequence");
        var points = await Read(new BreakpointList());

        var own = points.Items()
            .Select(point => point.GetString("groupName") ?? "")
            .Count(group => group.StartsWith(Test.Group, StringComparison.OrdinalIgnoreCase));

        Require(Same(points, _points) && own == 2, "clearing records changed the points");

        Proven(new { nextSequence = Result.Get("nextSequence"), points = 2 });
    }
}

/// <summary>
/// No record before the program runs, every visit while it runs, and the same records after it ended.
/// </summary>
internal sealed class RecordLifetimeCheck(TestCase test) : TraceCheck(test)
{
    private long _cursor;
    private object? _live;

    public override Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        if (step.Tool != "tracepoint_data")
        {
            return Task.CompletedTask;
        }

        if (!Test.Values.ContainsKey("processId"))
        {
            Require(Result.Items("records").Count == 0, "there are records before the program started");
            _cursor = Result.GetInteger("nextSequence") ?? 0;
        }
        else if (_live is null)
        {
            var sequences = Match(Result, Visits(10), Test.Group);
            Require(sequences[0] > _cursor, "the records do not follow the first cursor");
            Require(ProcessFacts.Find(Test.ProcessId) is not null, "the program does not run");
            _live = Result;
            Proven(new { live = sequences });
        }
        else
        {
            RequireEnded();
            Proven(new { afterEnd = Match(Result, Visits(10), Test.Group) });
            Require(Same(WithoutLocation(Result), WithoutLocation(_live)), "ending the program changed the records");
        }

        return Task.CompletedTask;
    }
}

/// <summary>The last line before the program exits has its record: the full value, or an explicit error.</summary>
internal sealed class ExitLineRecordCheck(TestCase test) : TraceCheck(test)
{
    public override Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        if (step.Tool != "tracepoint_data")
        {
            return Task.CompletedTask;
        }

        var visit = Visits(1)[0];
        var program = Records();

        Require(
            program.OfKind("exit").Count == 1 && program[^1].Is("exit"),
            "the program's last record is not its only exit");

        RequireEnded();
        Require(Result.Items("records") is [_], $"{Result.Items("records").Count} records");
        var record = Result.Items("records")[0];

        Require(
            record.GetInteger("processId") == Test.ProcessId
                && record.GetInteger("threadId") == visit.GetInteger("osTid"),
            "the record names another process or thread");

        var source = Source("QaTp/Program.cs").Split("int ExitSite()", 2)[1];

        var value = Regex.Match(
            source,
            @"whenOff = new DateTimeOffset\((\d+), (\d+), (\d+), (\d+), (\d+), (\d+), TimeSpan\.FromHours\((\d+)\)\);");

        Require(value.Success, "the exit line has another value in the source");

        var items = value.Groups.Values
            .Skip(1)
            .Select(group => int.Parse(group.Value, CultureInfo.InvariantCulture))
            .ToArray();

        var expected =
            "{"
                + new DateTimeOffset(
                    items[0],
                    items[1],
                    items[2],
                    items[3],
                    items[4],
                    items[5],
                    TimeSpan.FromHours(items[6])).ToString(
                    "MM/dd/yyyy hh:mm:ss tt zzz",
                    CultureInfo.InvariantCulture)
                + "}";

        var error = record.Get("evaluationError");

        Require(
            error is not (null or "" or false) || record.GetString("message") == expected,
            $"the record says {record.GetString("message")}, not {expected}");

        Proven(new { message = record.Get("message"), expected, error });

        return Task.CompletedTask;
    }
}

/// <summary>Closing and reopening the solution keeps the records and the sequence.</summary>
internal sealed class RecordsAcrossReopenCheck(TestCase test) : TraceCheck(test)
{
    private object? _before;

    public override async Task BeforeStep(int number, StepSpec step)
    {
        if (step.Tool == "solution_close")
        {
            _before = await Read(new TracepointData(maxRecords: 500, groupName: Test.Group));
        }
    }

    public override Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        if (step.Tool != "tracepoint_data")
        {
            return Task.CompletedTask;
        }

        RequireEnded();
        var visits = Visits(5);
        Match(_before, visits, Test.Group);
        var sequences = Match(Result, visits, Test.Group);

        Require(Same(WithoutLocation(Result), WithoutLocation(_before)), "reopening changed the records");
        Require(Same(Result.Get("nextSequence"), _before.Get("nextSequence")), "reopening changed the sequence");
        Proven(new { sequences });

        return Task.CompletedTask;
    }
}

/// <summary>
/// Visits while attached are collected. After detaching the program goes on, and nothing more is collected.
/// </summary>
internal sealed class DetachedProgramCheck(TestCase test) : TraceCheck(test)
{
    private List<object?>? _attached;

    public override Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        if (step.Tool == "process_detach")
        {
            Proven(new { alive = Require(ProcessFacts.Find(Test.ProcessId), "detaching ended the program") });
        }

        if (step.Tool != "tracepoint_data")
        {
            return Task.CompletedTask;
        }

        Require(Test.Batches.Count > 0, "the program ran no batch");
        var visits = Test.Batches[^1].Records.OfKind("visit").Values("i");

        Require(
            visits.SequenceEqual(Enumerable.Range(0, 5).Select(i => (object?)(long)i)),
            $"the program made {visits.Count} visits");

        var records = Result.Items("records");

        Require(
            records.Select(record => record.GetString("message")).SequenceEqual(visits.Select(visit => $"{visit}")),
            "the messages are not those of the visits");

        var sequences = records.Values("sequence");

        if (_attached is not null)
        {
            Require(sequences.SequenceEqual(_attached), "the detached program added records");
        }

        _attached = sequences;
        Proven(new { step = number, sequences });

        return Task.CompletedTask;
    }
}

/// <summary>
/// Records from a project in a folder with Cyrillic and Chinese characters match what the program recorded there.
/// </summary>
internal sealed class UnicodePathRecordsCheck(TestCase test) : IndependentCheck(test)
{
    private int _mark;

    public override Task Start()
    {
        _mark = FindRecordFile() is { } file ? RecordFile.Lines(file).Length : 0;

        return Task.CompletedTask;
    }

    public override Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        if (number != 5)
        {
            return Task.CompletedTask;
        }

        var file = Require(FindRecordFile(), "the program wrote no record file");
        var visits = RecordFile.Parse(RecordFile.Lines(file).Skip(_mark)).OfKind("visit").Values("i");

        Require(
            visits.SequenceEqual(Enumerable.Range(0, 20).Select(i => (object?)(long)i)),
            $"the program made {visits.Count} visits");

        Require(
            Result.Items("records").Select(record => record.GetString("message")).SequenceEqual(
                visits.Select(visit => $"u={visit}")),
            "the messages are not those of the visits");

        Proven(new { file, visits = visits.Count });

        return Task.CompletedTask;
    }

    private string? FindRecordFile() =>
        Directory.EnumerateFiles(PathOf("QA Проект 漢字/ProjectA"), "oracle-paths.jsonl", SearchOption.AllDirectories)
            .SingleOrDefault();
}

/// <summary>Only the second batch's records are left after the first were cleared.</summary>
internal sealed class SecondBatchOnlyCheck(TestCase test) : IndependentCheck(test)
{
    public override Task Finish()
    {
        var batches = Test.Batches
            .Select(batch => batch.Records.OfKind("visit").Values("i"))
            .ToArray();

        Require(
            batches.Length == 2 && batches.All(batch => batch.Count == 10),
            "batches of " + string.Join(", ", batches.Select(batch => batch.Count)));

        var (first, last) = (Test.TraceReads[0].Items("records"), Test.TraceReads[^1].Items("records"));

        Require(
            last.Select(record => record.GetString("message")).SequenceEqual(batches[1].Select(item => $"{item}")),
            "the messages are not the second batch's");

        Require(
            last.All(record => record.GetInteger("sequence") >= first[0].GetInteger("sequence") + 10),
            "a cleared record was returned");

        Proven(new { sequences = last.Values("sequence") });

        return Task.CompletedTask;
    }
}

/// <summary>The removed point kept the first batch's records and collected nothing from the second.</summary>
internal sealed class RecordsAfterRemovalCheck(TestCase test) : IndependentCheck(test)
{
    public override Task Finish()
    {
        var batches = Test.Batches
            .Select(batch => batch.Records.OfKind("visit").Values("i"))
            .ToArray();

        Require(
            batches.Length == 2 && batches.All(batch => batch.Count == 5),
            "batches of " + string.Join(", ", batches.Select(batch => batch.Count)));

        var messages = Test.TraceReads[^1].Items("records")
            .Select(record => record.GetString("message"))
            .ToArray();

        Require(
            messages.SequenceEqual(batches[0].Select(item => $"{item}")),
            "messages: " + string.Join(", ", messages));

        Proven(new { messages, visitsAfterRemoval = batches[1].Count });

        return Task.CompletedTask;
    }
}
