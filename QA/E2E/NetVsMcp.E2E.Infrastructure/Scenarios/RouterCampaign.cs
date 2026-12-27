using System.Security.Cryptography;

namespace NetVsMcp.E2E.Infrastructure.Scenarios;

/// <summary>Where a campaign runs: the build under test and the Visual Studio profile it is installed in.</summary>
internal sealed record RouterTarget(
    string Configuration,
    Uri Endpoint,
    string PipeName,
    string IdePath,
    string RootSuffix,
    string VsixSha256);

/// <summary>
/// What the driver does in one campaign, see <c>QaOptions</c> in QA/harness/drivers/NetVsMcp.Router.Qa.
/// </summary>
internal sealed record RouterLoad(string Mode, int Cycles)
{
    public int Instances { get; init; } = 5;
    public int Readers { get; init; } = 6;
    public int DurationSeconds { get; init; } = 300;
    public int WarmupSeconds { get; init; } = 30;
    public int Handoffs { get; init; } = 80;
    public TimeSpan Timeout { get; init; } = TimeSpan.FromMinutes(30);
}

/// <summary>
/// Several Visual Studio instances under load while the router role moves between them. The existing driver starts and
/// ends its own instances and checks every reply against a marker only one instance has; here its results are judged.
/// </summary>
internal sealed class RouterCampaign(ContractSteps test, RouterTarget target)
{
    private const string DriverProject = "QA/harness/drivers/NetVsMcp.Router.Qa";
    private const double MaxOutageSeconds = 10;

    /// <summary>Two runs are comparable only when all of these agree.</summary>
    private static readonly string[] ProfileKeys =
    [
        "MachineId", "DriverSha256", "VsVersion", "OsVersion", "SdkVersion", "Workload", "InstanceCount", "ReaderCount",
        "DurationSeconds", "WarmupSeconds", "RequestDelayMs", "RequestTimeoutSeconds",
    ];

    private string? _driver;
    private (string VisualStudio, string Sdk) _versions;

    // --- targets

    /// <summary>
    /// The run's own build in its own hive. The run's main instance is the router before and after.
    /// </summary>
    public static RouterTarget OwnTarget(LiveRun run) =>
        new(
            run.Settings.Configuration,
            run.Settings.Endpoint,
            run.Settings.PipeName,
            run.Settings.IdePath,
            run.Settings.RootSuffix,
            run.Candidate.VsixSha256);

    /// <summary>
    /// The Release build installed in the user's normal profile. It starts and ends instances there and takes the
    /// router
    /// role from the ones that are open, so it needs an explicit opt-in.
    /// </summary>
    public static async Task<RouterTarget> ReleaseTargetAsync(LiveRun run, Func<string, string?>? variable = null)
    {
        variable ??= Environment.GetEnvironmentVariable;

        if (variable(RunSettings.ReleaseVariable) != "1")
        {
            throw new BlockedException("Release only: uses the normal Visual Studio profile and its open instances; "
                + $"set {RunSettings.ReleaseVariable}=1 to allow it.");
        }

        if (variable(RunSettings.ReleaseVsixVariable) is not { Length: > 0 } vsix || !File.Exists(vsix))
        {
            throw new BlockedException($"Set {RunSettings.ReleaseVsixVariable} to the Release VSIX that is installed "
                + "in the normal profile.");
        }

        var endpoint =
            new Uri(variable(RunSettings.ReleaseEndpointVariable) is { Length: > 0 } given
                ? given
                : "http://127.0.0.1:5050/mcp");

        if (endpoint.Scheme != "http"
            || !endpoint.IsLoopback
            || endpoint.AbsolutePath != "/mcp"
            || endpoint.Port == run.Settings.Endpoint.Port)
        {
            throw new BlockedException($"{endpoint} is not the loopback /mcp address of the Release build.");
        }

        var package = await ProcessRunner.RunAsync(
            "pwsh",
            [
                "-NoProfile",
                "-File",
                Path.Combine(RunSettings.Repository, @"scripts\verify-vsix-package.ps1"),
                "-VsixPath",
                vsix
            ]);

        if (package.ExitCode != 0)
        {
            throw new BlockedException("The Release VSIX is not a complete package: " + package.Output);
        }

        var candidate = Candidate.Verify(vsix, RunSettings.FindInstalledDll(""), "Release");

        if (!(await RouterSteps.HealthAsync(endpoint) ?? "").Contains("running"))
        {
            throw new BlockedException($"No Release build answers on {endpoint}.");
        }

        run.Evidence.WriteJson("release-candidate.json", candidate);

        return new RouterTarget(
            "Release",
            endpoint,
            RunSettings.PipeOf("Release"),
            run.Settings.IdePath,
            "",
            candidate.VsixSha256);
    }

    /// <summary>The build under test, or the Release build when that was asked for.</summary>
    public static async Task<RouterTarget> FunctionalTargetAsync(LiveRun run) =>
        Environment.GetEnvironmentVariable(RunSettings.ReleaseVariable) == "1"
            ? await ReleaseTargetAsync(run)
            : OwnTarget(run);

    // --- cases

    /// <summary>
    /// S21-001: 1, 2 and 5 instances under 1, 4, 8 and 16 readers, three times each, against an earlier run if there is
    /// one.
    /// </summary>
    public async Task MeasureThroughput()
    {
        var folder = Environment.GetEnvironmentVariable(RunSettings.RouterBaselineVariable);
        var baseline = string.IsNullOrEmpty(folder) ? [] : ReadResults(folder);

        if (!string.IsNullOrEmpty(folder) && baseline.Length == 0)
        {
            throw new BlockedException($"{folder} holds no performance results.");
        }

        var problems = new List<string>();
        var compared = 0;

        foreach (var instances in new[] { 1, 2, 5 })
        {
            foreach (var readers in new[] { 1, 4, 8, 16 })
            {
                var cell = $"{instances} instances, {readers} readers";

                var results = (await RunAsync(
                    $"perf-{instances}x{readers}",
                    new RouterLoad("Performance", 3) { Instances = instances, Readers = readers }))
                    .Select(path => Json.ReadFile(Path.Combine(path, "results.json")))
                    .ToArray();

                test.Run.Evidence.Append(
                    "perf/throughput.jsonl",
                    new
                    {
                        instances,
                        readers,
                        requestsPerSecond = TracepointLoad.Median(results.Select(Rate)),
                        groups = Groups(results[0]).Select(group =>
                            new { group = group, p95Ms = MedianP95(results, group) })
                    });

                test.Performance.Measure($"{cell}: rate", TracepointLoad.Median(results.Select(Rate)), "requests/s");

                foreach (var group in Groups(results[0]))
                {
                    test.Performance.Measure($"{cell}: {group}, p95", MedianP95(results, group), "ms");
                }

                var before = baseline
                    .Where(record =>
                        record.Get("options").GetInteger("InstanceCount") == instances
                            && record.Get("options").GetInteger("ReaderCount") == readers)
                    .ToArray();

                if (before.Length == 0)
                {
                    continue;
                }

                compared++;
                problems.AddRange(Compare(before, results).Select(path => $"{cell}: {path}"));
            }
        }

        if (compared < 12 && problems.Count == 0)
        {
            throw new BlockedException($"Measured, but not judged: no baseline for {12 - compared} of 12 cells. "
                + $"Set {RunSettings.RouterBaselineVariable} to the folder of an earlier run.");
        }

        test.Limit(
            problems.Count == 0,
            problems.Count == 0 ? "No regression in the 12 compared cells." : string.Join("; ", problems));
    }

    /// <summary>
    /// S22-001: four handoffs one after the other and 80 overlapping ones, then lost, crashed and joining instances.
    /// The long form does it 20 times. Otherwise S22-001 and S22-003 judge the same recorded load.
    /// </summary>
    public async Task TransferTheRole()
    {
        if (target.Configuration == "Debug" && !RunSettings.LongEnabled)
        {
            var load = await SharedLoadAsync();
            JudgeHandoffs(load.Cycle, 80);
            CheckDatabase(load.DatabaseErrorsBefore);

            return;
        }

        var before = CountDatabaseErrors(LogsFolder());

        foreach (var cycle in await RunAsync("reliability", new RouterLoad("Reliability", 20)))
        {
            JudgeHandoffs(cycle, 80);
        }

        CheckDatabase(before);
    }

    /// <summary>S22-002: closes the old or the new router 0 to 500 ms after a handoff.</summary>
    public async Task CloseAroundAHandoff()
    {
        var load = new RouterLoad("HandoffClose", RunSettings.LongEnabled ? 3 : 1);

        foreach (var cycle in await RunAsync("handoff-close", load))
        {
            var closed = Events(cycle)
                .Where(entry => entry.Is("close"))
                .Select(entry => entry.Get("data"))
                .ToArray();

            test.Check(
                closed.Length == 10
                    && closed.All(entry => !entry.IsTrue("crash"))
                    && new long[] { 0, 50, 200, 350, 500 }.All(duration =>
                        closed.Count(entry => entry.GetInteger("delay") == duration) == 2),
                "Ten instances quit normally within 12 s, two each at 0, 50, 200, 350 and 500 ms after a handoff.");
        }

        test.NotCovered("This mode of the driver does not kill the successor at 0, 80 and 220 ms; the Reliability "
            + "mode does, in S22-001 and S22-003.");
    }

    /// <summary>One load on the build under test, and what was there before and after it.</summary>
    private sealed record SharedLoad(
        string RecordedBy,
        string Cycle,
        Dictionary<string, int> DatabaseErrorsBefore,
        HashSet<string> SessionsBefore,
        HashSet<string> SessionsAfter,
        bool OthersStillRun);

    private static readonly Dictionary<LiveRun, Task<SharedLoad>> SharedLoads = [];

    /// <summary>
    /// Runs the load once per test run. Cases never overlap, so the first one that needs it records it. When it fails,
    /// it fails for every case that needs it.
    /// </summary>
    private async Task<SharedLoad> SharedLoadAsync()
    {
        if (!SharedLoads.TryGetValue(test.Run, out var recorded))
        {
            SharedLoads[test.Run] = recorded = RecordLoadAsync();
        }

        var load = await recorded;

        if (load.RecordedBy != test.Id)
        {
            test.Check(File.Exists(Path.Combine(load.Cycle, "results.json")), $"Judges the load of {load.RecordedBy}, "
                + $"in which every reply came from the right instance: {load.Cycle}");
        }

        return load;
    }

    private async Task<SharedLoad> RecordLoadAsync()
    {
        var errors = CountDatabaseErrors(LogsFolder());
        var before = await SessionsAsync();
        var cycle = (await RunAsync("churn", new RouterLoad("Reliability", 1))).Single();

        await test.Client.Connection.ResetAsync();
        HashSet<string> after = [];

        await Wait.UntilAsync(
            async () => before.SetEquals(after = await SessionsAsync()),
            TimeSpan.FromSeconds(30),
            TimeSpan.FromSeconds(1));

        var othersStillRun =
            ProcessFacts.IsRunning(test.Run.Main.Identity)
                && ProcessFacts.IsRunning(test.Run.Second!.Identity)
                && test.Run.OtherInstances.All(ProcessFacts.IsRunning);

        return new SharedLoad(test.Id, cycle, errors, before, after, othersStillRun);
    }

    /// <summary>
    /// S22-003: instances join while the role moves, then the router and followers end at different times, normally and
    /// by
    /// force. Runs with the run's own Debug build in its own hive; the run's two instances are the pre-existing
    /// sessions.
    /// </summary>
    public async Task JoinAndLeaveDuringChurn()
    {
        var load = await SharedLoadAsync();
        var (cycle, before) = (load.Cycle, load.SessionsBefore);
        var problems = JudgeChurn(Events(cycle));

        test.Check(
            problems.Count == 0,
            problems.Count == 0
                ? "Three instances joined during handoffs, router and followers ended staggered, one was left as the "
                    + "router, and the number of sessions was right each time."
                : string.Join("; ", problems));

        var known = Json.ReadFile(Path.Combine(cycle, "baseline-sessions.json")).Get("Status").Items("Sessions")
            .Select(session => session.Get("Session").GetString("SessionId")!)
            .ToHashSet();

        test.Check(
            known.SetEquals(before),
            $"The driver found the sessions that were there before: {string.Join(", ", before)}.");

        test.Check(
            before.SetEquals(load.SessionsAfter),
            $"Exactly the earlier sessions are left: {string.Join(", ", load.SessionsAfter)}.");

        test.Check(load.OthersStillRun, "Every Visual Studio that ran before is still running.");

        test.Check(
            Json.ReadFile(Path.Combine(cycle, "results.json")).IsTrue("ownershipRestored"),
            "The original router has the role again.");
    }

    /// <summary>S22-004: four hours of reads with a handoff every minute.</summary>
    public async Task Soak()
    {
        var before = CountDatabaseErrors(LogsFolder());

        var cycle = (await RunAsync(
            "soak",
            new RouterLoad("Soak", 1) { DurationSeconds = 14_400, Timeout = TimeSpan.FromMinutes(250) })).Single();

        var growth = Growth(cycle);
        test.Run.Evidence.WriteJson("perf/s22-004-resources.json", growth);

        foreach (var sample in growth)
        {
            test.Performance.Measure($"process {sample.ProcessId}: memory growth", sample.Bytes / 1048576.0, "MiB");
            test.Performance.Measure($"process {sample.ProcessId}: handle growth", sample.Handles, "handles");
        }

        test.Check(
            growth.Count == 5 && growth.All(sample => sample.Seconds >= 1800),
            $"{growth.Count} instances were measured long enough.");

        // Wrong data makes the measurement invalid, so it is looked at first.
        CheckDatabase(before);

        test.Limit(
            !growth.Any(sample => sample.Exceeded),
            "No instance grew by more than 20% and 64 MiB, or 20% and 50 handles: "
                + string.Join(
                    "; ",
                    growth.Select(sample =>
                        $"{sample.ProcessId} {sample.Bytes / 1048576} MiB, {sample.Handles} handles")));
    }

    /// <summary>The build logged no busy database since then, and its database is intact.</summary>
    private void CheckDatabase(Dictionary<string, int> before)
    {
        var logs = LogsFolder();

        var added = CountDatabaseErrors(logs)
            .Where(error => error.Value > before.GetValueOrDefault(error.Key))
            .Select(error => error.Key)
            .ToArray();

        test.Check(
            Directory.Exists(logs) && added.Length == 0,
            $"No log in {logs} reports a busy or locked database. {string.Join(", ", added)}");

        // The two builds share the folder of the logs, but not the database.
        var database = Path.Combine(
            ProductFolder,
            target.Configuration == "Debug" ? @"Debug\Analytics\analytics.db" : @"Analytics\analytics.db");

        test.Check(AnalyticsDatabase.CheckIntegrity(database) == "ok", "The analytics database is intact.");
    }

    // --- running the driver

    /// <summary>
    /// Runs all cycles of a campaign and returns their folders. A cycle that did not pass ends the case.
    /// </summary>
    private async Task<string[]> RunAsync(string name, RouterLoad load)
    {
        if (load.Mode is "Performance" or "Soak"
            && load.Timeout < TimeSpan.FromSeconds(load.DurationSeconds + load.WarmupSeconds + 300))
        {
            throw new InvalidOperationException("The time limit is too short for the measurement and its cleanup.");
        }

        _driver ??= await PrepareAsync(test.Run);

        if (_versions == default)
        {
            _versions = await VersionsAsync();
        }

        var cycles = new List<string>();

        for (var cycle = 1; cycle <= load.Cycles; cycle++)
        {
            var folder = test.Run.Evidence.PathOf($"router/{test.Id}-{name}/cycle-{cycle:000}");
            Directory.CreateDirectory(folder);

            var options = Path.Combine(folder, "options.json");

            await File.WriteAllTextAsync(
                options,
                Json.Write(Options(load, target, folder, _driver, _versions), indented: true));

            var result =
                await OwnedJob.RunAsync("dotnet", [_driver, options], Path.Combine(folder, "worker.log"), load.Timeout);

            await File.WriteAllTextAsync(Path.Combine(folder, "supervisor.json"), Json.Write(result));
            var file = Path.Combine(folder, "results.json");
            var problem = Judge(result.ExitCode, file);

            if (File.Exists(file))
            {
                var replies = Json.ReadFile(file);
                var correct = replies.GetInteger("successes") ?? 0;

                var wrong = (replies.GetInteger("mismatches") ?? 0) + (replies.GetInteger("unexpectedErrors") ?? 0);
                test.Performance.Count("replies", correct + wrong, correct);
            }

            MeasureInstances($"{name}, cycle {cycle}", Path.Combine(folder, "resources.jsonl"));

            var outcome =
                problem ?? "every reply came from the right instance, and every session was back in time";

            test.Check(problem is null, $"{name}, cycle {cycle} of {load.Cycles}: {outcome}. {folder}");

            cycles.Add(folder);
        }

        return [.. cycles];
    }

    /// <summary>Reports the most memory and handles one of the driver's instances had.</summary>
    private void MeasureInstances(string name, string file)
    {
        var samples = File.Exists(file) ? RecordFile.Read(file) : [];

        if (samples.Count > 0)
        {
            var bytes = samples.Max(sample => sample.GetInteger("privateBytes") ?? 0);
            var handles = samples.Max(sample => sample.GetInteger("handles") ?? 0);
            test.Performance.Measure($"{name}: largest instance", bytes / 1048576.0, "MiB");
            test.Performance.Measure($"{name}: most handles", handles, "handles");
        }
    }

    /// <summary>Builds the driver into the run folder and runs its self-tests.</summary>
    internal static async Task<string> PrepareAsync(LiveRun run)
    {
        var driver = Path.Combine(await UnitTests.BuildAsync(run, DriverProject), "NetVsMcp.Router.Qa.dll");
        var test = await ProcessRunner.RunAsync("dotnet", [driver, "--self-test"]);

        if (test.ExitCode != 0 || !test.Output.Contains("QA self-tests passed"))
        {
            throw new BlockedException("The self-tests of the router driver failed: " + test.Output);
        }

        return driver;
    }

    internal static Dictionary<string, object?> Options(
        RouterLoad load,
        RouterTarget target,
        string folder,
        string driver,
        (string VisualStudio, string Sdk) versions) => new()
    {
        ["Mode"] = load.Mode,
        ["Configuration"] = target.Configuration,
        ["Endpoint"] = target.Endpoint.AbsoluteUri,
        ["PipeName"] = target.PipeName,
        ["IdePath"] = target.IdePath,
        ["RootSuffix"] = target.RootSuffix,
        ["OutputDirectory"] = folder,
        ["InstanceCount"] = load.Instances,
        ["ReaderCount"] = load.Readers,
        ["DurationSeconds"] = load.DurationSeconds,
        ["WarmupSeconds"] = load.WarmupSeconds,
        ["HandoffCount"] = load.Handoffs,
        ["RequestDelayMs"] = load.Mode == "Performance" ? 0 : 40,
        ["RequestTimeoutSeconds"] = 3,
        ["MaxOutageSeconds"] = (int)MaxOutageSeconds,
        ["CaptureDumps"] = false,
        ["Workload"] = "Mixed",
        ["CandidateSha256"] = target.VsixSha256,
        ["MachineId"] = Environment.MachineName,
        ["VsVersion"] = versions.VisualStudio,
        ["OsVersion"] = Environment.OSVersion.VersionString,
        ["SdkVersion"] = versions.Sdk,
        ["DriverSha256"] = DriverHash(),
        ["DriverBinarySha256"] = FixtureFiles.Hash(driver),
    };

    /// <summary>The same hash as Run-RouterTests.ps1 computes, so that results of both can be compared.</summary>
    internal static string DriverHash()
    {
        var qualification = Path.Combine(RunSettings.Repository, @"QA\harness\qualification");

        var files = Directory.EnumerateFiles(Path.Combine(RunSettings.Repository, DriverProject))
            .Where(file => Path.GetExtension(file) is ".cs" or ".csproj")
            .Append(Path.Combine(qualification, "ProcessJob.cs"))
            .Append(Path.Combine(qualification, "Run-RouterTests.ps1"))
            .Select(Path.GetFullPath)
            .Order(StringComparer.InvariantCultureIgnoreCase);

        return Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', files.Select(SharedFile.ReadAllText)))));
    }

    private async Task<(string VisualStudio, string Sdk)> VersionsAsync()
    {
        var vswhere = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            @"Microsoft Visual Studio\Installer\vswhere.exe");

        var installed =
            await ProcessRunner.RunAsync(vswhere, ["-all", "-prerelease", "-products", "*", "-format", "json"]);

        var version = JsonValue.TryParse(installed.Output, out var list)
            ? list.Items()
                .FirstOrDefault(item =>
                    string.Equals(item.GetString("productPath"), target.IdePath, StringComparison.OrdinalIgnoreCase))
                .GetString("installationVersion")
            : null;

        var sdk = await ProcessRunner.RunAsync("dotnet", ["--version"], RunSettings.Repository);

        if (version is null)
        {
            throw new BlockedException($"The Visual Studio installer does not know {target.IdePath}.");
        }

        return (version, sdk.Output.Trim());
    }

    private async Task<HashSet<string>> SessionsAsync() =>
        [.. (await test.Run.ListSessionsAsync()) is { Succeeded: true } reply
            ? reply.Value.Items().Select(session => session.GetString("sessionId")!)
            : []];

    // --- judging results

    /// <summary>Why a cycle did not pass, or null.</summary>
    internal static string? Judge(int exitCode, string file)
    {
        if (!File.Exists(file))
        {
            return $"the driver ended with {exitCode} and without a result";
        }

        var result = Json.ReadFile(file);

        if (result.Get("failure") is { } failure)
        {
            return JsonValue.Text(failure);
        }

        if (exitCode != 0)
        {
            return $"the driver ended with {exitCode}";
        }

        if (!result.IsTrue("cleanupComplete"))
        {
            return "an instance of the driver was left";
        }

        if (result.GetInteger("mismatches") != 0)
        {
            return $"{result.Get("mismatches")} replies came from the wrong instance";
        }

        if (result.GetInteger("unexpectedErrors") != 0)
        {
            return $"{result.Get("unexpectedErrors")} calls failed although nothing was changing";
        }

        if (result.GetInteger("successes") is null or < 1)
        {
            return "no call succeeded";
        }

        if (result.Get("longestOutageMs") is not (long or double)
            || JsonValue.ToDouble(result.Get("longestOutageMs")) > MaxOutageSeconds * 1000)
        {
            return $"the server was away for {result.Get("longestOutageMs")} ms";
        }

        return null;
    }

    private void JudgeHandoffs(string cycle, int overlapping)
    {
        var handoffs = Events(cycle)
            .Where(entry =>
                entry.GetString("phase") == "rapid-overlapping-handoffs"
                    && entry.GetString("kind") is "handoff" or "handoff-transport")
            .ToArray();

        // The driver asks once more when the role went to an instance that is not its own.
        test.Check(
            handoffs.Length >= overlapping && Events(cycle).Count(entry => entry.Is("handoff-complete")) == 4,
            $"The driver asked for 4 handoffs one after the other and {handoffs.Length} overlapping ones.");
    }

    /// <summary>What is wrong with the churn of a Reliability cycle, from the order of its events.</summary>
    internal static List<string> JudgeChurn(List<object?> events)
    {
        var problems = new List<string>();
        var alive = new HashSet<long>();
        (long? Owner, long[] Alive) last = (null, []);

        foreach (var row in events)
        {
            var data = row.Get("data");

            if (row.Is("start"))
            {
                alive.Add(data.GetInteger("Id")!.Value);
            }

            if (row.Is("close"))
            {
                alive.Remove(data.GetInteger("pid")!.Value);
            }

            if (!row.Is("ready"))
            {
                continue;
            }

            last = (data.GetInteger("owner"), [.. alive]);

            if (data.GetInteger("sessions") != alive.Count)
            {
                problems.Add($"{row.GetString("phase")}: {data.Get("sessions")} sessions for {alive.Count} instances");
            }

            if (last.Owner is not { } owner || !alive.Contains(owner))
            {
                problems.Add($"{row.GetString("phase")}: the router {last.Owner} is not a living instance");
            }
        }

        var joined = events.Count(entry => entry.Is("start") && entry.GetString("phase") == "join-during-churn");

        if (joined != 3)
        {
            problems.Add($"{joined} instances joined during the handoffs, not 3");
        }

        var ended = events
            .Where(entry => entry.Is("close") && entry.GetString("phase") == "staggered-master-and-followers-close")
            .Select(entry => entry.Get("data").IsTrue("crash"))
            .ToArray();

        if (ended.Length != 3 || ended.Count(crash => crash) != 1)
        {
            problems.Add($"{ended.Length} instances ended staggered, {ended.Count(crash => crash)} of them by force; "
                + "expected 3 and 1");
        }

        if (last.Alive.Length != 1)
        {
            problems.Add($"{last.Alive.Length} instances were left instead of one survivor");
        }

        if (events.LastOrDefault(entry => entry.Is("ready")).GetString("phase") != "steady-after-churn")
        {
            problems.Add("the survivor was not confirmed after the churn");
        }

        return problems;
    }

    internal sealed record ResourceGrowth(long ProcessId, double Seconds, long Bytes, long Handles, bool Exceeded);

    /// <summary>How much each instance grew between its first and last sample of the measurement.</summary>
    internal static List<ResourceGrowth> Growth(string cycle)
    {
        var growth = new List<ResourceGrowth>();

        foreach (var process in RecordFile.Read(Path.Combine(cycle, "resources.jsonl"))
            .Where(record => record.GetString("phase") == "measurement")
            .GroupBy(record => record.GetInteger("pid")!.Value))
        {
            static DateTimeOffset At(object? sample) =>
                DateTimeOffset.Parse(sample.GetString("utc")!, CultureInfo.InvariantCulture);

            var samples = process.OrderBy(At).ToArray();

            if (samples.Length < 2)
            {
                continue;
            }

            var (first, last) = (samples[0], samples[^1]);
            var seconds = (At(last) - At(first)).TotalSeconds;

            var (bytesBefore, bytes) =
                (first.GetInteger("privateBytes")!.Value, last.GetInteger("privateBytes")!.Value);

            var (handlesBefore, handles) = (first.GetInteger("handles")!.Value, last.GetInteger("handles")!.Value);

            var exceeded =
                seconds >= 1800
                    && ((bytes - bytesBefore > 64 * 1024 * 1024 && bytes > bytesBefore * 1.2)
                        || (handles - handlesBefore > 50 && handles > handlesBefore * 1.2));

            growth.Add(
                new ResourceGrowth(process.Key, seconds, bytes - bytesBefore, handles - handlesBefore, exceeded));
        }

        return growth;
    }

    /// <summary>
    /// Compares the medians of at least three runs each. A p95 that is worse by more than 20% and 10 ms, or 20% less
    /// throughput, is a regression.
    /// </summary>
    internal static List<string> Compare(object?[] baseline, object?[] candidate)
    {
        if (baseline.Length < 3 || candidate.Length < 3)
        {
            throw new BlockedException("A comparison needs at least three runs of the same profile on both sides.");
        }

        var reference = baseline[0].Get("options");
        var groups = Groups(baseline[0]).ToHashSet();

        foreach (var run in baseline.Concat(candidate))
        {
            if (run.Get("failure") is not null
                || run.Get("metrics").GetInteger("failures") != 0
                || !run.IsTrue("cleanupComplete")
                || run.Get("options").GetString("Mode") != "Performance")
            {
                throw new BlockedException("Only complete, passing performance runs can be compared.");
            }

            if (ProfileKeys.FirstOrDefault(candidate =>
                !JsonValue.AreEqual(run.Get("options").Get(candidate), reference.Get(candidate))) is { } key)
            {
                throw new BlockedException($"The baseline is not comparable: {key} differs.");
            }

            if (!groups.SetEquals(Groups(run)))
            {
                throw new BlockedException("The baseline is not comparable: other tools or routes were measured.");
            }
        }

        var problems = new List<string>();

        foreach (var group in groups)
        {
            var (before, after) = (MedianP95(baseline, group), MedianP95(candidate, group));

            if (after > before * 1.2 && after - before > 10)
            {
                problems.Add($"{group}: p95 went from {before:0.0} to {after:0.0} ms");
            }
        }

        var (oldRate, newRate) =
            (TracepointLoad.Median(baseline.Select(Rate)), TracepointLoad.Median(candidate.Select(Rate)));

        if (newRate < oldRate * 0.8)
        {
            problems.Add($"throughput went from {oldRate:0.0} to {newRate:0.0} requests per second");
        }

        return problems;
    }

    /// <summary>Every performance result below a folder, whichever runner wrote it.</summary>
    internal static object?[] ReadResults(string folder) =>
        [.. Directory.EnumerateFiles(folder, "results.json", SearchOption.AllDirectories)
            .Order(StringComparer.Ordinal)
            .Select(Json.ReadFile)
            .Where(record => record.Get("options").GetString("Mode") == "Performance")];

    private static List<object?> Events(string cycle) => RecordFile.Read(Path.Combine(cycle, "events.jsonl"));

    private static string Name(object? group) =>
        $"{group.GetString("Phase")}|{group.GetString("Route")}|{group.GetString("Tool")}";

    private static IEnumerable<string> Groups(object? run) => run.Get("metrics").Items("groups").Select(Name);

    private static double Rate(object? run) =>
        JsonValue.ToDouble(run.Get("metrics").Get("successfulRequestsPerSecond"));

    private static double MedianP95(IEnumerable<object?> runs, string group) =>
        TracepointLoad.Median(
            runs.Select(run => JsonValue.ToDouble(
                run.Get("metrics").Items("groups").Single(candidate => Name(candidate) == group).Get("p95Ms"))));

    // --- what the Release build leaves on disk

    private static string ProductFolder =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NetVsMcp");

    /// <summary>The user may have moved the logs. The settings are only read.</summary>
    private static string LogsFolder()
    {
        var settings = Path.Combine(ProductFolder, "settings.json");

        return File.Exists(settings) && Json.ReadFile(settings).GetString("logsDirectory") is { Length: > 0 } moved
            ? moved
            : Path.Combine(ProductFolder, "Logs");
    }

    internal static Dictionary<string, int> CountDatabaseErrors(string folder) =>
        !Directory.Exists(folder) ? [] : Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
            .ToDictionary(
                file => file,
                file =>
                    RecordFile.Lines(file).Count(line =>
                        Regex.IsMatch(line, "(?i)database (table )?is (locked|busy)|SQLITE_(BUSY|LOCKED)")));
}
