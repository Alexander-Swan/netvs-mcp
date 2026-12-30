using System.IO.Pipes;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using NetVsMcp.Contracts.Sessions;
using StreamJsonRpc;

sealed record QaOptions
{
    public string Mode { get; init; } = "Reliability";
    public string Configuration { get; init; } = "Release";
    public string CandidateSha256 { get; init; } = "";
    public string MachineId { get; init; } = "";
    public string DriverSha256 { get; init; } = "";
    public string DriverBinarySha256 { get; init; } = "";
    public string VsVersion { get; init; } = "";
    public string OsVersion { get; init; } = "";
    public string SdkVersion { get; init; } = "";
    public string Workload { get; init; } = "Mixed";
    public string Endpoint { get; init; } = "http://127.0.0.1:5050/mcp";
    public string PipeName { get; init; } = "";
    public string IdePath { get; init; } = "";
    // Debug builds load in a separate VS hive (for example Exp); Release uses the normal profile.
    public string RootSuffix { get; init; } = "";
    public string OutputDirectory { get; init; } = "";
    public int InstanceCount { get; init; } = 5;
    public int ReaderCount { get; init; } = 6;
    public int DurationSeconds { get; init; } = 300;
    public int WarmupSeconds { get; init; } = 30;
    public int RequestDelayMs { get; init; } = 40;
    public int RequestTimeoutSeconds { get; init; } = 3;
    public int HandoffCount { get; init; } = 80;
    public int MaxOutageSeconds { get; init; } = 10;
    public bool CaptureDumps { get; init; }

    public void Validate()
    {
        if (Configuration is not ("Release" or "Debug")) throw new ArgumentException("Configuration must be Release or Debug.");
        if (!Uri.TryCreate(Endpoint, UriKind.Absolute, out var uri) || uri.Scheme != "http" || !uri.IsLoopback || uri.AbsolutePath != "/mcp")
            throw new ArgumentException("A loopback HTTP /mcp endpoint is required.");
        // The two channels never mix: each has its own port and pipe. A Release build runs in the normal profile, or in a
        // test hive when it is not installed yet.
        var debugPipe = PipeName.StartsWith("netvs-mcp-debug-", StringComparison.Ordinal);
        if (Configuration == "Release" && (uri.Port == 5051 || debugPipe))
            throw new ArgumentException("Release qualification uses the Release channel: not port 5051 or the Debug pipe.");
        if (Configuration == "Debug" && (!debugPipe || RootSuffix.Length == 0))
            throw new ArgumentException("Debug qualification needs the Debug pipe and the VS hive suffix the Debug build is installed in.");
        if (Mode is not ("Performance" or "Reliability" or "HandoffClose" or "Soak")) throw new ArgumentException("Unknown QA mode.");
        if (InstanceCount < 1 || InstanceCount > 5 || Mode is not ("Performance" or "Soak") && InstanceCount != 5)
            throw new ArgumentException("Reliability requires five owned VS fixtures; performance supports one through five.");
        if (ReaderCount < 1 || ReaderCount > 32 || DurationSeconds < 1 || WarmupSeconds < 0 || RequestDelayMs < 0 || HandoffCount < 1 || MaxOutageSeconds < 1 || RequestTimeoutSeconds is < 1 or > 120)
            throw new ArgumentException("Invalid QA load or timing values.");
        if (Workload is not ("Metadata" or "DocumentRead" or "Mixed")) throw new ArgumentException("Unknown workload.");
        if (string.IsNullOrWhiteSpace(PipeName) || string.IsNullOrWhiteSpace(IdePath) || string.IsNullOrWhiteSpace(OutputDirectory))
            throw new ArgumentException("PipeName, IdePath and OutputDirectory are required.");
    }
}

sealed record QaMeasurement(string Phase, string Session, string Route, string Tool, double Milliseconds, bool Success);

// The part of the router's management interface that the driver uses. The router library is .NET Framework only.
public interface IRouterManagementRpc
{
    Task<bool> RequestRouterHandoffAsync(string sessionId, CancellationToken cancellationToken);
    Task<RouterManagementSnapshot> GetRouterManagementAsync(CancellationToken cancellationToken);
}

public sealed record RouterManagementSnapshot(string Generation, BrokerStatus Status, int RouterProcessId,
    bool ApplyingSettings = false, string? ConfigurationError = null);

static class QaManagement
{
    public static async Task<T> Call<T>(string pipeName, Func<IRouterManagementRpc, CancellationToken, Task<T>> action)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        using var stream = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
        await stream.ConnectAsync(timeout.Token);
        using var rpc = new JsonRpc(stream);
        var proxy = rpc.Attach<IRouterManagementRpc>(); rpc.StartListening();
        return await action(proxy, timeout.Token).WaitAsync(timeout.Token);
    }
}

static class QaProtocol
{
    public static JsonNode? Response(string body, long id)
    {
        var messages = body.TrimStart().StartsWith('{')
            ? new[] { JsonNode.Parse(body)! }
            : Regex.Split(body, "\\r?\\n\\r?\\n")
                .Select(e => string.Join("\n", e.Split('\n').Where(l => l.StartsWith("data:")).Select(l => l[5..].TrimStart())))
                .Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => JsonNode.Parse(s)!).ToArray();
        var matched = messages.Where(m => m["id"]?.ToString() == id.ToString(System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        if (matched.Length != 1) throw new InvalidDataException("Expected exactly one matching JSON-RPC response.");
        if (matched[0]["error"] is { } error) throw new InvalidOperationException(error.ToJsonString());
        return matched[0]["result"];
    }

    public static JsonNode? ToolValue(JsonNode? result)
    {
        var value = result?["structuredContent"]?.DeepClone();
        if (value is null && result?["content"] is JsonArray content)
        {
            foreach (var block in content.Where(c => c?["type"]?.ToString() == "text"))
            {
                try { value = JsonNode.Parse(block!["text"]!.ToString()); break; }
                catch (JsonException) { }
            }
        }
        if (result?["isError"]?.GetValue<bool>() == true || value is JsonObject outer && outer["success"]?.GetValue<bool>() == false)
            throw new InvalidOperationException(value?.ToJsonString() ?? "MCP tool failed.");
        var unwrapped = value is JsonObject wrapper && wrapper.ContainsKey("success") ? wrapper["value"]?.DeepClone() : value;
        if (unwrapped is JsonObject inner && inner["success"]?.GetValue<bool>() == false)
            throw new InvalidOperationException(inner.ToJsonString());
        return unwrapped;
    }

    public static double? Percentile(IEnumerable<double> source, double fraction)
    {
        var values = source.Order().ToArray();
        return values.Length == 0 ? null : values[Math.Max(0, (int)Math.Ceiling(values.Length * fraction) - 1)];
    }

    public static object Summarize(IEnumerable<QaMeasurement> source, double seconds)
    {
        var rows = source.ToArray();
        return new { requests = rows.Length, successes = rows.Count(r => r.Success), failures = rows.Count(r => !r.Success),
            seconds, successfulRequestsPerSecond = rows.Count(r => r.Success) / Math.Max(seconds, 0.001),
            groups = rows.GroupBy(r => new { r.Phase, r.Route, r.Tool }).Select(g => new { g.Key.Phase, g.Key.Route, g.Key.Tool, count = g.Count(), failures = g.Count(r => !r.Success),
                p50Ms = Percentile(g.Where(r => r.Success).Select(r => r.Milliseconds), 0.5),
                p95Ms = Percentile(g.Where(r => r.Success).Select(r => r.Milliseconds), 0.95),
                p99Ms = Percentile(g.Where(r => r.Success).Select(r => r.Milliseconds), 0.99),
                maxObservedMs = g.Max(r => r.Milliseconds) }).ToArray() };
    }

    public static void SelfTest()
    {
        if (Response("{\"id\":2,\"result\":{\"ok\":true}}", 2)?["ok"]?.GetValue<bool>() != true) throw new Exception("JSON decoding failed.");
        var sse = "event: message\ndata: {\"method\":\"progress\"}\n\nevent: message\ndata: {\"id\":2,\"result\":{\"ok\":true}}\n\n";
        if (Response(sse, 2)?["ok"]?.GetValue<bool>() != true) throw new Exception("SSE notification decoding failed.");
        try { Response("{\"id\":3,\"result\":{}}", 2); throw new Exception("Wrong response ID was accepted."); } catch (InvalidDataException) { }
        if (Percentile(new double[] { 1, 3, 2, 4 }, 0.95) != 4 || Percentile(Array.Empty<double>(), 0.5) is not null) throw new Exception("Percentiles failed.");
        var withNotice = JsonNode.Parse("{\"content\":[{\"type\":\"text\",\"text\":\"Read the guide first.\"},{\"type\":\"text\",\"text\":\"{\\\"success\\\":true,\\\"value\\\":{\\\"ok\\\":true}}\"}]}");
        if (ToolValue(withNotice)?["ok"]?.GetValue<bool>() != true) throw new Exception("Guide notices hid the tool response.");
        try { ToolValue(JsonNode.Parse("{\"structuredContent\":{\"success\":true,\"value\":{\"success\":false}}}")); throw new Exception("Nested tool failure accepted."); } catch (InvalidOperationException) { }
        var options = new QaOptions { PipeName = "test", IdePath = "test", OutputDirectory = "test" }; options.Validate();
        try { (options with { Endpoint = "http://example.com/mcp" }).Validate(); throw new Exception("Remote endpoint accepted."); } catch (ArgumentException) { }
        try { (options with { Endpoint = "http://127.0.0.1:5051/mcp" }).Validate(); throw new Exception("Debug port accepted for Release."); } catch (ArgumentException) { }
        var debug = options with { Configuration = "Debug", Endpoint = "http://127.0.0.1:5051/mcp", PipeName = "netvs-mcp-debug-test", RootSuffix = "Exp" };
        debug.Validate();
        try { (debug with { RootSuffix = "" }).Validate(); throw new Exception("Debug channel accepted without its hive."); } catch (ArgumentException) { }
        try { (debug with { PipeName = "netvs-mcp-test" }).Validate(); throw new Exception("Debug channel accepted the Release pipe."); } catch (ArgumentException) { }
        (options with { RootSuffix = "Exp" }).Validate();
        var t0 = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var outage = new OutageTracker();
        outage.Failed(t0);                                  // request started at t0, failed only after its 3 s timeout
        outage.Failed(t0.AddSeconds(3.1));                  // a later failure does not move the start
        if (outage.Succeeded(t0.AddSeconds(11)) != 11_000 || outage.LongestMilliseconds != 11_000)
            throw new Exception("Outage must be timed from the start of the first failed request.");
        outage.Failed(t0.AddSeconds(20));
        if (outage.Finish(t0.AddSeconds(21)) != 11_000 || outage.LongestMilliseconds != 11_000) throw new Exception("Open outage at the end was not counted.");
        outage.Failed(t0.AddSeconds(30));
        if (outage.Finish(t0.AddSeconds(42)) != 12_000) throw new Exception("Open outage at the end was not timed from its first failed request.");
        Console.WriteLine("QA self-tests passed; no HTTP calls, VS instances, handoffs or fixture mutations performed.");
    }
}

/// <summary>
/// Tracks endpoint outages from health probes. An outage starts when the first failing request was sent, not when its
/// failure was observed, so a request that hangs until its timeout counts toward the outage.
/// </summary>
sealed class OutageTracker
{
    DateTime? down;

    public double LongestMilliseconds { get; private set; }

    public void Failed(DateTime requestStartedUtc) => down ??= requestStartedUtc;

    /// <summary>Records a successful probe; returns the closed outage's length, or null if there was none.</summary>
    public double? Succeeded(DateTime nowUtc) => Close(nowUtc);

    /// <summary>Closes an outage still open when probing stops.</summary>
    public double Finish(DateTime nowUtc)
    {
        Close(nowUtc);
        return LongestMilliseconds;
    }

    double? Close(DateTime nowUtc)
    {
        if (down is not { } since) return null;
        down = null;
        var gap = (nowUtc - since).TotalMilliseconds;
        LongestMilliseconds = Math.Max(LongestMilliseconds, gap);
        return gap;
    }
}
