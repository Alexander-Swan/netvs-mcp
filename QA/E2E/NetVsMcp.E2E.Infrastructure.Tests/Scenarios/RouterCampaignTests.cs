namespace NetVsMcp.E2E.Infrastructure.Tests.Scenarios;

/// <summary>What the router campaigns need, start and accept. No Visual Studio is started here.</summary>
public sealed class RouterCampaignTests : OfflineRun
{
    private static object? PerformanceRun(
        double p95 = 20,
        double rate = 100,
        string machine = "M",
        string tool = "solution_info",
        int failures = 0) => Json.From(new
    {
        failure = (string?)null, cleanupComplete = true, options = new
        {
            Mode = "Performance",
            MachineId = machine,
            InstanceCount = 1,
            ReaderCount = 4
        },
        metrics = new
        {
            failures,
            successfulRequestsPerSecond = rate,
            groups = new[] { new { Phase = "measurement", Route = "local", Tool = tool, p95Ms = p95 } }
        },
    });

    private static object?[] Three(
        double p95 = 20,
        double rate = 100) =>
        [PerformanceRun(p95 / 2, rate / 2), PerformanceRun(p95, rate), PerformanceRun(p95 * 3, rate * 3)];

    [Fact]
    public async Task ReleaseCasesAreBlockedWithoutTheirOptIn()
    {
        var variables = new Dictionary<string, string?>();

        Task<string?> Judge() => RunCaseAsync(
            async test =>
            {
                var target =
                    await RouterCampaign.ReleaseTargetAsync(test.Run, name => variables.GetValueOrDefault(name));

                await new RouterCampaign(new ContractSteps(test), target).TransferTheRole();
            },
            id: "S22-001");

        Assert.Contains(RunSettings.ReleaseVariable + "=1", await Judge());
        variables[RunSettings.ReleaseVariable] = "1";
        Assert.Contains(RunSettings.ReleaseVsixVariable, await Judge());
        variables[RunSettings.ReleaseVsixVariable] = Environment.ProcessPath;

        string[] refused = ["http://example.com:5050/mcp", "http://127.0.0.1:5050/", Run.Settings.Endpoint.AbsoluteUri];

        foreach (var endpoint in refused)
        {
            variables[RunSettings.ReleaseEndpointVariable] = endpoint;
            Assert.Contains("not the loopback", await Judge());
        }

        Assert.All(Ledger, record => Assert.Equal(CaseStatus.Blocked, record.GetString("status")));
        Assert.False(Directory.Exists(Run.Evidence.PathOf("router")));
    }

    [Fact]
    public async Task TheDriverPassesItsSelfTestsAndReadsTheOptions()
    {
        var driver = await RouterCampaign.PrepareAsync(Run);

        // An unknown mode is refused before anything is contacted, so the driver has read and checked the file.
        async Task<ProcessResult> Start(RouterTarget target, string mode)
        {
            var options = Run.Evidence.PathOf($"options-{Guid.NewGuid():N}.json");

            await File.WriteAllTextAsync(
                options,
                Json.Write(
                    RouterCampaign.Options(new RouterLoad(mode, 1), target, Run.Evidence.Root, driver, ("1", "2"))),
                TestContext.Current.CancellationToken);

            return await ProcessRunner.RunAsync("dotnet", [driver, options]);
        }

        var debug = new RouterTarget(
        "Debug",
        new Uri("http://127.0.0.1:1/mcp"),
        "netvs-mcp-debug-none",
        "none.exe",
        "OfflineQa",
        "");

        var refused = await Start(debug, "NoSuchMode");
        Assert.True(refused.ExitCode != 0 && refused.Output.Contains("Unknown QA mode"), refused.Output);
        // The two builds never mix.
        Assert.Contains("Debug pipe", (await Start(debug with { Configuration = "Release" }, "Reliability")).Output);
        Assert.Contains("hive suffix", (await Start(debug with { RootSuffix = "" }, "Reliability")).Output);

        // A Release build may be in a test hive too, so only the mode is wrong here.
        var release = debug with { Configuration = "Release", PipeName = "netvs-mcp-none" };
        Assert.Contains("Unknown QA mode", (await Start(release, "NoSuchMode")).Output);
    }

    [Theory]
    [InlineData("{}", 0, null)]
    [InlineData("{}", 1, "ended with 1")]
    [InlineData("""{"failure":"it broke"}""", 1, "it broke")]
    [InlineData("""{"cleanupComplete":false}""", 0, "was left")]
    [InlineData("""{"mismatches":1}""", 0, "wrong instance")]
    [InlineData("""{"unexpectedErrors":2}""", 0, "2 calls failed")]
    [InlineData("""{"successes":0}""", 0, "no call succeeded")]
    [InlineData("""{"longestOutageMs":10000.5}""", 0, "away for")]
    public void ACycleIsJudgedByItsResult(string change, int exitCode, string? expected)
    {
        var result = Json.Arguments(
            new
            {
                failure = (string?)null,
                cleanupComplete = true,
                mismatches = 0,
                unexpectedErrors = 0,
                successes = 5,
                longestOutageMs = 9_999.5
            });

        foreach (var (key, value) in (Dictionary<string, object?>)JsonValue.ParseOrText(change)!)
        {
            result[key] = value;
        }

        var file = Run.Evidence.PathOf("results.json");
        File.WriteAllText(file, Json.Write(result));
        var problem = RouterCampaign.Judge(exitCode, file);

        if (expected is null)
        {
            Assert.Null(problem);
        }
        else
        {
            Assert.Contains(expected, problem);
        }

        Assert.Contains("without a result", RouterCampaign.Judge(0, file + "x"));
    }

    private static List<object?> Churn()
    {
        var events = new List<object?>();
        void Add(string phase, string kind, object data) => events.Add(Json.From(new { phase, kind, data }));

        foreach (var id in new[] { 1, 2 })
        {
            Add("startup", "start", new { Id = id });
        }

        Add("startup", "ready", new { owner = 1, sessions = 2 });

        foreach (var id in new[] { 3, 4, 5 })
        {
            Add("join-during-churn", "start", new { Id = id });
        }

        Add("join-during-churn", "ready", new { owner = 3, sessions = 5 });
        Add("kill-current-master", "close", new { pid = 3, crash = true });
        Add("kill-current-master", "ready", new { owner = 1, sessions = 4 });
        const string Staggered = "staggered-master-and-followers-close";

        foreach (var (pid, crash) in new[] { (1, false), (2, false), (4, true) })
        {
            Add(Staggered, "close", new { pid, crash });
        }

        Add(Staggered, "ready", new { owner = 5, sessions = 1 });
        Add("steady-after-churn", "ready", new { owner = 5, sessions = 1 });

        return events;
    }

    [Fact]
    public void ChurnIsJudgedByTheOrderOfItsEvents()
    {
        Assert.Empty(RouterCampaign.JudgeChurn(Churn()));
        // One session too many, a router that has ended, a missing join and no confirmed survivor.
        var events = Churn();

        events[^1] =
            Json.From(new { phase = "steady-after-churn", kind = "ready", data = new { owner = 5, sessions = 2 } });

        Assert.Contains("2 sessions for 1 instances", Assert.Single(RouterCampaign.JudgeChurn(events)));

        events[^1] =
            Json.From(new { phase = "steady-after-churn", kind = "ready", data = new { owner = 4, sessions = 1 } });

        Assert.Contains("not a living instance", Assert.Single(RouterCampaign.JudgeChurn(events)));
        Assert.Contains("not confirmed", Assert.Single(RouterCampaign.JudgeChurn(Churn()[..^1])));

        Assert.Contains(
            RouterCampaign.JudgeChurn(Churn()[1..]),
            path => path.Contains("instances were left") || path.Contains("sessions for"));

        Assert.NotEmpty(RouterCampaign.JudgeChurn([]));
    }

    [Fact]
    public void GrowthCountsOnlyWhenItIsLargeInBothWays()
    {
        const long Mib = 1024 * 1024;

        void Sample(int pid, int second, long bytes, int handles, string phase = "measurement") =>
            Run.Evidence.Append(
                "resources.jsonl",
                new { utc = DateTime.UnixEpoch.AddSeconds(second), phase, pid, privateBytes = bytes, handles });

        // The warm-up does not count.
        Sample(1, 0, 1, 1, "warmup");

        foreach (var (pid, minutes, bytes, handles) in new[]
        {
            (1, 30, 170, 1000),
            (2, 30, 160, 1200),
            (3, 30, 100, 1201),
            (4, 29, 900, 9000),
            (5, 30, 100, 1000)
        })
        {
            Sample(pid, 60, 100 * Mib, 1000);
            Sample(pid, 60 + minutes * 60, bytes * Mib, handles);
        }

        Assert.Equal(
            [(1L, true), (2L, false), (3L, true), (4L, false), (5L, false)],
            RouterCampaign.Growth(Run.Evidence.Root).Select(growth => (growth.ProcessId, growth.Exceeded)));
    }

    [Fact]
    public void MediansAreComparedWithinTheirBudgets()
    {
        Assert.Empty(RouterCampaign.Compare(Three(), Three()));
        // Worse by 50% but only by 10 ms, then by more.
        Assert.Empty(RouterCampaign.Compare(Three(), Three(p95: 30)));
        Assert.Contains("p95 went from 20.0 to 31.0", Assert.Single(RouterCampaign.Compare(Three(), Three(p95: 31))));
        Assert.Empty(RouterCampaign.Compare(Three(), Three(rate: 80)));
        Assert.Contains("throughput", Assert.Single(RouterCampaign.Compare(Three(), Three(rate: 79))));
    }

    [Fact]
    public void OnlyCompleteRunsOfOneProfileAreCompared()
    {
        Assert.Throws<BlockedException>(() => RouterCampaign.Compare(Three()[..2], Three()));

        foreach (var other in new[]
        {
            PerformanceRun(machine: "other"),
            PerformanceRun(tool: "document_read"),
            PerformanceRun(failures: 1)
        })
        {
            Assert.Throws<BlockedException>(() => RouterCampaign.Compare(Three(), [.. Three()[..2], other]));
        }
    }

    [Fact]
    public void DatabaseErrorsInLogsAreCounted()
    {
        var logs = Directory.CreateDirectory(Run.Evidence.PathOf("product-logs")).FullName;

        File.WriteAllLines(
            Path.Combine(logs, "a.log"),
            ["fine", "SQLite Error 5: 'database is locked'.", "SQLITE_BUSY", "the file is locked"]);

        Assert.Equal([2], RouterCampaign.CountDatabaseErrors(logs).Values);
        Assert.Empty(RouterCampaign.CountDatabaseErrors(logs + "-none"));
    }
}
