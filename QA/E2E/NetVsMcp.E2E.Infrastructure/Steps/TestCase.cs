using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Infrastructure.Steps;

/// <summary>
/// A running case: its steps, the values they captured and everything they saw. The first step that does not hold ends
/// the
/// case. In plan mode nothing is executed; the steps are only listed, so they can be compared with the catalog offline.
/// </summary>
internal sealed partial class TestCase
{
    private readonly LiveRun? _run;
    private readonly string _suite;
    private readonly StringBuilder _log = new();
    private readonly HashSet<string> _emptiedFiles = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, int> _linesAtStart = [];

    /// <summary>The name in a placeholder may hold others: <c>${nsha:file:${fx.messyFile}}</c>.</summary>
    [GeneratedRegex(@"\$\{((?:\$\{[^{}]+\}|[^{}])+)\}")]
    private static partial Regex Placeholder();

    [GeneratedRegex(@"\A-?\d+\z")]
    private static partial Regex Integer();

    [GeneratedRegex(@"\A(?:\.\.)?operation\.status\s*==\s*(?:completed|failed|canceled|cancelled)\z")]
    private static partial Regex EndedOperation();

    public TestCase(string id, string fixture, LiveRun? run, string? suite = null)
    {
        Id = id;
        _suite = suite ?? id.Split('-')[0];
        Fixture = fixture;
        _run = run;
        Gate = new GateSteps(this);
        Records = new RecordSteps(this);
        Desktop = new DesktopSteps(this);
        Browser = new BrowserSteps(this);
        Traces = new TraceSteps(this);
        Session = new SessionSteps(this);
        Replay = new ReplaySteps(this);

        if (run is not null)
        {
            Cursor = new RecordCursor(run.Files.Root);
        }
    }

    public string Id { get; }

    /// <summary>The fixture whose <c>${fx.*}</c> values the case uses.</summary>
    public string Fixture { get; }

    public LiveRun Run => _run ?? throw new InvalidOperationException("Not available while planning.");

    /// <summary>Set while planning: the case has executable conditions instead of listed steps.</summary>
    public bool IsContract { get; set; }

    public bool IsPlan => _run is null;

    public VisualStudioClient Client => Run.Client;

    /// <summary>The breakpoint group of this case.</summary>
    public string Group => Id.ToLowerInvariant() + "-e2e";

    public GateSteps Gate { get; }
    public RecordSteps Records { get; }
    public DesktopSteps Desktop { get; }
    public BrowserSteps Browser { get; }
    public TraceSteps Traces { get; }
    public SessionSteps Session { get; }
    public ReplaySteps Replay { get; }

    /// <summary>The gated program of the case's fixture.</summary>
    public GatedProgram Program => Fixture == "FX-VB" ? Run.VisualBasic : Run.Console;

    public RecordCursor Cursor { get; } = null!;

    public List<StepSpec> Plan { get; } = [];
    public List<StepResult> Results { get; } = [];
    public HashSet<string> ProvenTools { get; } = [];

    /// <summary>
    /// Parts of the procedure this case does not carry out. They are in its result, also when it passes.
    /// </summary>
    public List<string> NotCovered { get; } = [];

    /// <summary>Captured values by name.</summary>
    public Dictionary<string, object?> Values { get; } = [];

    public List<CompletedCall> Calls { get; } = [];

    /// <summary>What a performance case measures. Other cases do not report it.</summary>
    public PerformanceResult Performance { get; } = new();

    /// <summary>Every <c>tracepoint_data</c> reply, with the following pages of a full read merged in.</summary>
    public List<object?> TraceReads { get; } = [];

    public List<Batch> Batches { get; } = [];

    /// <summary>Compares each step with facts the tools under test did not supply.</summary>
    public IndependentCheck? IndependentCheck { get; set; }

    /// <summary>Runs before each step. A workflow adds its own calls to a case this way.</summary>
    public Func<int, StepSpec, Task>? BeforeStep { get; set; }

    /// <summary>Runs after each call to a tool.</summary>
    public Func<string, Task>? AfterCall { get; set; }

    public string LogText => _log.ToString();

    public CompletedCall LastCall => Calls[^1];

    public long ProcessId =>
        Values.GetValueOrDefault("processId") as long?
            ?? throw new InvalidOperationException("The case has no process ID yet.");

    public void Log(string line) => _log.Append(line).Append('\n');

    /// <summary>Calls a tool and checks its reply.</summary>
    /// <param name="tool">The tool name.</param>
    /// <param name="arguments">Its arguments; text may contain placeholders.</param>
    /// <param name="expect">What a reader should expect. Not evaluated.</param>
    /// <param name="check">Assertions, see <see cref="ReplyCheck"/>. <c>poll:20</c> repeats a read for up to 20 seconds
    /// until they hold.</param>
    /// <param name="capture">Values to keep, see <see cref="Capture"/>.</param>
    /// <param name="select">Takes a capture from one particular object of the reply.</param>
    /// <param name="route">False to send the call without the session it would normally go to.</param>
    public Task<ToolReply> Call(
        ToolCall call,
        string expect = "",
        string[]? check = null,
        string[]? capture = null,
        Selection? select = null,
        bool route = true) =>
        Call(call.Tool, call.Arguments, expect, check, capture, select, route);

    public async Task<ToolReply> Call(
        string tool,
        object? arguments = null,
        string expect = "",
        string[]? check = null,
        string[]? capture = null,
        Selection? select = null,
        bool route = true)
    {
        var spec =
            new StepSpec(tool, Json.Arguments(arguments ?? new { }), expect, check, capture ?? [])
            {
                Selection = select,
                Route = route
            };

        var reply = ToolReply.None;

        await StepAsync(spec, async () =>
        {
            reply = await ExecuteAsync(spec);

            return (null, reply);
        });

        return reply;
    }

    /// <summary>Calls a tool many times at once from separate MCP clients.</summary>
    public Task CallConcurrently(string tool, int calls, int clients, string[] check) =>
        StepAsync(new StepSpec(tool, [], $"called {calls} times from {clients} clients", check, []), async () =>
        {
            var names = Enumerable.Range(0, clients)
                .Select(i => $"e2e-concurrent-{i}")
                .ToArray();

            // Open every session with another tool first.
            foreach (var name in names)
            {
                await Client.CallAsync(new VsListSessions(), client: name);
            }

            var replies = await Task.WhenAll(names.Select((name, i) => Task.Run(async () =>
            {
                var ok = 0;

                for (var number = 0; number < calls / clients + (i < calls % clients ? 1 : 0); number++)
                {
                    ok += (await Client.CallAsync(tool, client: name)).Succeeded ? 1 : 0;
                }

                return ok;
            })));

            var reply = new ToolReply(replies.Sum() == calls, Json.Write(new { calls, ok = replies.Sum(), clients }));
            Require(ReplyCheck.Evaluate(check, reply.Succeeded, reply.Text, Resolve));

            return ((string?)null, reply);
        });

    /// <summary>
    /// A step carried out by the test itself: it drives a fixture program or reads what one recorded.
    /// </summary>
    public Task Step(string description, Func<Task<Observation>> action, string[]? check = null)
    {
        var spec = new StepSpec(StepSpec.Fixture, [], description, check, []);

        return StepAsync(spec, async () =>
        {
            var seen = await action();
            var text = Json.Write(seen.Values);

            if (seen.Holds == false)
            {
                throw new StepFailedException($"{description}: {text}");
            }

            if (check is not null)
            {
                Require(ReplyCheck.Evaluate(check, true, text, Resolve));
            }

            return (seen.Holds == true || check is { Length: > 0 } ? text : null, null);
        });
    }

    /// <summary>Replaces every placeholder in a text. An unknown one is an error in the case.</summary>
    public string Resolve(string text) => Resolve(text, Lookup);

    private string Resolve(string text, Func<string, object?> lookup)
    {
        if (HasOpenPlaceholder(text))
        {
            throw new StepFailedException($"'{text}' has a placeholder that does not end.");
        }

        return Placeholder().Replace(text, match => AsText(lookup(Name(match))));
    }

    internal static bool HasOpenPlaceholder(string text) => Placeholder().Replace(text, "").Contains("${");

    private string Name(Match placeholder) => Resolve(placeholder.Groups[1].Value);

    public string ResolvePath(string text) => Run.Files.PathOf(Resolve(text));

    public object? ResolveValue(object? value)
    {
        switch (value)
        {
            case string text:
                var matches = Placeholder().Matches(text);

                if (matches.Count == 0)
                {
                    return Resolve(text);
                }

                var captured = matches.Any(match => IsCaptured(Name(match)));

                // A placeholder on its own keeps the type of its value.
                if (matches.Count == 1
                    && matches[0].Length == text.Length
                    && Lookup(Name(matches[0])) is var only
                    && (captured || only is not string))
                {
                    return only;
                }

                var resolved = Resolve(text);

                return !captured && text.StartsWith("${", StringComparison.Ordinal) && Integer().IsMatch(resolved)
                    ? long.Parse(resolved, CultureInfo.InvariantCulture)
                    : resolved;
            case Dictionary<string, object?> map:
                // Target selectors are text even when they hold a PID.
                return map.ToDictionary(
                    pair => pair.Key,
                    pair =>
                        ResolveValue(pair.Value) is var visit && pair.Key == "target" && visit is long number
                            ? number.ToString(CultureInfo.InvariantCulture)
                            : visit);
            case List<object?> list:
                return list.Select(ResolveValue).ToList();
            default:
                return value;
        }
    }

    public Dictionary<string, object?> ResolveArguments(StepSpec spec) =>
        (Dictionary<string, object?>)ResolveValue(spec.Arguments)!;

    /// <summary>How many lines a record file had when the program was last started.</summary>
    public int LinesAtStart(string path) => _linesAtStart.GetValueOrDefault(path);

    public static void Require(IReadOnlyList<string> failures)
    {
        if (failures.Count > 0)
        {
            throw new StepFailedException(string.Join("; ", failures));
        }
    }

    private async Task StepAsync(StepSpec spec, Func<Task<(string? Proof, ToolReply? Reply)>> action)
    {
        Plan.Add(spec);

        if (_run is null)
        {
            return;
        }

        var number = Plan.Count;
        Log($"{number}. {spec.Tool} {Json.Write(spec.Arguments)}");

        if (spec.Expect.Length > 0)
        {
            Log($"   expect: {spec.Expect}");
        }

        try
        {
            if (BeforeStep is not null)
            {
                await BeforeStep(number, spec);
            }

            if (IndependentCheck is not null)
            {
                await IndependentCheck.BeforeStep(number, spec);
            }

            var (proof, reply) = await action();

            Results.Add(
                new StepResult(
                    number,
                    spec.Tool,
                    spec.Tool == StepSpec.Fixture && proof is null ? "done" : "pass",
                    proof ?? ""));

            if (reply is not null && spec.Checks?.Contains("ok") == true)
            {
                ProvenTools.Add(spec.Tool);
            }

            if (IndependentCheck is not null)
            {
                await IndependentCheck.AfterStep(number, spec, reply);
            }
        }
        catch (Exception exception)
        {
            Results.Add(new StepResult(number, spec.Tool, "fail", exception.Message));
            Log($"   FAIL: {exception.Message}");

            throw;
        }
    }

    private async Task<ToolReply> ExecuteAsync(StepSpec spec)
    {
        if (spec.Checks is not { Length: > 0 } checks)
        {
            throw new StepFailedException("The step has no check.");
        }

        var arguments = ResolveArguments(spec);
        await PrepareAsync(spec.Tool, arguments);

        var poll = checks
            .Where(check => check.StartsWith("poll:", StringComparison.Ordinal))
            .Select(check => TimeSpan.FromSeconds(double.Parse(check[5..], CultureInfo.InvariantCulture)))
            .FirstOrDefault();

        var clock = Stopwatch.StartNew();

        while (true)
        {
            var reply = await SendAsync(spec, arguments);
            Log($"   -> {reply}");

            if (AfterCall is not null)
            {
                await AfterCall(spec.Tool);
            }

            var (captured, failures) = await ReadCapturesAsync(spec, reply);

            // A check compares with the values from before this step.
            failures.AddRange(ReplyCheck.Evaluate(checks, reply.Succeeded, reply.Text, text => Resolve(text, name =>
                !IsCaptured(name) && captured.TryGetValue(name, out var own) ? own : Lookup(name))));

            if (failures.Count > 0 && clock.Elapsed < poll)
            {
                await Task.Delay(500);
                continue;
            }

            Calls.Add(new CompletedCall(spec.Tool, arguments, reply));
            Require(failures);

            foreach (var (name, value) in captured)
            {
                Values[name] = value;
                Log($"   captured {name} = {AsText(value)}");
            }

            if (spec.Tool == "tracepoint_data" && reply.Succeeded)
            {
                TraceReads.Add(await MergePagesAsync(arguments, reply));
            }

            return reply;
        }
    }

    private async Task PrepareAsync(string tool, Dictionary<string, object?> arguments)
    {
        if (tool is "debug_start" or "debug_restart")
        {
            // The next ready record has to come from the process this starts.
            Program.MarkKnown();

            if (Program == Run.Console)
            {
                Program.CreateGate();
            }

            _linesAtStart = Directory.EnumerateDirectories(Run.Files.Root)
                .SelectMany(folder => Directory.EnumerateFiles(folder, "oracle-*.jsonl"))
                .ToDictionary(
                    path => path,
                    path => RecordFile.Lines(path).Length,
                    StringComparer.OrdinalIgnoreCase);
        }

        if (tool == "exception_settings_set" && arguments.GetString("exceptionName") is { } exception)
        {
            await Run.Cleanup.RememberExceptionSettingAsync(exception);
        }

        if (tool == "project_add_file"
            && arguments.GetString("filePath") is { } added
            && Run.Files.PathOf(added) is var path
            && !File.Exists(path))
        {
            // The tool adds an existing file.
            await File.WriteAllTextAsync(
                path,
                "namespace QaConsole { internal static class QaAddedByHarness { } }\r\n");

            Run.Cleanup.DeleteLater(path);
        }

        // Tracepoint files are appended to. Start each from empty once per case, so an earlier attempt's lines never
        // count.
        foreach (var file in arguments.Values
            .OfType<string>()
            .Where(value =>
                value.EndsWith(".jsonl", StringComparison.OrdinalIgnoreCase) && Path.IsPathFullyQualified(value))
            .Select(Path.GetFullPath))
        {
            var inRun =
                file.StartsWith(Run.Evidence.Root, StringComparison.OrdinalIgnoreCase)
                    && !file.StartsWith(Run.Files.Root, StringComparison.OrdinalIgnoreCase);

            if (inRun && _emptiedFiles.Add(file))
            {
                File.Delete(file);
            }
        }
    }

    private async Task<ToolReply> SendAsync(StepSpec spec, Dictionary<string, object?> arguments)
    {
        // The cases of the dialog suite open dialogs on purpose and answer them themselves.
        Client.RecoverDialogs = !spec.ExpectsDialog && _suite != "S16";

        try
        {
            var reply = await Client.CallAsync(spec.Tool, arguments, spec.Route);

            if (!reply.Succeeded && !Client.Inventory.IsReadOnly(spec.Tool)
                && (reply.Text.StartsWith(ToolReply.TransportPrefix, StringComparison.Ordinal)
                    || reply.Text.Contains("operation_timed_out")
                    || reply.Text.Contains("did not respond within")))
            {
                throw new StepFailedException($"Whether {spec.Tool} took effect is unknown, and it was not sent "
                    + $"again: {reply.Short()}");
            }

            // A navigation may destroy the page a script runs in. The case allows three attempts.
            for (var retry = 0; retry < 2
                && spec.Tool == "web_js_execute"
                && !reply.Succeeded
                && Regex.IsMatch(reply.Text, "(?i)context|destroyed|navigat"); retry++)
            {
                await Task.Delay(500);
                reply = await Client.CallAsync(spec.Tool, arguments);
            }

            if (spec.Tool == "debug_status"
                && arguments.GetString("operationId") is { } operation
                && spec.Checks!.Any(EndedOperation().IsMatch))
            {
                reply = await Client.WaitForOperationAsync(operation, arguments, reply);
            }

            if (spec.Selection is { } selection && !await Wait.UntilAsync(async () =>
                {
                    if (!reply.Succeeded || Capture.BySelection(reply.Json, selection) is not null)
                    {
                        return true;
                    }

                    reply = await Client.CallAsync(spec.Tool, arguments);

                    return false;
                }, TimeSpan.FromSeconds(30)))
            {
                throw new StepFailedException($"No object with {selection.Property} '{selection.Value}' appeared in "
                    + "the reply.");
            }

            return reply;
        }
        finally
        {
            Client.RecoverDialogs = true;
        }
    }

    private async Task<(Dictionary<string, object?> Values, List<string> Failures)> ReadCapturesAsync(
        StepSpec spec,
        ToolReply reply)
    {
        var values = new Dictionary<string, object?>();
        var failures = new List<string>();

        var named = spec.Captures
            .Where(text => text.Contains('='))
            .Select(text => text.Split('=', 2)[0])
            .ToHashSet();

        foreach (var capture in spec.Captures)
        {
            if (capture.Split('=', 2) is [var name, var path])
            {
                var value = path.StartsWith('@')
                    ? values.GetValueOrDefault(path[1..]) ?? Values.GetValueOrDefault(path[1..])
                    : Capture.ByPath(reply.Text, Resolve(path));

                if (value is null)
                {
                    failures.Add($"capture {capture}: no value");
                }
                else
                {
                    values[name] = value;
                }
            }
            else if (!named.Contains(capture))
            {
                var value = capture.EndsWith("Length", StringComparison.Ordinal) ? (long)reply.Text.Length
                    : spec.Selection?.Capture == capture ? Capture.BySelection(reply.Json, spec.Selection)
                    : Capture.ByName(reply.Json, capture, Run.Bindings.Find(Fixture, "workerThread") as string ?? "");

                if (value is null && capture == "processId" && spec.Tool.StartsWith("debug_", StringComparison.Ordinal))
                {
                    // Compact debugger replies leave the PID out.
                    value =
                        (await Client.CallAsync(new ProcessListDebugged())).Value.Items().FirstOrDefault().Get("id");
                }

                if (value is not null)
                {
                    values[capture] = value;
                }
                else if (reply.Succeeded)
                {
                    failures.Add($"capture {capture}: not in the reply");
                }
            }
        }

        return (values, failures);
    }

    /// <summary>
    /// A full read is followed page by page, so that a comparison sees every record. A case that tests paging states
    /// its own pages.
    /// </summary>
    private async Task<object?> MergePagesAsync(Dictionary<string, object?> arguments, ToolReply reply)
    {
        if (reply.Value is not Dictionary<string, object?> first)
        {
            return reply.Value;
        }

        var records = first.Items("records").ToList();
        object? page = first;

        while (arguments.GetInteger("maxRecords") == 500
            && !arguments.ContainsKey("afterSequence")
            && page.IsTrue("hasMore"))
        {
            var next = new Dictionary<string, object?>(arguments) { ["afterSequence"] = page.Get("nextSequence") };
            page = (await Client.CallAsync("tracepoint_data", next)).Require("tracepoint_data");

            if (page.Items("records").Count == 0)
            {
                break;
            }

            records.AddRange(page.Items("records"));
        }

        return new Dictionary<string, object?>(first)
        {
            ["records"] = records,
            ["nextSequence"] = page.Get("nextSequence")
        };
    }

    private bool IsCaptured(string name) => Values.ContainsKey(name);

    private object? Lookup(string name)
    {
        var value = name switch
        {
            _ when Values.TryGetValue(name, out var captured) => captured,
            "case.group" => Group,
            "run.root" => Run.Evidence.Root,
            "run.pipe" => Run.Settings.PipeName,
            "run.sessionId" or "run.sessionA" => Run.Main.SessionId,
            "run.sessionB" => Run.Second?.SessionId,
            "run.cdpEndpoint" => Run.Web.DebuggingEndpoint,
            "run.visualStudio.pid" => (long)Run.Main.Identity.Id,
            "run.line" => Run.Settings.LineWord,
            "run.buildPane" => Run.Settings.NameOf("Build"),
            "run.debugPane" => Run.Settings.NameOf("Debug"),
            "run.solutionExplorer" => Run.Settings.NameOf("Solution Explorer"),
            "run.errorList" => Run.Settings.NameOf("Error List"),
            "run.outputWindow" => Run.Settings.NameOf("Output"),
            "run.endpoints.mcp" => Run.Settings.Endpoint.AbsoluteUri,
            "run.toolCounts.mcp" => (long)Client.Inventory.Tools.Values.Count(info => !info.IsWeb),
            "run.toolCounts.mcpWu" => (long)Client.Inventory.Tools.Values.Count(info => info.IsWeb),
            _ when name.StartsWith("fx.", StringComparison.Ordinal) => Run.Bindings.Find(Fixture, name[3..]),
            _ when name.StartsWith("nsha:file:", StringComparison.Ordinal) => ReplyCheck.NormalizedSha256(
                SharedFile.ReadAllText(Run.Files.PathOf(name["nsha:file:".Length..]))),
            _ when name.StartsWith("nsha:", StringComparison.Ordinal) => Values.TryGetValue(name[5..], out var source)
                ? ReplyCheck.NormalizedSha256(AsText(source))
                : null,
            _ => null,
        };

        return value ?? throw new StepFailedException($"${{{name}}} has no value.");
    }

    private static string AsText(object? value) => value as string ?? JsonValue.Text(value);
}
