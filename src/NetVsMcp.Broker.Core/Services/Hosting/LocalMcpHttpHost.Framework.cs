#if NET472
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using EmbedIO;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using NetVsMcp.Broker.Core.ToolServices;
using NetVsMcp.Contracts;
using NetVsMcp.Contracts.Routing;

namespace NetVsMcp.Broker.Services;

// The SDK's protocol transport supports net472; its ASP.NET Core adapter does not.
// A managed listener avoids HTTP.sys URL reservations and administrator requirements.
internal sealed class LocalMcpHttpHost : IAsyncDisposable
{
    private const int MaxBodyLength = 30_000_000;
    private static readonly TimeSpan DrainTimeout = TimeSpan.FromSeconds(3);
    private static readonly JsonSerializerOptions Serializer = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        TypeInfoResolver = JsonSerializerOptions.Default.TypeInfoResolver,
        Converters = { new JsonStringEnumConverter() }
    };
    private readonly BrokerOptions options;
    private readonly BrokerToolService tools;
    private readonly BestPracticeGuideCatalog guides;
    private readonly BestPracticeGuideSurfacer surfacer;
    private readonly IMcpResponseFormatter formatter;
    private readonly HashSet<Task> requests = new();
    private readonly object gate = new();
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, Lazy<McpServerOptions>> surfaces = new(StringComparer.Ordinal);
    private EmbedIO.Net.HttpListener? listener;
    private CancellationTokenSource? stopping;
    private Task? accepting;

    public LocalMcpHttpHost(BrokerOptions options, BrokerToolService tools, BestPracticeGuideCatalog guides, IMcpResponseFormatter formatter)
    { this.options = options; this.tools = tools; this.guides = guides; this.formatter = formatter; surfacer = new(guides); }

    public bool IsRunning => listener?.IsListening == true;

    public Task StartAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (IsRunning) return Task.CompletedTask;
        if (!Uri.TryCreate(options.McpEndpoint, UriKind.Absolute, out var endpoint) ||
            endpoint.Scheme != "http" || !(endpoint.Host == "localhost" ||
            IPAddress.TryParse(endpoint.Host, out var address) && IPAddress.IsLoopback(address)))
            throw new InvalidOperationException("The HTTP endpoint must use a loopback HTTP address.");
        // Reflection and schema generation are cold-start work. Finish them before
        // advertising a healthy listener so the first client does not pay that cost.
        CreateOptions(webAutomation: false, profile: null);
        CreateOptions(webAutomation: true, profile: null);
        token.ThrowIfCancellationRequested();
        var next = new EmbedIO.Net.HttpListener();
        var port = endpoint.Port;
        if (port == 0)
        {
            var probe = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            port = ((IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();
        }
        next.AddPrefix($"http://127.0.0.1:{port}/");
        try { next.Start(); }
        catch (Exception ex) when (HttpPortConflictException.IsAddressInUse(ex))
        { next.Dispose(); throw new HttpPortConflictException(port, ex); }
        catch { next.Dispose(); throw; }
        try { ListenerSocketInheritance.Disable(IPAddress.Loopback, port); }
        catch { next.Dispose(); throw; }
        listener = next;
        stopping = new CancellationTokenSource();
        accepting = AcceptAsync(next, stopping.Token);
        return Task.CompletedTask;
    }

    public async Task StopAsync()
    {
        if (listener is null) return;
        stopping!.Cancel();
        listener.Stop();
        try { if (accepting is not null) await accepting.ConfigureAwait(false); }
        catch (OperationCanceledException) { }
        Task[] pending;
        lock (gate) pending = requests.ToArray();
        await Task.WhenAll(pending).ConfigureAwait(false);
        listener.Dispose();
        listener = null;
        stopping.Dispose();
        stopping = null;
    }

    public async ValueTask DisposeAsync() => await StopAsync().ConfigureAwait(false);

    private async Task AcceptAsync(EmbedIO.Net.HttpListener source, CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            IHttpContextImpl context;
            try { context = await source.GetContextAsync(token).ConfigureAwait(false); }
            catch (Exception) when (token.IsCancellationRequested) { break; }
            var task = ServeAsync(context, token);
            lock (gate) requests.Add(task);
            _ = task.ContinueWith(done => { lock (gate) requests.Remove(done); },
                CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        }
    }

    private async Task ServeAsync(IHttpContextImpl context, CancellationToken token)
    {
        ChunkedRequestBody? chunked = null;
        try
        {
            var request = context.Request;
            var response = context.Response;
            if (request.Headers["Transfer-Encoding"] is not null)
            {
                if (!ChunkedRequestBody.IsChunked(request))
                { response.KeepAlive = false; response.StatusCode = 501; return; }
                chunked = ChunkedRequestBody.Open(request);
            }
            var path = request.Url.AbsolutePath.TrimEnd('/');
            var origin = request.Headers["Origin"];
            if (origin is not null && (!Uri.TryCreate(origin, UriKind.Absolute, out var originUri) ||
                originUri.Port != request.Url.Port || !(originUri.Host == "localhost" ||
                    IPAddress.TryParse(originUri.Host, out var originAddress) && IPAddress.IsLoopback(originAddress))))
            { response.StatusCode = 403; return; }

            if (request.HttpMethod == "GET" && (path == "" || path == "/health"))
            {
                await WriteJsonAsync(response, path == "/health"
                    ? (object)new { status = "running", endpoint = options.McpEndpoint }
                    : new { name = "NetVsMcp", transport = "MCP Streamable HTTP", endpoint = options.McpEndpoint,
                        mcp = "/mcp", mcpWebAutomation = "/mcp-wu", logs = "/logs", health = "/health" }, token);
                return;
            }
            if (request.HttpMethod == "GET" && path == "/logs")
            {
                var query = request.QueryString;
                var result = tools.VsGetLogs(int.TryParse(query["maxFiles"], out var files) ? files : 5,
                    int.TryParse(query["maxCharsPerFile"], out var chars) ? chars : 20000, query["minLevel"]);
                response.StatusCode = result.Success ? 200 : 400;
                await WriteJsonAsync(response, result.Success ? (object?)result.Value : result, token);
                return;
            }
            if (path != "/mcp" && path != "/mcp-wu") { response.StatusCode = 404; return; }
            if (request.HttpMethod != "POST") { response.StatusCode = 405; return; }
            if (request.ContentType?.StartsWith("application/json", StringComparison.OrdinalIgnoreCase) != true)
            { response.StatusCode = 415; return; }
            var accept = request.Headers["Accept"] ?? "";
            if (!accept.Contains("application/json", StringComparison.OrdinalIgnoreCase) || !accept.Contains("text/event-stream", StringComparison.OrdinalIgnoreCase))
            { response.StatusCode = 406; return; }
            var protocol = request.Headers["MCP-Protocol-Version"];
            if (protocol is not null && protocol is not ("2024-11-05" or "2025-03-26" or "2025-06-18" or "2025-11-25"))
            { response.StatusCode = 400; return; }
            if (!string.IsNullOrEmpty(request.Headers["Mcp-Session-Id"]))
            { response.StatusCode = 400; return; }
            var profile = request.QueryString["profile"];
            if (!string.IsNullOrWhiteSpace(profile) && !ToolDiscoveryProfile.Names.Contains(profile!.ToLowerInvariant()))
            { response.StatusCode = 400; return; }

            // Cap input independently of Content-Length (including chunked requests).
            using var input = new MemoryStream();
            var buffer = new byte[8192];
            try
            {
                int count;
                while ((count = await (chunked?.ReadAsync(buffer, token) ??
                    request.InputStream.ReadAsync(buffer, 0, buffer.Length, token)).ConfigureAwait(false)) > 0)
                {
                    if (input.Length + count > MaxBodyLength) { response.StatusCode = 413; return; }
                    input.Write(buffer, 0, count);
                }
            }
            catch (InvalidDataException) { response.StatusCode = 400; return; }
            input.Position = 0;
            JsonRpcMessage? message;
            try { message = await JsonSerializer.DeserializeAsync<JsonRpcMessage>(input, cancellationToken: token); }
            catch (JsonException) { response.StatusCode = 400; return; }
            if (message is null) { response.StatusCode = 400; return; }
            await using var transport = new StreamableHttpServerTransport { Stateless = true };
            using var requestStop = CancellationTokenSource.CreateLinkedTokenSource(token);
            await using var server = McpServer.Create(transport, CreateOptions(path == "/mcp-wu", profile));
            var running = server.RunAsync(requestStop.Token);
            try
            {
                if (message is JsonRpcRequest)
                {
                    response.ContentType = "text/event-stream";
                    response.SendChunked = true;
                }
                if (!await transport.HandlePostRequestAsync(message, response.OutputStream, token).ConfigureAwait(false))
                {
                    response.SendChunked = false;
                    response.ContentLength64 = 0;
                    response.StatusCode = 202;
                }
            }
            finally
            {
                requestStop.Cancel();
                try { await running.ConfigureAwait(false); }
                catch (OperationCanceledException) { }
            }
        }
        catch (Exception ex)
        {
            Trace.TraceWarning("NetVsMcp HTTP request failed: {0}", ex);
            try
            {
                Directory.CreateDirectory(options.EffectiveLogsDirectory);
                using var process = Process.GetCurrentProcess();
                var path = Path.Combine(options.EffectiveLogsDirectory, $"host-{DateTime.UtcNow:yyyyMMdd}-{process.Id}.log");
                lock (gate) File.AppendAllText(path, $"{DateTimeOffset.UtcNow:O} {ex}\n");
            }
            catch (Exception loggingError) { Trace.TraceWarning("NetVsMcp host logging failed: {0}", loggingError.Message); }
            try { context.Response.StatusCode = 500; }
            catch (InvalidOperationException) { /* The response stream may already be committed. */ }
        }
        finally
        {
            // Unread chunks would be taken for the next request.
            if (chunked is { IsComplete: false } &&
                !await chunked.TryDrainAsync(MaxBodyLength, DrainTimeout, token).ConfigureAwait(false))
            {
                try { context.Response.KeepAlive = false; }
                catch (InvalidOperationException) { /* The response stream may already be committed. */ }
            }
            // EmbedIO sends nothing at all, not even the status, for a response whose stream was never opened.
            _ = context.Response.OutputStream;
            context.Close();
        }
    }

    private McpServerOptions CreateOptions(bool webAutomation, string? profile)
    {
        var normalized = profile?.ToLowerInvariant();
        var template = surfaces.GetOrAdd((webAutomation ? "web:" : "core:") + normalized,
            _ => new Lazy<McpServerOptions>(() => BuildOptions(webAutomation, normalized))).Value;
        return new McpServerOptions
        {
            ServerInfo = template.ServerInfo, ServerInstructions = template.ServerInstructions,
            ToolCollection = template.ToolCollection, ResourceCollection = template.ResourceCollection, Filters = template.Filters
        };
    }

    private McpServerOptions BuildOptions(bool webAutomation, string? profile)
    {
        var selected = new McpServerPrimitiveCollection<McpServerTool>();
        var descriptors = BrokerToolService.DiscoveryDescriptors.ToDictionary(t => t.Name, StringComparer.Ordinal);
        foreach (var targetToolService in tools.ToolInstances)
        foreach (var method in targetToolService.GetType().GetMethods())
        {
            var attribute = method.GetCustomAttribute<McpServerToolAttribute>();
            if (attribute is null) continue;
            var tool = McpServerTool.Create(method, targetToolService, new McpServerToolCreateOptions { SerializerOptions = Serializer });
            var name = tool.ProtocolTool.Name;
            if (McpEndpointRouting.IsWebAutomationTool(name) != webAutomation ||
                (!webAutomation && descriptors.TryGetValue(name, out var descriptor) && !ToolDiscoveryProfile.Includes(profile, descriptor))) continue;
            selected.Add(tool);
        }
        var resources = new McpServerResourceCollection();
        var target = new BestPracticeGuideResources(guides);
        foreach (var method in typeof(BestPracticeGuideResources).GetMethods())
            if (method.GetCustomAttribute<McpServerResourceAttribute>() is not null)
                resources.Add(McpServerResource.Create(method, target));

        return new McpServerOptions
        {
            ServerInfo = new Implementation { Name = "NetVsMcp", Version = typeof(LocalMcpHttpHost).Assembly.GetName().Version!.ToString() },
            ToolCollection = selected,
            ResourceCollection = resources,
            ServerInstructions = selected.Any(t => formatter.Handles(t.ProtocolTool.Name))
                ? "Tool results use reduced JSON without success/value wrappers. Source paths are solution-relative when possible and locations use file:line:column. Call failures set isError and retain an error message and any recovery metadata." : null,
            Filters = new McpServerFilters
            {
              Request = new McpRequestFilters
              {
                CallToolFilters = [next => async (request, ct) =>
                {
                    var result = ToolArgumentValidator.Validate(request) ?? await next(request, ct);
                    if (request.Params is { } parameters && formatter.Handles(parameters.Name))
                        formatter.Apply(result, parameters.Name, tools.GetResponseSolutionPath(parameters.Arguments), parameters.Arguments);
                    ToolFailureMarker.Apply(result);
                    surfacer.AppendGuideIfFirstUse(request, result);
                    return result;
                }]
              }
            }
        };
    }

    private static async Task WriteJsonAsync(IHttpResponse response, object? value, CancellationToken token)
    {
        response.ContentType = "application/json";
        var bytes = JsonSerializer.SerializeToUtf8Bytes(value, Serializer);
        response.ContentLength64 = bytes.Length;
        await response.OutputStream.WriteAsync(bytes, 0, bytes.Length, token).ConfigureAwait(false);
    }
}
#endif
