using NetVsMcp.E2E.Infrastructure.Tools;
using System.Net.Http.Headers;

namespace NetVsMcp.E2E.Infrastructure.Scenarios;

/// <summary>
/// Timed workflows, payload sizes and startup. The performance cases judge the times; a wrong reply only makes their
/// measurement invalid. The functional cases go through the same payloads and startup once and fail for wrong data.
/// </summary>
internal sealed class Measurements(ContractSteps test)
{
    private readonly string _folder = Directory.CreateDirectory(test.Run.Evidence.PathOf("perf")).FullName;
    private readonly List<string> _problems = [];

    internal IReadOnlyList<string> Problems => _problems;

    private string Program => test.Run.Files.PathOf((string)test.Fx("program"));

    // --- S21-002

    /// <summary>Times each step of six workflows, three rounds each.</summary>
    public async Task TimeWorkflows()
    {
        const int Rounds = 3;

        var rows = new List<WorkflowStep>();
        var original = SharedFile.ReadAllBytes(Program);
        var application = await test.Run.Programs.StartAsync("QaWinForms");

        for (var number = 1; number <= Rounds; number++)
        {
            var round = new WorkflowRound(test, number, rows);

            await TimeOpenAndSearch(round);
            await TimeEditBuildAndTest(round, original);
            await TimeDebugging(round);
            await TimeDesktop(round, application.Id);
            await TimeWeb(round);
        }

        foreach (var flow in rows.GroupBy(row => row.Flow))
        {
            test.Performance.Measure(
                $"{flow.Key}: whole workflow",
                TracepointLoad.Median(TotalsPerRound(flow)),
                "ms",
                noise: 50);

            foreach (var step in flow.GroupBy(row => row.Tool))
            {
                test.Performance.Measure(
                    $"{flow.Key}: {step.Key}",
                    TracepointLoad.Median(step.Select(row => row.Milliseconds)),
                    "ms",
                    noise: 20);
            }
        }

        test.Performance.Measure("timed calls", rows.Count, "calls");
        test.Performance.Judge(test);
    }

    private static IEnumerable<double> TotalsPerRound(IEnumerable<WorkflowStep> steps) =>
        steps
            .GroupBy(step => step.Round)
            .Select(round => round.Sum(step => step.Milliseconds));

    private async Task TimeOpenAndSearch(WorkflowRound round)
    {
        await test.Ok(new SolutionClose());
        await round.Timed("open", "solution_open", "", new { path = test.Run.Files.MainSolution });
        await round.Timed("open", "solution_overview", "QaConsole");
        await round.Timed("search", "find_in_files", "Program.cs", new { query = "IShape" });

        await round.Timed(
            "search",
            "code_find_references",
            "Program.cs",
            new { documentPath = Program, line = test.Fx("declLine"), column = test.Fx("declColumn") });
    }

    private async Task TimeEditBuildAndTest(WorkflowRound round, byte[] original)
    {
        const string Flow = "edit-build-test";

        var line = test.Fx("editLine");
        var comment = $"// round {round.Number}";

        var preview = await round.Timed(
            Flow,
            "edit_preview",
            "",
            new
            {
                operation = "replace",
                path = Program,
                startLine = line,
                startColumn = 1,
                endLine = line,
                endColumn = 1,
                text = comment + "\n",
            });

        var editId = preview.Value.GetString("editId") ?? preview.Value.Get("pendingEdit").GetString("editId");
        await round.Timed(Flow, "edit_approve", "", new { editId, saveAfterApply = true });

        var text = await SharedFile.ReadAllTextAsync(Program);
        test.Check(text.Contains(comment), "The edit is on disk.");

        await round.Timed(Flow, "build_solution", "completed", new { waitForBuildToFinish = true });
        await round.Timed(Flow, "test_run_and_get_results", "", new { projectName = "QaTests" });

        await test.Ok(new DocumentClose(Program, "Discard", allowDirtyDiscard: true));
        await File.WriteAllBytesAsync(Program, original);
    }

    private async Task TimeDebugging(WorkflowRound round)
    {
        await test.Ok(new StartupProjectSet("QaConsole"));
        await test.Ok(new BreakpointSet(Program, test.FixtureLine("debugLine"), groupName: test.Group));

        await round.Timed("debug", "debug_start", "");
        await round.Timed("debug", "debug_wait_for_break", "Program.cs", new { timeoutSeconds = 60 });

        for (var step = 0; step < 5; step++)
        {
            await round.Timed("debug", "debug_step", "", new { stepKind = "Over" });
        }

        await round.Timed("debug", "debug_get_locals", "counter");
        await round.Timed("debug", "debug_restart", "");

        await test.Ok(new DebugWaitForBreak(timeoutSeconds: 60));
        await test.Ok(new DebugStop());
        await test.Ok(new BreakpointGroupRemove(test.Group));
    }

    private static async Task TimeDesktop(WorkflowRound round, int processId)
    {
        var target = $"{processId}";

        await round.Timed("ui", "ui_snapshot", "QA WinForms Fixture", new { target });
        await round.Timed("ui", "ui_click", "", new { selector = "id=CountButton", target });
    }

    private async Task TimeWeb(WorkflowRound round)
    {
        const string Page = "http://127.0.0.1:5185/";

        var counter = new { selector = "#counter" };

        await test.Run.Web.OpenAsync(Page);
        await round.Timed("web", "web_connect", "", new { target = test.Run.Web.DebuggingEndpoint, url = Page });

        await test.WaitFor(
            "the page to load",
            async () =>
            {
                var reply = await test.Reply("web_dom_query", counter);

                return reply.Text.Contains("\"matchCount\":\"0\"") ? null : reply;
            },
            seconds: 15);

        await round.Timed("web", "web_dom_query", "counter", counter);
        await round.Timed("web", "web_element_click", "true", new { selector = "#increment" });
        await test.Ok(new WebDisconnect());
    }

    private sealed record WorkflowStep(string Flow, string Tool, int Round, double Milliseconds);

    /// <summary>One pass through all workflows. Every timed call is checked and recorded.</summary>
    private sealed class WorkflowRound(ContractSteps test, int number, List<WorkflowStep> rows)
    {
        public int Number => number;

        public async Task<ToolReply> Timed(string flow, string tool, string contains, object? arguments = null)
        {
            var reply = await test.Reply(tool, arguments ?? new { });
            test.Check(reply.Text.Contains(contains), $"{flow} round {number}: {tool} returned what was expected.");
            rows.Add(new WorkflowStep(flow, tool, number, reply.Milliseconds));

            test.Run.Evidence.Append(
                "perf/workflows.jsonl",
                new
                {
                    @case = test.Id,
                    workflow = flow,
                    round = number,
                    step = tool,
                    ms = reply.Milliseconds,
                    ok = true,
                });

            return reply;
        }
    }

    // --- S21-003 and S21-005

    /// <summary>S21-005: every size arrives completely, or the reply says that it is cut.</summary>
    public Task ReadCompletePayloads() => ReadPayloadsAsync(repeat: RunSettings.LongEnabled);

    /// <summary>S21-003: the time of a call for every size, from repeated calls.</summary>
    public async Task ReadGrowingPayloads()
    {
        await ReadPayloadsAsync(repeat: true);
        test.Performance.Judge(test);
    }

    /// <summary>Reads every size completely and compares it with its source.</summary>
    private async Task ReadPayloadsAsync(bool repeat)
    {
        test.Client.Connection.RecordReplies = false;

        try
        {
            await ReadDocumentsAsync(repeat);
            await FindManyAsync(repeat);
            await EvaluateManyAsync(repeat);
            await ReadTracepointPagesAsync(repeat);
        }
        finally
        {
            test.Client.Connection.RecordReplies = true;
        }

        test.Check(
            _problems.Count == 0,
            _problems.Count == 0 ? "Nothing was cut without saying so." : string.Join("; ", _problems));
    }

    private async Task ReadDocumentsAsync(bool repeat)
    {
        foreach (var (name, size, rounds) in new[]
        {
            ("1 KB", 1_000, 20),
            ("1 MB", 1_000_000, 3),
            ("10 MB", 10_000_000, 1)
        })
        {
            var path = Path.Combine(_folder, $"doc-{size}.txt");
            var text = string.Concat(Enumerable.Range(0, size / 50).Select(i => $"{i:D8} ".PadRight(49, 'd') + "\n"));
            await File.WriteAllTextAsync(path, text);
            var (replies, pages) = (new List<ToolReply>(), 0);

            for (var round = 0; round < (repeat ? rounds : 1); round++)
            {
                var read = new StringBuilder();
                object from = new { };

                for (pages = 1; ; pages++)
                {
                    var reply = await test.Reply("document_read", new { path }, from);
                    replies.Add(reply);
                    read.Append(reply.Value.GetString("text"));

                    // "truncated" also marks a page that is not the whole document; only this says there is more.
                    if (reply.Value.Get("nextLine") is not { } startLine)
                    {
                        break;
                    }

                    from = new { startLine, startColumn = reply.Value.Get("nextColumn") };
                }

                test.Performance.Count("characters of documents", text.Length, read.Length);

                if (!read.Equals(text))
                {
                    _problems.Add($"document of {name}: the pages differ from the file");
                }
            }

            Note($"document_read {name}", replies, new { pagesPerRead = pages });
            // Reading does not open the file, so there is normally nothing to close and the tool says so.
            await test.Try(new DocumentClose(path, "Discard", allowDirtyDiscard: true));
        }
    }

    private async Task FindManyAsync(bool repeat)
    {
        var folder = Directory.CreateDirectory(Path.Combine(_folder, "find")).FullName;

        await File.WriteAllLinesAsync(
            Path.Combine(folder, "hits.txt"),
            Enumerable.Range(0, 10_000).Select(i => $"qa-scale-hit {i}"));

        foreach (var (maxResults, rounds) in new[] { (10, 20), (1_000, 20), (10_000, 5) })
        {
            var replies = new List<ToolReply>();

            for (var i = 0; i < (repeat ? rounds : 1); i++)
            {
                replies.Add(await test.Try(new FindInFiles("qa-scale-hit", folder, maxResults: maxResults)));
            }

            var last = replies[^1];
            var hits = last.Succeeded ? Regex.Count(last.Text, @"hits\.txt:") : 0;
            var flagged = last.Json.IsTrue("truncated") || last.Value.IsTrue("truncated");

            test.Performance.Count("search results", maxResults, hits);

            // A refused size is an answer as well; fewer hits without a flag is not.
            if (last.Succeeded && hits < maxResults && !flagged)
            {
                _problems.Add($"find_in_files {maxResults}: {hits} hits and no truncation flag");
            }

            Note(
                $"find_in_files {maxResults}",
                replies,
                new { hits, flagged, refusal = last.Succeeded ? null : last.Short() });
        }
    }

    private async Task EvaluateManyAsync(bool repeat)
    {
        await test.Ok(new StartupProjectSet("QaConsole"));
        await test.Ok(new BreakpointSet(Program, test.FixtureLine("debugLine"), groupName: test.Group));
        await test.Ok(new DebugStart());
        await test.WaitForBreak(60);

        foreach (var (count, rounds) in new[] { (1, 20), (50, 5), (200, 3) })
        {
            var replies = new List<ToolReply>();

            for (var i = 0; i < (repeat ? rounds : 1); i++)
            {
                replies.Add(await test.Try(new DebugEvalMany(
                    Enumerable.Range(0, count)
                        .Select(index => $"counter + {index}")
                        .ToArray(),
                    60_000)));
            }

            var last = replies[^1];

            long?[] values = last.Succeeded
                ? [.. Enumerable.Range(0, count).Select(index =>
                    long.TryParse(JsonValue.Text(last.Value.Get("results").Get($"counter + {index}")), out var value)
                        ? value
                        : (long?)null)]
                : [];

            test.Performance.Count("evaluated expressions", count, values.Count(value => value is not null));

            if (last.Succeeded
                && values.Where((otherValue, index) => otherValue is null || otherValue != values[0] + index).Any())
            {
                _problems.Add($"debug_eval_many {count}: not the expected series");
            }

            Note(
                $"debug_eval_many {count}",
                replies,
                new { values = values.Length, refusal = last.Succeeded ? null : last.Short() });
        }

        await test.Ok(new DebugStop());
        await test.Ok(new BreakpointGroupRemove(test.Group));
    }

    private async Task ReadTracepointPagesAsync(bool repeat)
    {
        var program = await DebuggedProgram.StartAsync(test);

        await test.Ok(new TracepointDataClear(all: true));

        foreach (var (name, message, visits) in new[]
        {
            // More than one page of 500.
            ("1 value", "{i}", repeat ? 1000 : 600),
            ("7 values", DebuggedProgram.SevenValues, repeat ? 500 : 50),
            ("20 values", DebuggedProgram.TwentyValues, repeat ? 500 : 50),
            ("1 KiB", new string('k', 1021) + "{i}", repeat ? 500 : 50),
            ("64 KiB", "{big64k}", repeat ? 100 : 10),
        })
        {
            await program.SetTracepoint("tpLine", message, test.Group);
            await program.RunAsync($"run {visits}");
            var (records, page) = await DebuggedProgram.ReadSettledAsync(test, test.Group, visits);

            test.Performance.Count("tracepoint records", visits, records.Count);

            if (records.Count != visits && page.Get("collectionError") is null)
            {
                _problems.Add($"tracepoint {name}: {records.Count} of {visits}");
            }

            if (name == "64 KiB" && records.Any(record => record.GetString("message")?.Length != 65_538))
            {
                _problems.Add("a 64 KiB message was cut without a flag");
            }

            foreach (var size in name == "1 value" ? [1, 100, 500] : new[] { 100 })
            {
                var replies = new List<ToolReply>();

                for (var i = 0; i < (!repeat ? 1 : name == "64 KiB" ? 3 : 20); i++)
                {
                    replies.Add(await test.Reply("tracepoint_data", new { groupName = test.Group, maxRecords = size }));
                }

                Note($"tracepoint_data {name}, page of {size}", replies, new { records = Math.Min(size, visits) });
            }

            await test.Ok(new TracepointRemove(groupName: test.Group));
            await test.Ok(new TracepointDataClear(all: true));
        }

        await program.ExitAsync();
    }

    private void Note(
        string name,
        List<ToolReply> replies,
        object details)
    {
        var times = replies.Select(reply => (double)reply.Milliseconds).ToArray();
        var bytes = replies.Max(reply => Encoding.UTF8.GetByteCount(reply.Text));

        test.Performance.Measure($"{name}: median", TracepointLoad.Median(times), "ms", noise: 20);
        test.Performance.Measure($"{name}: largest reply", bytes, "bytes");

        test.Run.Evidence.Append(
            "perf/payloads.jsonl",
            new
            {
                @case = test.Id,
                name,
                milliseconds = TracepointLoad.Quantiles(times),
                maxBytes = bytes,
                details,
            });
    }

    // --- S21-004 and S21-006

    /// <summary>S21-006: the Release test host starts, answers and ends.</summary>
    public async Task StartHost() => await StartHostsAsync(1);

    /// <summary>
    /// S21-004: starts the Release test host five times and measures from before the process starts until it serves the
    /// port, then the first and a repeated request.
    /// </summary>
    public async Task TimeColdStarts(string? baseline = null)
    {
        var starts = await StartHostsAsync(5);

        void Measure(string name, Func<HostStart, double> value, string unit = "ms", double noise = 20) =>
            test.Performance.Measure(name, TracepointLoad.Median(starts.Select(value)), unit, noise);

        Measure("start until the port is served", start => start.Ready);
        Measure("first initialize", start => start.Initialize);
        Measure("tools/list", start => start.ToolsList);
        Measure("repeated initialize", start => start.Repeated);
        Measure("private memory of the host", start => start.Memory, "MiB");

        test.Performance.Count("host starts", 5, starts.Count);
        test.Performance.Judge(test, visualStudio: false, baseline);
    }

    private sealed record HostStart(double Ready, double Initialize, double ToolsList, double Repeated, double Memory);

    private async Task<List<HostStart>> StartHostsAsync(int count)
    {
        var starts = new List<HostStart>();

        var host = Path.Combine(
            await UnitTests.BuildAsync(test.Run, "tests/NetVsMcp.Hosting.TestHost"),
            "NetVsMcp.Hosting.TestHost.exe");

        for (var number = 1; number <= count; number++)
        {
            var port = RouterSteps.FreePort();
            var folder = Directory.CreateDirectory(Path.Combine(_folder, $"startup-{number}")).FullName;
            var clock = Stopwatch.StartNew();

            using var process =
                Process.Start(
                    new ProcessStartInfo(host, [$"cold-{Guid.NewGuid():N}", $"{port}", folder])
                    {
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardInput = true,
                        RedirectStandardOutput = true
                    })!;

            try
            {
                async Task<string> ReadLine()
                {
                    using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(30));

                    return await process.StandardOutput.ReadLineAsync(limit.Token)
                        ?? throw new StepFailedException("The host ended while it started.");
                }

                test.Check(await ReadLine() == "started", $"Host {number} started.");

                while (true)
                {
                    await process.StandardInput.WriteLineAsync("status");
                    var status = await ReadLine();

                    if (status == "router")
                    {
                        break;
                    }

                    if (status.StartsWith("error:") || clock.Elapsed > TimeSpan.FromSeconds(30))
                    {
                        throw new StepFailedException($"The host did not become the router: {status}");
                    }

                    await Task.Delay(20);
                }

                var ready = clock.Elapsed.TotalMilliseconds;
                using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
                var initialize = await RequestAsync(http, port, "initialize");
                var tools = await RequestAsync(http, port, "tools/list");
                var warm = await RequestAsync(http, port, "initialize");
                process.Refresh();
                starts.Add(new HostStart(ready, initialize, tools, warm, process.PrivateMemorySize64 / 1048576.0));

                test.Run.Evidence.Append(
                    "perf/startup.jsonl",
                    new
                    {
                        @case = test.Id,
                        run = number,
                        startupMs = ready,
                        initializeMs = initialize,
                        toolsListMs = tools,
                        warmInitializeMs = warm
                    });
            }
            finally
            {
                if (!process.HasExited)
                {
                    await process.StandardInput.WriteLineAsync("exit");
                }

                if (!process.WaitForExit(15_000))
                {
                    process.Kill(entireProcessTree: true);

                    throw new StepFailedException("The host did not exit.");
                }
            }
        }

        return starts;
    }

    private async Task<double> RequestAsync(HttpClient http, int port, string method)
    {
        using var row = new HttpRequestMessage(HttpMethod.Post, $"http://127.0.0.1:{port}/mcp")
        {
            Content = new StringContent(
                Json.Write(
                    new
                    {
                        jsonrpc = "2.0",
                        id = 1,
                        method,
                        @params = new
                        {
                            protocolVersion = "2025-11-25",
                            capabilities = new { },
                            clientInfo = new { name = "e2e-cold", version = "1" }
                        }
                    }),
                Encoding.UTF8,
                "application/json"),
        };

        row.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        row.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));
        var clock = Stopwatch.StartNew();
        using var response = await http.SendAsync(row);
        var text = await response.Content.ReadAsStringAsync();
        var milliseconds = clock.Elapsed.TotalMilliseconds;

        test.Check(response.IsSuccessStatusCode && text.Contains("\"result\""), $"The host answered {method}.");

        return milliseconds;
    }
}
