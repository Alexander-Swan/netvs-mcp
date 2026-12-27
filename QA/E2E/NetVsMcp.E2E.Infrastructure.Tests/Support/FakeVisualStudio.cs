using System.Net;
using System.Text.Json.Nodes;
using JsonValue = NetVsMcp.E2E.Infrastructure.Checks.JsonValue;

namespace NetVsMcp.E2E.Infrastructure.Tests.Support;

/// <summary>
/// An MCP server on a free loopback port that answers like an idle Visual Studio with the fixture solution open.
/// A test replaces single tools and looks at what arrived.
/// </summary>
internal sealed class FakeVisualStudio : IAsyncDisposable
{
    public delegate (bool Succeeded, string Text) Tool(Dictionary<string, object?> arguments);

    private static readonly string[] Changing =
    [
        "session_automation_control", "build_solution", "build_cancel", "debug_start", "debug_stop", "debug_restart",
        "solution_open", "solution_close", "execute_command", "startup_project_set", "breakpoint_set",
        "breakpoint_remove", "breakpoint_group_remove", "tracepoint_remove", "tracepoint_data_clear", "document_close",
        "document_write", "document_save", "edit_reject", "edit_approve", "dialog_respond", "nuget_update",
        "exception_settings_set", "rename_symbol_apply", "window_activate", "task_list_add", "task_list_remove",
    ];

    private readonly HttpListener _listener;
    private readonly Dictionary<string, Tool> _tools = [];
    private readonly Lock _gate = new();
    private readonly Task _serving;
    private int _chunkedRequests;

    public FakeVisualStudio()
    {
        (_listener, Endpoint) = Listen();

        foreach (var name in Changing)
        {
            Answer(name, "{}");
        }

        foreach (var name in new[]
        {
            "dialog_list",
            "document_list",
            "edit_list_pending",
            "breakpoint_list",
            "process_list_debugged"
        })
        {
            Answer(name, "[]");
        }

        Answer("session_automation_control", """{"paused":false}""");
        Answer("debug_get_mode", "\"dbgDesignMode\"");
        Answer("breakpoint_group_list", "{}");
        Answer("task_list_get", """{"items":[]}""");
        Answer("startup_project_get", "\"QaConsole\"");
        Answer("build_configuration_get", """{"configuration":"Debug"}""");
        Answer("document_read", """{"text":""}""");
        Answer("tracepoint_data", """{"records":[],"nextSequence":0}""");
        _serving = ServeAsync();
    }

    public Uri Endpoint { get; }

    public List<(string Tool, Dictionary<string, object?> Arguments)> Received { get; } = [];

    /// <summary>Calls of this tool reach the server, but the connection breaks before the reply.</summary>
    public string? BreaksOn { get; set; }

    /// <summary>Requests without a Content-Length.</summary>
    public int ChunkedRequests => _chunkedRequests;

    public int CountOf(string tool)
    {
        lock (_gate) return Received.Count(request => request.Tool == tool);
    }

    public void Answer(string tool, string json) => Answer(tool, _ => (true, json));

    public void Refuse(string tool, string json) => Answer(tool, _ => (false, json));

    public void Answer(string tool, Tool answer)
    {
        lock (_gate) _tools[tool] = answer;
    }

    /// <summary>One reply after the other; the last one repeats.</summary>
    public void AnswerInTurn(string tool, params (bool, string)[] replies)
    {
        var next = 0;
        Answer(tool, _ => replies[Math.Min(next++, replies.Length - 1)]);
    }

    public async ValueTask DisposeAsync()
    {
        _listener.Close();
        await _serving;
    }

    private static (HttpListener Listener, Uri Endpoint) Listen()
    {
        for (var port = 20_000 + Random.Shared.Next(20_000); ; port++)
        {
            // A listener that failed to start is closed, so each attempt needs a new one.
            var listener = new HttpListener();
            listener.Prefixes.Add($"http://127.0.0.1:{port}/");

            try
            {
                listener.Start();

                return (listener, new Uri($"http://127.0.0.1:{port}/mcp"));
            }
            catch (HttpListenerException) when (port < 60_000)
            {
                // The port is taken.
            }
        }
    }

    private async Task ServeAsync()
    {
        while (true)
        {
            HttpListenerContext context;

            try
            {
                context = await _listener.GetContextAsync();
            }
            catch (Exception exception) when (exception is HttpListenerException or ObjectDisposedException)
            {
                return;
            }

            _ = Task.Run(() => Handle(context));
        }
    }

    private void Handle(HttpListenerContext context)
    {
        try
        {
            using var response = context.Response;

            if (context.Request.Url!.AbsolutePath == "/health")
            {
                response.OutputStream.Write("""{"status":"running"}"""u8);

                return;
            }

            if (context.Request.HttpMethod != "POST")
            {
                response.StatusCode = 405;

                return;
            }

            if (context.Request.ContentLength64 < 0)
            {
                Interlocked.Increment(ref _chunkedRequests);
            }

            var request = JsonNode.Parse(context.Request.InputStream)!;

            if (request["id"] is not { } id)
            {
                response.StatusCode = 202;

                return;
            }

            var web = context.Request.Url!.AbsolutePath.EndsWith("-wu", StringComparison.Ordinal);

            JsonNode? result = (string?)request["method"] switch
            {
                "initialize" => new JsonObject
                {
                    ["protocolVersion"] = request["params"]!["protocolVersion"]!.DeepClone(),
                    ["capabilities"] = new JsonObject { ["tools"] = new JsonObject() },
                    ["serverInfo"] = new JsonObject { ["name"] = "fake", ["version"] = "1" },
                },
                "tools/list" => new JsonObject { ["tools"] = web ? new JsonArray() : ListTools() },
                "tools/call" => Call((string)request["params"]!["name"]!, request["params"]!["arguments"]),
                _ => new JsonObject(),
            };

            if (result is null)
            {
                response.Abort();

                return;
            }

            var reply = new JsonObject { ["jsonrpc"] = "2.0", ["id"] = id.DeepClone(), ["result"] = result };

            response.ContentType = "application/json";
            response.OutputStream.Write(Encoding.UTF8.GetBytes(reply.ToJsonString()));
        }
        catch (Exception exception)
            when (exception is HttpListenerException or ObjectDisposedException or InvalidOperationException)
        {
            // The client or the test has gone.
        }
    }

    private JsonArray ListTools()
    {
        lock (_gate)
        {
            return new JsonArray([.. _tools.Keys.Select(name => (JsonNode)new JsonObject
            {
                ["name"] = name,
                ["description"] = "",
                ["inputSchema"] = new JsonObject
                {
                    ["type"] = "object",
                    ["properties"] = new JsonObject { ["sessionId"] = new JsonObject { ["type"] = "string" } }
                },
                ["annotations"] = new JsonObject { ["readOnlyHint"] = !Changing.Contains(name) },
            })]);
        }
    }

    private JsonObject? Call(string tool, JsonNode? arguments)
    {
        var values = (Dictionary<string, object?>)JsonValue.ParseOrText(arguments?.ToJsonString() ?? "{}")!;
        bool succeeded;
        string text;

        // One call at a time, so that a test's answers need no locking of their own.
        lock (_gate)
        {
            Received.Add((tool, values));

            if (tool == BreaksOn)
            {
                return null;
            }

            (succeeded, text) = _tools.TryGetValue(tool, out var answer) ? answer(values) : (false, "\"unknown tool\"");
        }

        return new JsonObject
        {
            ["isError"] = !succeeded,
            ["content"] = new JsonArray(new JsonObject { ["type"] = "text", ["text"] = text })
        };
    }
}
