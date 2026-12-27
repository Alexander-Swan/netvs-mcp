using System.Text.Json;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace NetVsMcp.E2E.Infrastructure.Mcp;

/// <summary>Both MCP endpoints of the server under test. Each named client is a separate MCP session.</summary>
internal sealed class McpConnection(Uri endpoint, Uri webEndpoint, Action<object> recordExchange) : IAsyncDisposable
{
    public const string DefaultClient = "e2e";
    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(300);

    private readonly HttpClient _http =
        new(new KnownLengthHandler(new SocketsHttpHandler { PooledConnectionIdleTimeout = TimeSpan.FromSeconds(4) }))
        {
            Timeout = Timeout.InfiniteTimeSpan,
        };

    private readonly Dictionary<(string Client, bool Web), Task<McpClient>> _clients = [];
    private readonly Lock _gate = new();

    public Uri Endpoint { get; } = endpoint;

    /// <summary>
    /// Off while a case reads the same thing many thousand times. Failed replies are always recorded.
    /// </summary>
    public bool RecordReplies { get; set; } = true;

    public async Task<ToolInventory> ReadInventoryAsync()
    {
        var tools = new List<ToolInfo>();

        foreach (var web in new[] { false, true })
        {
            var client = await ClientAsync(DefaultClient, web);

            foreach (var tool in await client.ListToolsAsync())
            {
                var parameters = tool.JsonSchema.TryGetProperty("properties", out var properties)
                    ? properties.EnumerateObject()
                        .Select(property => property.Name)
                        .ToHashSet()
                    : [];

                tools.Add(
                    new ToolInfo(
                        tool.Name,
                        web,
                        tool.ProtocolTool.Annotations?.ReadOnlyHint == true,
                        parameters,
                        tool.Description));
            }
        }

        return new ToolInventory(tools);
    }

    /// <summary>
    /// Sends one tool call exactly once and records it. A call that fails in transport is reported as such and never
    /// sent again: the server may have carried it out.
    /// </summary>
    public async Task<ToolReply> CallAsync(
        string? caseId,
        string tool,
        IReadOnlyDictionary<string, object?> arguments,
        bool web,
        string client = DefaultClient,
        TimeSpan? timeout = null)
    {
        var started = DateTime.UtcNow;
        var clock = Stopwatch.StartNew();
        JsonElement? response = null;
        string? transportError = null;
        ToolReply reply;

        try
        {
            using var limit = new CancellationTokenSource(timeout ?? DefaultTimeout);
            var session = await ClientAsync(client, web);

            var values = arguments.ToDictionary(
                argument => argument.Key,
                argument => (object?)JsonSerializer.SerializeToElement(argument.Value));

            var result = await session.CallToolAsync(tool, values, cancellationToken: limit.Token);
            response = JsonSerializer.SerializeToElement(result, McpJsonUtilities.DefaultOptions);
            var text = result.Content.OfType<TextContentBlock>().FirstOrDefault()?.Text ?? "";
            reply = new ToolReply(result.IsError != true, text, clock.ElapsedMilliseconds);
        }
        catch (McpProtocolException exception)
        {
            reply = new ToolReply(
                false,
                Json.Write(new { code = (int)exception.ErrorCode, message = exception.Message }),
                clock.ElapsedMilliseconds);

            response = JsonSerializer.SerializeToElement(new { error = reply.Text });
        }
        catch (Exception exception)
            when (exception is HttpRequestException
                or IOException
                or OperationCanceledException
                or McpException
                or JsonException
                or InvalidOperationException)
        {
            transportError = $"{exception.GetType().Name}: {exception.Message}";
            reply = new ToolReply(false, ToolReply.TransportPrefix + transportError, clock.ElapsedMilliseconds);
        }

        recordExchange(new
        {
            @case = caseId,
            client,
            endpoint = (web ? webEndpoint : Endpoint).AbsoluteUri,
            tool,
            arguments,
            start = started.ToString("O"),
            end = DateTime.UtcNow.ToString("O"),
            elapsedMs = clock.ElapsedMilliseconds,
            response = RecordReplies || !reply.Succeeded ? response : null,
            transportError,
        });

        return reply;
    }

    /// <summary>Forgets every MCP session, for example after another instance took over the router.</summary>
    public async Task ResetAsync()
    {
        Task<McpClient>[] clients;

        lock (_gate)
        {
            clients = [.. _clients.Values];
            _clients.Clear();
        }

        foreach (var client in clients)
        {
            try
            {
                await (await client).DisposeAsync();
            }
            catch (Exception exception)
                when (exception is HttpRequestException or IOException or OperationCanceledException or McpException)
            {
                // The server that held this session may already be gone.
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        await ResetAsync();
        _http.Dispose();
    }

    private Task<McpClient> ClientAsync(string name, bool web)
    {
        lock (_gate)
        {
            if (_clients.TryGetValue((name, web), out var existing) && !existing.IsFaulted && !existing.IsCanceled)
            {
                return existing;
            }

            return _clients[(name, web)] = ConnectAsync(name, web);
        }
    }

    private Task<McpClient> ConnectAsync(string name, bool web) => McpClient.CreateAsync(
        new HttpClientTransport(
            new HttpClientTransportOptions
            {
                Endpoint = web ? webEndpoint : Endpoint,
                TransportMode = HttpTransportMode.StreamableHttp
            },
            _http),
        new McpClientOptions { ClientInfo = new Implementation { Name = name, Version = "1" } });
}
