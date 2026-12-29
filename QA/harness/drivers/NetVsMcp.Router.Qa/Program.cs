using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using NetVsMcp.Broker.Services;
using NetVsMcp.Contracts.Sessions;
using StreamJsonRpc;
using System.Runtime.InteropServices.ComTypes;

if (args.Length == 1 && args[0] == "--self-test") { QaProtocol.SelfTest(); return; }
if (args.Length == 0) throw new ArgumentException("Supply a QA configuration JSON file or --self-test.");
var options = JsonSerializer.Deserialize<QaOptions>(File.ReadAllText(args[0]), new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
options.Validate();
if (args.Length > 1)
{
    var result = await QaManagement.Call(options.PipeName, async (rpc, ct) => args[1] switch
    {
        "snapshot" => (object)await rpc.GetRouterManagementAsync(ct),
        "handoff" when args.Length == 3 => await rpc.RequestRouterHandoffAsync(args[2], ct),
        "handoff-twice" when args.Length == 3 => await rpc.RequestRouterHandoffAsync(args[2], ct)
            && await RequestAgain(rpc, args[2], ct),
        _ => throw new ArgumentException("Expected snapshot, handoff <sessionId> or handoff-twice <sessionId>.")
    });
    Console.WriteLine(JsonSerializer.Serialize(result)); return;
}
await new StressRun(options).Run();

// The router ends a quarter of a second after a request, so it still accepts this one.
static async Task<bool> RequestAgain(IRouterManagementRpc rpc, string session, CancellationToken ct)
{
    await Task.Delay(100, ct);
    return await rpc.RequestRouterHandoffAsync(session, ct);
}

sealed class Fixture(Process process, string solution, string marker)
{
    public Process Process = process;
    public string Solution = solution, Marker = marker, Session = "";
    public volatile bool Stopping;
    public bool Alive => !Stopping && !Process.HasExited;
}

sealed class StressRun(QaOptions options)
{
    string root => options.OutputDirectory;
    bool focused => options.Mode == "HandoffClose";
    readonly ConcurrentQueue<QaMeasurement> measurements = new();
    int currentRouter;
    int originalRouter;
    bool ownershipRestored;
    object? performanceMetrics;
    readonly Stopwatch elapsed = Stopwatch.StartNew();
    readonly ConcurrentDictionary<int, Fixture> fixtures = new();
    readonly ConcurrentQueue<object> samples = new();
    readonly HttpClient http = new(new SocketsHttpHandler { MaxConnectionsPerServer = 32 }) { Timeout = TimeSpan.FromSeconds(options.RequestTimeoutSeconds) };
    readonly CancellationTokenSource stop = new();
    readonly object outputGate = new();
    string phase = "startup";
    long requests, successes, errors, unexpectedErrors, mismatches, requestId, lastTransition = Stopwatch.GetTimestamp();
    double longestOutage;
    int nextFixture;
    volatile bool transitioning = true;
    Task[] workers = [];

    void Log(string kind, object data)
    {
        lock (outputGate)
        {
            var line = JsonSerializer.Serialize(new { utc = DateTime.UtcNow, phase, kind, data });
            Console.WriteLine(line);
            File.AppendAllText(Path.Combine(root, "events.jsonl"), line + "\n");
        }
    }
    void Transition() { Interlocked.Exchange(ref lastTransition, Stopwatch.GetTimestamp()); transitioning = true; }
    double SinceTransition => Stopwatch.GetElapsedTime(Interlocked.Read(ref lastTransition)).TotalSeconds;
    Fixture[] Alive => fixtures.Values.Where(f => f.Alive).OrderBy(f => f.Process.Id).ToArray();

    async Task<T> Management<T>(Func<IRouterManagementRpc, CancellationToken, Task<T>> action)
    {
        using var ct = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        using var pipe = new NamedPipeClientStream(".", options.PipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
        await pipe.ConnectAsync(ct.Token);
        using var rpc = new JsonRpc(pipe);
        var proxy = rpc.Attach<IRouterManagementRpc>(); rpc.StartListening();
        return await action(proxy, ct.Token).WaitAsync(ct.Token);
    }
    Task<RouterManagementSnapshot> Snapshot() => Management((rpc, ct) => rpc.GetRouterManagementAsync(ct));
    async Task<bool> Handoff(Fixture target)
    {
        Transition();
        try
        {
            var accepted = await Management((rpc, ct) => rpc.RequestRouterHandoffAsync(target.Session, ct));
            Log("handoff", new { target = target.Process.Id, accepted });
            return accepted;
        }
        catch (Exception ex) { Log("handoff-transport", new { target = target.Process.Id, error = ex.Message }); return false; }
    }
    async Task<JsonNode?> Rpc(string method, object parameters)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, options.Endpoint);
        message.Headers.Add("Accept", "application/json, text/event-stream");
        message.Headers.Add("MCP-Protocol-Version", "2025-11-25");
        var id = Interlocked.Increment(ref requestId);
        message.Content = new StringContent(JsonSerializer.Serialize(new { jsonrpc = "2.0", id, method, @params = parameters }), Encoding.UTF8, "application/json");
        var timing = Stopwatch.StartNew();
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(options.RequestTimeoutSeconds));
        using var response = await http.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, deadline.Token);
        var headersMs = timing.Elapsed.TotalMilliseconds;
        double? resultMs = null;
        using var stream = await response.Content.ReadAsStreamAsync();
        using var reader = new StreamReader(stream);
        var text = new StringBuilder();
        while (await reader.ReadLineAsync(deadline.Token) is { } line)
        {
            text.AppendLine(line);
            if (line.StartsWith("data:", StringComparison.Ordinal))
            {
                try
                {
                    var item = JsonNode.Parse(line[5..].TrimStart());
                    if (item?["id"]?.ToString() == id.ToString() && (item?["result"] is not null || item?["error"] is not null))
                        resultMs ??= timing.Elapsed.TotalMilliseconds;
                }
                catch (JsonException) { }
            }
        }
        var body = text.ToString();
        if (timing.Elapsed.TotalMilliseconds > 1000)
            Log("http-timing", new { id, method, headersMs, resultMs, eofMs = timing.Elapsed.TotalMilliseconds });
        response.EnsureSuccessStatusCode();
        return QaProtocol.Response(body, id);
    }

    async Task<JsonNode?> Tool(string name, object arguments)
    {
        var result = await Rpc("tools/call", new { name, arguments });
        return QaProtocol.ToolValue(result);
    }

    async Task Discover()
    {
        await Rpc("initialize", new { protocolVersion = "2025-11-25", capabilities = new { }, clientInfo = new { name = "RouterStress", version = "1" } });
        var inventory = await Rpc("tools/list", new { });
        File.WriteAllText(Path.Combine(root, "tools.json"), inventory!.ToJsonString());
        foreach (var tool in inventory["tools"]!.AsArray().Where(t => new[] { "solution_info", "document_read", "execute_command", "vs_get_usage_summary", "netvs_get_best_practices" }.Contains(t!["name"]!.ToString())))
            Log("tool-instructions", new { name = tool!["name"]!.ToString(), description = tool["description"]!.ToString() });
        await Tool("netvs_get_best_practices", new { guide = "manage-visual-studio" });
        await Tool("netvs_get_best_practices", new { guide = "edit-visual-studio" });
        await Tool("netvs_get_best_practices", new { guide = "manage-visual-studio", file = "references/routing.md" });
    }
    Fixture Start()
    {
        Transition();
        var index = Interlocked.Increment(ref nextFixture);
        var directory = Path.Combine(root, "fixture-" + index); Directory.CreateDirectory(directory);
        var solution = Path.Combine(directory, "Stress" + index + ".slnx");
        File.WriteAllText(solution, "<Solution><Project Path=\"Stress.csproj\" /></Solution>");
        File.WriteAllText(Path.Combine(directory, "Stress.csproj"), "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>");
        var marker = "public class Marker" + index + " { public const int Instance = " + index + "; }";
        File.WriteAllText(Path.Combine(directory, "Marker.cs"), marker);
        var info = new ProcessStartInfo(options.IdePath) { UseShellExecute = false, WindowStyle = ProcessWindowStyle.Normal };
        if (options.RootSuffix.Length > 0) { info.ArgumentList.Add("/RootSuffix"); info.ArgumentList.Add(options.RootSuffix); }
        foreach (var arg in new[] { "/NoSplash", solution, "/Log", Path.Combine(directory, "ActivityLog.xml") }) info.ArgumentList.Add(arg);
        var process = Process.Start(info)!;
        _ = process.StartTime; _ = process.Handle;
        var fixture = new Fixture(process, solution, marker); fixtures[process.Id] = fixture;
        Log("start", new { process.Id, solution }); return fixture;
    }
    async Task<RouterManagementSnapshot> Ready(int? owner = null, int seconds = 10)
    {
        var watch = Stopwatch.StartNew(); string last = "";
        RouterManagementSnapshot? lastSnapshot = null;
        string? stableKey = null;
        long stableSince = Stopwatch.GetTimestamp();
        long? readyAt = null;
        long lastAutomaticHandoff = 0;
        // The recovery budget covers becoming available. A state reached within
        // that budget gets its separate, bounded stability confirmation afterward.
        while (watch.Elapsed.TotalSeconds < seconds ||
            readyAt.HasValue && Stopwatch.GetElapsedTime(stableSince).TotalSeconds < 1.5)
        {
            try
            {
                var snapshot = await Snapshot();
                lastSnapshot = snapshot;
                currentRouter = snapshot.RouterProcessId;
                foreach (var fixture in Alive)
                    fixture.Session = snapshot.Status.Sessions.FirstOrDefault(s => s.Session.ProcessId == fixture.Process.Id && s.Health == SessionHealth.Connected)?.Session.SessionId ?? "";
                if (owner is null && !fixtures.ContainsKey(snapshot.RouterProcessId) && Alive.Any(f => f.Session.Length > 0) &&
                    Stopwatch.GetElapsedTime(lastAutomaticHandoff).TotalSeconds > 1)
                {
                    var target = Alive.First(f => f.Session.Length > 0);
                    lastAutomaticHandoff = Stopwatch.GetTimestamp();
                    await Handoff(target); continue;
                }
                var exitedStillConnected = snapshot.Status.Sessions.Any(s => fixtures.TryGetValue(s.Session.ProcessId, out var f) && f.Process.HasExited && s.Health == SessionHealth.Connected);
                var duplicateOwned = snapshot.Status.Sessions.Where(s => fixtures.ContainsKey(s.Session.ProcessId)).GroupBy(s => s.Session.ProcessId).Any(g => g.Count() > 1);
                var ready = (owner.HasValue ? snapshot.RouterProcessId == owner : fixtures.ContainsKey(snapshot.RouterProcessId)) &&
                    !exitedStillConnected && !duplicateOwned && Alive.All(f => f.Session.Length > 0);
                var key = ready ? snapshot.Generation + ":" + snapshot.RouterProcessId + ":" + string.Join(",", Alive.Select(f => f.Session)) : null;
                if (key != stableKey) { stableKey = key; stableSince = Stopwatch.GetTimestamp(); readyAt = null; }
                // Handoff replies precede teardown. Do not accept the old owner just before
                // its delayed handoff starts, or pin an automatic recovery to one contender.
                if (ready && SinceTransition >= 1)
                {
                    if (!readyAt.HasValue && watch.Elapsed.TotalSeconds >= seconds) break;
                    using var health = await http.GetAsync(new Uri(new Uri(options.Endpoint), "/health")); health.EnsureSuccessStatusCode();
                    if (!readyAt.HasValue)
                    {
                        if (watch.Elapsed.TotalSeconds >= seconds) break;
                        readyAt = watch.ElapsedMilliseconds;
                    }
                    if (Stopwatch.GetElapsedTime(stableSince).TotalSeconds < 1) { await Task.Delay(100); continue; }
                    transitioning = false;
                    Log("ready", new { owner = snapshot.RouterProcessId, sessions = Alive.Length,
                        readyMs = readyAt.Value, elapsedMs = watch.ElapsedMilliseconds });
                    return snapshot;
                }
                last = "Owner " + snapshot.RouterProcessId + ", registered " + Alive.Count(f => f.Session.Length > 0);
            }
            catch (Exception ex) { last = ex.Message; }
            await Task.Delay(100);
        }
        File.WriteAllText(Path.Combine(root, "recovery-failure-" + phase + ".json"),
            JsonSerializer.Serialize(new { expectedOwner = owner, readyAt, snapshot = lastSnapshot,
                fixtures = fixtures.Values.Select(f => new { pid = f.Process.Id, alive = f.Alive, f.Session, f.Solution }) },
                new JsonSerializerOptions { WriteIndented = true }));
        foreach (var f in Alive) if (!f.Process.Responding) Dump(f);
        throw new TimeoutException("Router/session recovery failed: " + last);
    }
    async Task Load(int index)
    {
        var random = new Random(index); int failuresLogged = 0, sequence = 0;
        while (!stop.IsCancellationRequested)
        {
            var live = Alive.Where(f => f.Session.Length > 0).ToArray();
            if (live.Length == 0) { await Task.Delay(30); continue; }
            var f = live[random.Next(live.Length)]; Interlocked.Increment(ref requests);
            var started = Stopwatch.GetTimestamp(); var successful = false; var measuredPhase = phase;
            var startedInTransition = transitioning;
            var transitionAtStart = Interlocked.Read(ref lastTransition);
            var tool = options.Workload == "DocumentRead" || options.Workload == "Mixed" && sequence++ % 2 == 1 ? "document_read" : "solution_info";
            try
            {
                var result = tool == "document_read"
                    ? await Tool(tool, new { sessionId = f.Session, path = "Marker.cs" })
                    : await Tool(tool, new { sessionId = f.Session });
                var actual = tool == "document_read" && result?["text"]?.ToString().Contains(f.Marker, StringComparison.Ordinal) == true
                    ? f.Solution : result?["path"]?.ToString();
                if (!string.Equals(actual, f.Solution, StringComparison.OrdinalIgnoreCase))
                { Interlocked.Increment(ref mismatches); Log("WRONG-ROUTE", new { expected = f.Solution, actual }); }
                else { Interlocked.Increment(ref successes); successful = true; }
            }
            catch (Exception ex)
            {
                Interlocked.Increment(ref errors);
                var unexpected = !startedInTransition && !transitioning &&
                    Interlocked.Read(ref lastTransition) == transitionAtStart && SinceTransition > 2 && f.Alive;
                if (unexpected) Interlocked.Increment(ref unexpectedErrors);
                if (failuresLogged++ < 20 || unexpected) Log("request-error", new { unexpected, startedPhase = measuredPhase, tool, pid = f.Process.Id, error = ex.Message });
            }
            finally
            {
                if (measuredPhase != "warmup" && phase != "drain") measurements.Enqueue(new QaMeasurement(measuredPhase, f.Session,
                    f.Process.Id == currentRouter ? "local" : "forwarded", tool, Stopwatch.GetElapsedTime(started).TotalMilliseconds, successful));
            }
            await Task.Delay(options.RequestDelayMs);
        }
    }
    async Task Probe()
    {
        var outage = new OutageTracker();
        while (!stop.IsCancellationRequested)
        {
            // Time the outage from when the failing request was sent, so its timeout counts toward the outage.
            var requestStarted = DateTime.UtcNow;
            try
            {
                using var response = await http.GetAsync(new Uri(new Uri(options.Endpoint), "/health")); response.EnsureSuccessStatusCode();
                if (outage.Succeeded(DateTime.UtcNow) is { } gap) Log("recovered", new { gapMs = gap });
            }
            catch { outage.Failed(requestStarted); }
            longestOutage = outage.LongestMilliseconds;
            await Task.Delay(100);
        }
        longestOutage = outage.Finish(DateTime.UtcNow);
    }
    async Task Close(Fixture f, bool crash, int delay = 0)
    {
        await Task.Delay(delay); Transition(); f.Stopping = true;
        if (f.Process.HasExited) return;
        Log("close", new { pid = f.Process.Id, crash, delay });
        if (!crash)
        {
            var quit = Task.Run(() => QuitExactInstance(f.Process.Id));
            try { await quit.WaitAsync(TimeSpan.FromSeconds(5)); }
            catch (Exception ex) { throw new InvalidOperationException("Quit could not be issued to the exact owned VS instance.", ex); }
            Log("quit-issued", new { pid = f.Process.Id });
            try { await f.Process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(12)); }
            catch (TimeoutException)
            {
                Log("HUNG-CLOSE", new { pid = f.Process.Id, f.Process.Responding }); stop.Cancel(); Dump(f);
                f.Process.Kill(); await f.Process.WaitForExitAsync(); throw;
            }
        }
        else { f.Process.Kill(); await f.Process.WaitForExitAsync(); }
        Log("exited", new { pid = f.Process.Id });
    }
    void Dump(Fixture f)
    {
        if (!options.CaptureDumps) return;
        try
        {
            var path = Path.Combine(root, "hang-" + f.Process.Id + ".dmp");
            using var file = File.Create(path);
            if (!MiniDumpWriteDump(f.Process.Handle, f.Process.Id, file.SafeFileHandle.DangerousGetHandle(), 0x1002, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero))
                throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            Log("dump", new { path });
        }
        catch (Exception ex) { Log("dump-error", new { error = ex.Message }); }
    }
    static void QuitExactInstance(int pid)
    {
        Marshal.ThrowExceptionForHR(GetRunningObjectTable(0,out var rot));
        Marshal.ThrowExceptionForHR(CreateBindCtx(0,out var context));
        rot.EnumRunning(out var enumerator);
        var monikers=new IMoniker[1];
        while(enumerator.Next(1,monikers,IntPtr.Zero)==0)
        {
            monikers[0].GetDisplayName(context,null,out var name);
            if(name.Contains("VisualStudio.DTE.") && name.EndsWith(":"+pid))
            {
                rot.GetObject(monikers[0],out var instance);
                dynamic dte=instance;
                dte.Quit();
                return;
            }
        }
        throw new InvalidOperationException("No exact DTE automation entry for owned PID "+pid);
    }
    [DllImport("ole32.dll")] static extern int GetRunningObjectTable(int reserved,out IRunningObjectTable table);
    [DllImport("ole32.dll")] static extern int CreateBindCtx(int reserved,out IBindCtx context);
    [DllImport("dbghelp.dll", SetLastError = true)] static extern bool MiniDumpWriteDump(IntPtr process, int pid, IntPtr file, int flags, IntPtr exceptions, IntPtr user, IntPtr callback);

    async Task PeriodicHandoffs()
    {
        var index = 0;
        while (!stop.IsCancellationRequested)
        {
            await Task.Delay(TimeSpan.FromSeconds(60), stop.Token);
            if (Alive.Length > 1) { await Handoff(Alive[index++ % Alive.Length]); await Ready(); }
        }
    }

    async Task SaveAnalytics()
    {
        var usage = await Tool("vs_get_usage_summary", new { groupBy = "tool" });
        File.WriteAllText(Path.Combine(root, "analytics.json"), usage?.ToJsonString());
    }

    async Task MonitorResources()
    {
        while (!stop.IsCancellationRequested)
        {
            foreach (var f in Alive)
            {
                try
                {
                    f.Process.Refresh();
                    var sample = new { utc = DateTime.UtcNow, phase, pid = f.Process.Id, isRouter = f.Process.Id == currentRouter,
                        privateBytes = f.Process.PrivateMemorySize64, workingSet = f.Process.WorkingSet64,
                        cpuMilliseconds = f.Process.TotalProcessorTime.TotalMilliseconds, handles = f.Process.HandleCount,
                        threads = f.Process.Threads.Count };
                    File.AppendAllText(Path.Combine(root, "resources.jsonl"), JsonSerializer.Serialize(sample) + "\n");
                }
                catch (InvalidOperationException) when (f.Process.HasExited) { }
            }
            await Task.Delay(1000);
        }
    }

    public async Task Run()
    {
        Directory.CreateDirectory(root); string? failure = null;
        try
        {
            var initial = await Snapshot();
            originalRouter = initial.RouterProcessId;
            File.WriteAllText(Path.Combine(root, "baseline-sessions.json"), JsonSerializer.Serialize(initial));
            for (int i = 0; i < options.InstanceCount; i++) { Start(); await Task.Delay(100); }
            await Ready(seconds: 150); await Discover();
            await Handoff(Alive[0]); await Ready(Alive[0].Process.Id);
            phase = options.Mode is "Performance" or "Soak" ? "warmup" : "steady-read-load";
            workers = Enumerable.Range(0, options.ReaderCount).Select(Load).Append(Probe()).Append(MonitorResources()).ToArray();
            if (options.Mode is "Performance" or "Soak")
            {
                if (options.Mode == "Soak") workers = workers.Append(PeriodicHandoffs()).ToArray();
                await Task.Delay(TimeSpan.FromSeconds(options.WarmupSeconds));
                phase = "measurement"; var measured = Stopwatch.StartNew();
                await Task.Delay(TimeSpan.FromSeconds(options.DurationSeconds));
                measured.Stop(); phase = "drain"; stop.Cancel(); try { await Task.WhenAll(workers); } catch (OperationCanceledException) { }
                performanceMetrics = QaProtocol.Summarize(measurements.Where(m => m.Phase == "measurement"), measured.Elapsed.TotalSeconds);
                File.WriteAllText(Path.Combine(root, "performance.json"), JsonSerializer.Serialize(performanceMetrics));
                if (options.Mode == "Performance" && measurements.Any(m => m.Phase == "measurement" && !m.Success) || mismatches > 0 || unexpectedErrors > 0 || longestOutage > options.MaxOutageSeconds * 1000) throw new InvalidOperationException("Performance load produced failed or incorrectly routed calls.");
                await SaveAnalytics(); return;
            }
            if (focused)
            {
                for (int i=0;i<10;i++)
                {
                    phase="focused-handoff-close-"+i;
                    var state0=await Ready();
                    var original0=fixtures[state0.RouterProcessId];
                    var target0=Alive.First(f=>f!=original0);
                    await Handoff(target0);
                    await Close(i%2==0? original0:target0, false, new[]{0,50,200,350,500}[i%5]);
                    await Ready();
                    if (i<9) { Start(); await Ready(seconds:150); }
                }
                phase="focused-recovered"; await Task.Delay(8000); await Ready();
                var usage=await Tool("vs_get_usage_summary",new {groupBy="tool"}); File.WriteAllText(Path.Combine(root,"analytics.json"),usage?.ToJsonString());
                if (longestOutage > options.MaxOutageSeconds * 1000) throw new InvalidOperationException("HTTP outage exceeded the configured budget.");
            if (mismatches > 0 || unexpectedErrors > 0) throw new InvalidOperationException("Unexpected routing failures during handoff-close tests.");
                return;
            }
            phase = "steady-read-load"; Log("phase", new { }); await Task.Delay(30000);
            phase = "sequential-handoffs";
            for (int i = 0; i < 4; i++) { var target = Alive[i % Alive.Length]; var watch = Stopwatch.StartNew(); await Handoff(target); await Ready(target.Process.Id); Log("handoff-complete", new { watch.ElapsedMilliseconds }); }
            phase = "rapid-overlapping-handoffs"; var pending = new List<Task>();
            for (int i = 0; i < options.HandoffCount; i++) { pending.Add(Handoff(Alive[i % Alive.Length])); await Task.Delay(35); }
            await Task.WhenAll(pending); await Ready(); await Task.Delay(3000);
            phase = "handoff-then-close-original-master";
            var before = await Ready(); var original = fixtures[before.RouterProcessId]; var successor = Alive.First(f => f.Process.Id != original.Process.Id);
            await Handoff(successor); await Close(original, false); await Ready();
            phase = "requested-successor-exits-during-handoff";
            foreach (var delay in new[] { 0, 80, 220 })
            {
                var snapshot = await Ready(); var target = Alive.First(f => f.Process.Id != snapshot.RouterProcessId);
                await Handoff(target); await Close(target, true, delay); await Ready();
            }
            phase = "join-during-churn"; for (int i = 0; i < 3; i++) Start(); await Ready(seconds: 150);
            for (int i = 0; i < 20; i++) { await Handoff(Alive[i % Alive.Length]); await Task.Delay(50); } await Ready();
            phase = "kill-current-master";
            var crashState = await Ready();
            await Close(fixtures[crashState.RouterProcessId], true);
            await Ready();
            Start(); await Ready(seconds:150);
            phase = "staggered-master-and-followers-close";
            var state = await Ready(); var master = fixtures[state.RouterProcessId];
            var others = Alive.Where(f => f != master).ToArray();
            await Task.WhenAll(Close(master, false), Close(others[0], false, 75), Close(others[1], true, 180)); await Ready();
            phase = "steady-after-churn"; await Task.Delay(30000); await Ready();
            var analytics = await Tool("vs_get_usage_summary", new { groupBy = "tool" });
            File.WriteAllText(Path.Combine(root, "analytics.json"), analytics?.ToJsonString());
            if (longestOutage > options.MaxOutageSeconds * 1000) throw new InvalidOperationException("HTTP outage exceeded the configured budget.");
            if (mismatches > 0 || unexpectedErrors > 0) throw new InvalidOperationException("Routing mismatches or errors outside transition windows occurred.");
        }
        catch (Exception ex) { failure = ex.ToString(); Log("FAILURE", new { error = failure }); foreach (var f in Alive.Where(f => !f.Process.Responding).Take(1)) Dump(f); }
        finally
        {
            phase = "cleanup"; stop.Cancel(); try { await Task.WhenAll(workers); } catch { }
            try
            {
                var state = await Snapshot();
                var original = state.Status.Sessions.FirstOrDefault(s => s.Session.ProcessId == originalRouter);
                if (original is not null)
                {
                    var accepted = await Management((rpc, ct) => rpc.RequestRouterHandoffAsync(original.Session.SessionId, ct));
                    Log("restore-requested", new { originalRouter, from = state.RouterProcessId, accepted });
                    var deadline = DateTime.UtcNow.AddSeconds(10);
                    var seen = "";
                    while (DateTime.UtcNow < deadline)
                    {
                        string now;
                        try
                        {
                            var owner = (await Snapshot()).RouterProcessId;
                            now = "Owner " + owner;
                            if (owner == originalRouter) { ownershipRestored = true; break; }
                        }
                        catch (Exception ex) { now = ex.GetType().Name + ": " + ex.Message; }
                        // Without this a failed restoration leaves no trace of who held the router meanwhile.
                        if (now != seen) { seen = now; Log("restore-wait", new { state = now }); }
                        await Task.Delay(100);
                    }
                    if (!ownershipRestored) failure ??= "The original live master could not be restored.";
                }
                else { Log("original-router-unavailable", new { originalRouter }); }
            }
            catch (Exception ex) { failure ??= "Master restoration failed: " + ex.Message; }
            foreach (var f in fixtures.Values)
            {
                try { if (!f.Process.HasExited) { f.Process.CloseMainWindow(); if (!f.Process.WaitForExit(3000)) { f.Process.Kill(); f.Process.WaitForExit(5000); } } }
                catch (Exception ex) { Log("cleanup-error", new { error = ex.Message }); }
            }
            if (failure is null && successes == 0) failure = "No validated routed request completed.";
            var cleanupComplete = fixtures.Values.All(f => f.Process.HasExited);
            if (!cleanupComplete) failure ??= "Owned VS cleanup was incomplete.";
            var report = new { failure, requests, successes, errors, unexpectedErrors, mismatches, longestOutageMs = longestOutage,
                metrics = performanceMetrics ?? QaProtocol.Summarize(measurements, elapsed.Elapsed.TotalSeconds), options,
                cleanupComplete, originalRouter, ownershipRestored,
                processes = fixtures.Values.Select(f => new { pid = f.Process.Id, exited = f.Process.HasExited }).ToArray() };
            File.WriteAllText(Path.Combine(root, "results.json"), JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
            File.WriteAllLines(Path.Combine(root, "latencies.jsonl"), measurements.Select(row => JsonSerializer.Serialize(row)));
            Log("result", report); if (failure is not null) Environment.ExitCode = 1;
        }
    }
}
