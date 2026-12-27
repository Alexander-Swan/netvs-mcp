using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Infrastructure.IndependentChecks;

/// <summary>Has the records QaConsole wrote since the case started.</summary>
internal abstract class ConsoleCheck(TestCase test) : IndependentCheck(test)
{
    private int _mark;

    protected string[] Program { get; private set; } = [];

    public override Task Start()
    {
        Program = SourceLines("QaConsole/Program.cs");
        _mark = RecordFile.Lines(RecordPath).Length;

        return Task.CompletedTask;
    }

    protected List<object?> Records() =>
        RecordFile.Parse(RecordFile.Lines(RecordPath).Skip(_mark)).LastRun(
            Test.Values.GetValueOrDefault("processId") as long?);

    protected List<object?> Visits() => Records().OfKind("visit").Values("i");

    protected static bool CountsTo(
        List<object?> visits,
        long count) => visits.SequenceEqual(Enumerable.Range(0, (int)count).Select(i => (object?)(long)i));

    private string RecordPath => PathOf("QaConsole/oracle-console.jsonl");
}

/// <summary>The loaded program was compiled from the source file on disk.</summary>
internal sealed class LoadedSourceCheck(TestCase test) : ConsoleCheck(test)
{
    public override async Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        if (step.Tool is not ("debug_wait_for_break" or "debug_source_evidence"))
        {
            return;
        }

        var evidence = step.Tool == "debug_source_evidence"
            ? Result
            : await Read(
                new DebugSourceEvidence(
                    Test.Values.RequiredText("stopId"),
                    Test.Values.RequiredNumber("generation"),
                    Test.ProcessId,
                    includeChecksums: true));

        var hash = FixtureFiles.Hash(PathOf("QaConsole/Program.cs"));

        Require(
            evidence.Items("expectedChecksums").Cast<string>().Contains(hash, StringComparer.OrdinalIgnoreCase),
            "the program was compiled from another source file");

        Require(Records().Count > 0, "the program recorded no start");
        Proven(new { step.Tool, hash });
    }
}

/// <summary>Each step arrives in the method and at the line the source structure gives.</summary>
internal sealed class StepLocationsCheck(TestCase test) : ConsoleCheck(test)
{
    public override async Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        if (step.Tool != "debug_step")
        {
            return;
        }

        var kind = Sent.GetString("stepKind");
        var frame = (await Read(new DebugGetCallstack(maxFrames: 5))).Items("frames")[0];

        Require(
            frame.GetString("function")!.EndsWith(kind == "out" ? ".Main" : ".Double", StringComparison.Ordinal),
            $"step {kind} arrived in {frame.GetString("function")}");

        var line = int.Parse(frame.GetString("location")!.Split(':')[^2], CultureInfo.InvariantCulture);

        if (kind is "over" or "out")
        {
            Require(
                line == Sources.Marker(Program, kind == "over" ? "innerLine" : "debugLine"),
                $"step {kind} arrived at line {line}");
        }

        Proven(new { kind, frame });
    }
}

/// <summary>The program stopped after its loop and before it could catch the exception.</summary>
internal sealed class ExceptionStopCheck(TestCase test) : ConsoleCheck(test)
{
    public override Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        if (step.Tool != "debug_exception")
        {
            return Task.CompletedTask;
        }

        Require(
            CountsTo(Visits(), 20) && !Records().Any(record => record.Is("caught")),
            "the program did not stop between its loop and its catch block");

        Require(
            Program[Sources.Marker(Program, "throwLine") - 1].Contains(
                "throw new InvalidOperationException(\"qa-throw\")"),
            "the marker no longer points at the throw statement");

        Proven(new { visits = 20, caught = false });

        return Task.CompletedTask;
    }
}

/// <summary>The worker's own progress file stands still while its thread is frozen, and goes on afterwards.</summary>
internal sealed class FrozenWorkerCheck(TestCase test) : IndependentCheck(test)
{
    private long _before;

    public override Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        if (number is not (9 or 13 or 17))
        {
            return Task.CompletedTask;
        }

        var progress = RecordFile.Read(PathOf("QaConsole/oracle-worker.jsonl"))
            .Where(record => record.GetInteger("pid") == Test.ProcessId)
            .ToArray();

        Require(progress.Length > 0, "the worker recorded no progress");
        var count = progress[^1].GetInteger("count") ?? 0;

        if (number == 9)
        {
            _before = long.Parse(
                JsonValue.Text(Result.Get("expression").Get("QaConsole.Program.WorkerCount")),
                CultureInfo.InvariantCulture);
        }

        if (number == 13)
        {
            Require(count <= _before, $"the frozen worker went from {_before} to {count}");
        }

        if (number == 17)
        {
            Require(count > _before, $"the thawed worker stayed at {count}");
        }

        Proven(new { step = number, count });

        return Task.CompletedTask;
    }
}

/// <summary>The program itself used the value that was set while it was stopped.</summary>
internal sealed class ImmediateValueCheck(TestCase test) : ConsoleCheck(test)
{
    public override async Task BeforeStep(int number, StepSpec step)
    {
        if (step.Tool != "debug_stop")
        {
            return;
        }

        object? visit = null;

        await Wait.UntilAsync(
            () => (visit = Records().FirstOrDefault(record => record.Is("visit"))) is not null,
            TimeSpan.FromSeconds(10));

        Require(
            visit.GetInteger("i") == 0 && visit.GetInteger("counter") == 7,
            "the first visit is " + JsonValue.Text(visit));

        Proven(new { visit });
    }
}

/// <summary>The loop had made exactly the visits before the iteration the debugger reports.</summary>
internal sealed class DependentStopCheck(TestCase test) : ConsoleCheck(test)
{
    public override Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        if (step.Tool != "debug_evaluate")
        {
            return Task.CompletedTask;
        }

        var i = long.Parse(JsonValue.Text(Result.Get("expression").Get("i")), CultureInfo.InvariantCulture);
        Require(CountsTo(Visits(), i), $"stopped at i = {i} after {Visits().Count} visits");

        Require(
            Sources.Marker(Program, "debugLine") < Sources.Marker(Program, "debugLine2"),
            "the prerequisite no longer comes first in the source");

        Proven(new { step = number, i });

        return Task.CompletedTask;
    }
}

/// <summary>The program breaks where it throws, in a localized Visual Studio too.</summary>
internal sealed class BreakOnThrowCheck(TestCase test) : IndependentCheck(test)
{
    public override Task Start()
    {
        Localized.Require(Test);

        return Task.CompletedTask;
    }

    public override async Task Finish()
    {
        await Read(new StartupProjectSet("QaConsole"));
        await Read(new DebugStart());
        var stop = JsonValue.Text(await Read(new DebugWaitForBreak(timeoutSeconds: 60)));
        var line = Sources.Marker(SourceLines("QaConsole/Program.cs"), "throwLine");

        Require(
            stop.Contains($"Program.cs:{line}:") && Regex.IsMatch(stop, @"(?i)""breakReason"":\s*""exception"),
            "stopped elsewhere: " + stop);

        await Test.Client.CallAsync(new DebugStop());
        Proven(new { line });
    }
}

/// <summary>No debugged program is left and Visual Studio is back in design mode.</summary>
internal sealed class ProgramEndedCheck(TestCase test) : IndependentCheck(test)
{
    public override async Task Finish()
    {
        Require(
            await Wait.UntilAsync(() => ProcessFacts.Named("QaConsole").Length == 0, TimeSpan.FromSeconds(5)),
            "QaConsole still runs");

        Require(await Test.Client.InDesignModeAsync(), "Visual Studio is not in design mode");
        Proven(new { ended = "QaConsole" });
    }
}

// --- breakpoints

/// <summary>The flat list and the group list hold the same points.</summary>
internal sealed class PointGroupsCheck(TestCase test) : ReadBackCheck(test)
{
    public override async Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        var points = (await Read(new BreakpointList())).Items();
        var groups = (await Read(new BreakpointGroupList())) as Dictionary<string, object?> ?? [];

        Require(
            groups.Values.Sum(group => group.Items().Count) == points.Count,
            $"{points.Count} points, but {JsonValue.Text(groups)}");

        if (number == 11)
        {
            Require(points.Count == 0, "points are left after the last group was removed");
        }

        Proven(new { step = number, points = points.Count });
    }
}

/// <summary>The points are those from before the case, once it has removed its own.</summary>
internal sealed class PointsUnchangedCheck(TestCase test) : ReadBackCheck(test)
{
    private object? _before;

    public override async Task Start() => _before = await Read(new BreakpointList());

    public override async Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        // S14-G01 creates points and removes them from its fifth step on. S14-A04 only makes invalid calls.
        if (Test.Id == "S14-G01" && number < 5)
        {
            return;
        }

        var points = await Read(new BreakpointList());
        Require(Same(points, _before), $"after step {number} the points are {JsonValue.Text(points)}");
        Proven(new { step = number, points = points.Items().Count });
    }
}

/// <summary>However the interrupted request ended, there is exactly one point more than before.</summary>
internal sealed class OnePointAddedCheck(TestCase test) : ReadBackCheck(test)
{
    private int _before;

    public override async Task Start() => _before = (await Read(new BreakpointList())).Items().Count;

    public override async Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        var points = (await Read(new BreakpointList())).Items().Count;
        Require(points == _before + 1, $"{points - _before} points were added after step {number}");
        Proven(new { step = number, points });
    }
}

internal sealed class NoPointsLeftCheck(TestCase test) : ReadBackCheck(test)
{
    public override async Task Finish()
    {
        var points = (await Read(new BreakpointList())).Items();
        Require(points.Count == 0, "points are left: " + JsonValue.Text(points));
        Proven(new { points = 0 });
    }
}

/// <summary>The rejected, ambiguous removal kept both points.</summary>
internal sealed class BothPointsKeptCheck(TestCase test) : ReadBackCheck(test)
{
    public override Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        if (step.Tool != "breakpoint_list")
        {
            return Task.CompletedTask;
        }

        Require(Result.Items().Count == 2, $"{Result.Items().Count} points after the rejected removal");
        Proven(new { points = 2 });

        return Task.CompletedTask;
    }
}

/// <summary>Only a point with a hit condition names one.</summary>
internal sealed class HitConditionNamedCheck(TestCase test) : ReadBackCheck(test)
{
    public override async Task Finish()
    {
        await Read(
            new BreakpointSet(
                Value("program"),
                int.Parse(Value("debugLine2"), CultureInfo.InvariantCulture),
                hitCount: 5,
                hitCountType: "multiple",
                groupName: Test.Group));

        var points = (await Read(new BreakpointList())).Items();

        var conditional = points
            .Where(point => point.Get("hitCountType") is not null)
            .ToArray();

        Require(
            points.Count == 2
                && conditional.Length == 1
                && conditional[0].GetString("hitCountType") == "multiple"
                && conditional[0].GetInteger("hitCount") == 5,
            JsonValue.Text(points));

        Proven(conditional);
    }
}

/// <summary>The point whose dump could not be written is still there.</summary>
internal sealed class PointKeptCheck(TestCase test) : ReadBackCheck(test)
{
    public override async Task Finish()
    {
        Require(!Directory.Exists(@"Z:\"), "drive Z: exists, so the destination was not invalid");
        Require((await Read(new BreakpointGroupList())).Get(Test.Group).Items().Count == 1, "the point is gone");
        Proven(new { kept = Test.Group });
    }
}

/// <summary>A rejected relative path created no file anywhere it could have been resolved to.</summary>
internal sealed class NoStrayFileCheck(TestCase test) : IndependentCheck(test)
{
    public override Task Finish()
    {
        string[] folders =
            [
                Test.Run.Evidence.Root,
                Test.Run.Files.Root,
                Path.GetDirectoryName(Test.Run.Settings.IdePath)!,
                RunSettings.Repository
            ];

        var created = folders
            .Select(folder => Path.Combine(folder, "relative.jsonl"))
            .Where(File.Exists)
            .ToArray();

        Require(created.Length == 0, "created " + string.Join(", ", created));
        Require(Test.Run.Files.DescribeDifferences() is null, "a fixture file changed");
        Proven(new { folders });

        return Task.CompletedTask;
    }
}

/// <summary>While the tool waits for a stop, the program keeps running and records no visit.</summary>
internal sealed class IdleWhileWaitingCheck(TestCase test) : IndependentCheck(test)
{
    private int _visits;

    public override Task BeforeStep(int number, StepSpec step)
    {
        if (step.Tool == "debug_wait_for_break")
        {
            _visits = Visits();
        }

        return Task.CompletedTask;
    }

    public override Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        if (step.Tool != "debug_wait_for_break")
        {
            return Task.CompletedTask;
        }

        Require(ProcessFacts.Find(Test.ProcessId) is not null, "the program ended during the wait");
        Require(Visits() == _visits, $"the program made {Visits() - _visits} visits during the wait");
        Proven(new { pid = Test.ProcessId, visits = _visits });

        return Task.CompletedTask;
    }

    private int Visits()
    {
        var records = Test.Program.Records(Test.ProcessId);
        Require(records.Any(record => record.Is("ready")), "the program has no ready record");

        return records.OfKind("visit").Count;
    }
}
