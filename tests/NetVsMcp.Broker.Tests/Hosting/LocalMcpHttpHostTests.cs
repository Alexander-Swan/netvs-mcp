using System.IO.Pipes;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using NetVsMcp.Broker.Core.ToolServices;
using NetVsMcp.Broker.Services;
using NetVsMcp.Contracts.Automation;
using NetVsMcp.Contracts.Debugging;
using NetVsMcp.Contracts.Diagnostics;
using NetVsMcp.Contracts.Editing;
using NetVsMcp.Contracts.Guides;
using NetVsMcp.Contracts.Logging;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Routing;
using NetVsMcp.Contracts.Sessions;
using StreamJsonRpc;

namespace NetVsMcp.Broker.Tests.Hosting;

public sealed class LocalMcpHttpHostTests
{
    private readonly Xunit.Abstractions.ITestOutputHelper _output;

    public LocalMcpHttpHostTests(Xunit.Abstractions.ITestOutputHelper output) => _output = output;

    [Fact]
    public async Task OccupiedHttpPortIncludesActionableBrokerAndRetryGuidance()
    {
        var blocker = new TcpListener(IPAddress.Loopback, 0);
        blocker.Start();
        var port = ((IPEndPoint)blocker.LocalEndpoint).Port;
        var runtime = CreateRuntime($"http://127.0.0.1:{port}");
        try
        {
            var error = await Assert.ThrowsAsync<HttpPortConflictException>(() => runtime.StartAsync(CancellationToken.None));
            Assert.Equal(port, error.Port);
            Assert.Contains("standalone NetVsMcp broker", error.Message);
            Assert.Contains("retry automatically", error.Message);
        }
        finally { blocker.Stop(); await runtime.StopAsync(); }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task StartupDoesNotReadOrWriteGenericOperationHistory(bool legacyHistory)
    {
        var port = GetAvailablePort();
        var directory = Path.Combine(Path.GetTempPath(), "NetVsMcp.Broker.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, $"operations-{port}.json");
        if (legacyHistory) File.WriteAllText(path, "invalid legacy history");
        var runtime = CreateRuntime($"http://127.0.0.1:{port}", sessionsDirectory: directory);
        await runtime.StartAsync(CancellationToken.None);
        try
        {
            using var http = new HttpClient { BaseAddress = new Uri($"http://127.0.0.1:{port}") };
            var tools = await ListToolNamesAsync(http, "/mcp");
            Assert.DoesNotContain(tools, name => name.StartsWith("operation_", StringComparison.Ordinal));
            Assert.Contains("build_solution", tools);
            Assert.Contains("build_status", tools);
            Assert.Contains("test_results_page", tools);
            Assert.Contains("debug_status", tools);
            Assert.Contains("debug_run_to", tools);
        }
        finally { await runtime.StopAsync(); }
        if (legacyHistory) Assert.Equal("invalid legacy history", File.ReadAllText(path));
        else Assert.False(File.Exists(path));
        Assert.False(File.Exists(path + ".tmp"));
    }

    [Fact]
    public async Task DiscoveryProfilesFilterToolsAndRejectHiddenCalls()
    {
        var port = GetAvailablePort();
        var runtime = CreateRuntime($"http://127.0.0.1:{port}");
        await runtime.StartAsync(CancellationToken.None);
        try
        {
            using var http = new HttpClient { BaseAddress = new Uri($"http://127.0.0.1:{port}") };
            var all = await ListToolNamesAsync(http, "/mcp");
            var debug = await ListToolNamesAsync(http, "/mcp?profile=debug");
            Assert.True(debug.Count < all.Count);
            Assert.Contains("debug_snapshot", debug);
            Assert.Contains("debug_status", debug);
            Assert.DoesNotContain("document_write", debug);
            using var response = await PostMcpAsync(http, "/mcp?profile=debug", new { jsonrpc = "2.0", id = 3, method = "tools/call",
                @params = new { name = "document_write", arguments = new { path = "never.cs", text = "never" } } });
            Assert.Contains("error", await response.Content.ReadAsStringAsync());
        }
        finally { await runtime.StopAsync(); }
    }

    [Theory]
    [InlineData(null, 1)]
    [InlineData("references/documents.md", 2)]
    public async Task SuccessfulEntrypointReadPreventsRedundantToolGuideContent(string? reference, int expectedBlocks)
    {
        var port = GetAvailablePort();
        var runtime = CreateRuntime($"http://127.0.0.1:{port}");
        await runtime.StartAsync(CancellationToken.None);
        try
        {
            using var http = new HttpClient { BaseAddress = new Uri($"http://127.0.0.1:{port}") };
            using var init = await InitializeMcpAsync(http, "/mcp", 1);
            init.EnsureSuccessStatusCode();
            using var read = await PostMcpAsync(http, new { jsonrpc = "2.0", id = 2, method = "tools/call",
                @params = new { name = "netvs_get_best_practices", arguments = new { guide = "edit-visual-studio", file = reference } } });
            var guide = await ReadMcpToolResponseAsync<BestPracticeGuideToolResult>(read);
            Assert.True(guide.Success);
            Assert.Single(guide.Value!.Guides);
            using var call = await PostMcpAsync(http, new { jsonrpc = "2.0", id = 3, method = "tools/call",
                @params = new { name = "document_read", arguments = new { path = "missing.cs" } } });
            Assert.Equal(expectedBlocks, (await ReadMcpToolContentTextAsync(call)).Count);
        }
        finally { await runtime.StopAsync(); }
    }

    [Theory]
    [InlineData("http://127.0.0.1:0")]
    [InlineData("http://localhost:0")]
    public async Task StartAsync_StartsMcpHttpTransportOnLoopback(string endpoint)
    {
        var runtime = CreateRuntime(endpoint);

        await runtime.StartAsync(CancellationToken.None);

        Assert.True(runtime.IsHttpEndpointRunning);

        await runtime.StopAsync();
        Assert.False(runtime.IsHttpEndpointRunning);
    }

    [Fact]
    public async Task StartAsync_RejectsNonLoopbackEndpoint()
    {
        var runtime = CreateRuntime("http://192.0.2.10:5050");

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => runtime.StartAsync(CancellationToken.None));

        Assert.Contains("loopback", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task McpEndpoint_InitializesAndListsBrokerTools()
    {
        var port = GetAvailablePort();
        var runtime = CreateRuntime($"http://127.0.0.1:{port}");

        await runtime.StartAsync(CancellationToken.None);

        try
        {
            using var http = new HttpClient
            {
                BaseAddress = new Uri($"http://127.0.0.1:{port}")
            };

            using var initialize = await PostMcpAsync(http, new
            {
                jsonrpc = "2.0",
                id = 1,
                method = "initialize",
                @params = new
                {
                    protocolVersion = "2025-11-25",
                    capabilities = new { },
                    clientInfo = new
                    {
                        name = "NetVsMcp.Broker.Tests",
                        version = "1.0"
                    }
                }
            });
            initialize.EnsureSuccessStatusCode();

            using var listTools = await PostMcpAsync(http, new
            {
                jsonrpc = "2.0",
                id = 2,
                method = "tools/list",
                @params = new { }
            });
            listTools.EnsureSuccessStatusCode();

            var body = await listTools.Content.ReadAsStringAsync();
            Assert.Contains("vs_list_sessions", body);
            Assert.Contains("vs_get_status", body);
            Assert.Contains("get_help", body);
            Assert.DoesNotContain("vs_get_capabilities", body);
            Assert.DoesNotContain("session_capabilities", body);
            Assert.DoesNotContain("\"name\":\"session_snapshot\"", body.Replace(" ", string.Empty));
            Assert.DoesNotContain("vs_owned_instances", body);
            foreach (var removed in new[] { "operation_start", "operation_status", "operation_result", "operation_cancel", "operation_list" })
                Assert.DoesNotContain($"\"name\":\"{removed}\"", body.Replace(" ", string.Empty));
            Assert.Contains("netvs_get_best_practices", body);
            Assert.Contains("Solution-relative or absolute path; use forward slashes.", body);
            Assert.DoesNotContain("Document/editor tools name this parameter", body);
            // Report catalog growth without forcing essential guidance under a byte ceiling.
            // Verify discovery completeness and parameter guidance instead.
            using var catalog = JsonDocument.Parse(body[body.IndexOf('{')..]);
            var catalogBytes = JsonSerializer.SerializeToUtf8Bytes(catalog.RootElement.GetProperty("result").GetProperty("tools"),
                new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
            _output.WriteLine($"Default tool catalog: {catalogBytes.Length:N0} UTF-8 bytes.");
            var catalogTools = catalog.RootElement.GetProperty("result").GetProperty("tools").EnumerateArray()
                .ToDictionary(tool => tool.GetProperty("name").GetString()!);
            Assert.Equal(BrokerToolService.DiscoveryDescriptors
                .Where(tool => tool.McpEndpointPath == McpEndpointRouting.DefaultEndpointPath).Select(tool => tool.Name).OrderBy(value => value),
                catalogTools.Keys.OrderBy(value => value));
            Assert.All(catalogTools.Values, tool => Assert.False(StringGuard.IsNullOrWhiteSpace(tool.GetProperty("description").GetString())));
            Assert.DoesNotContain("\"default\":null", body);
            var readProperties = catalogTools["document_read"].GetProperty("inputSchema").GetProperty("properties");
            Assert.Equal("string", readProperties.GetProperty("sessionId").GetProperty("type").GetString());
            using var nullArgument = await PostMcpAsync(http, new { jsonrpc = "2.0", id = 20, method = "tools/call",
                @params = new { name = "get_help", arguments = new { query = (string?)null, compact = true } } });
            Assert.DoesNotContain("\"isError\":true", await nullArgument.Content.ReadAsStringAsync());
            foreach (var name in new[] { "debug_snapshot", "debug_wait_for_break" })
            {
                var properties = catalogTools[name].GetProperty("inputSchema").GetProperty("properties");
                var includeDescription = properties.GetProperty("include").GetProperty("description").GetString();
                Assert.Contains("callStack", includeDescription);
                Assert.Contains("locals", includeDescription);
                Assert.Contains("[]", includeDescription);
                Assert.Contains("1-based", properties.GetProperty("stackFrame").GetProperty("description").GetString());
                Assert.Contains("hasMore", catalogTools[name].GetProperty("description").GetString());
            }
            Assert.Contains("tracepoint", catalogTools["breakpoint_set"].GetProperty("description").GetString());
            var breakpointProperties = catalogTools["breakpoint_set"].GetProperty("inputSchema").GetProperty("properties");
            Assert.Contains("greaterThanOrEqual", breakpointProperties.GetProperty("hitCountType").GetProperty("description").GetString());
            Assert.Contains("Only enable", breakpointProperties.GetProperty("dependsOnBreakpointName").GetProperty("description").GetString());
            var editProperties = catalogTools["edit_preview"].GetProperty("inputSchema").GetProperty("properties");
            foreach (var operation in new[] { "write", "insert", "replace" })
                Assert.Contains(operation, editProperties.GetProperty("operation").GetProperty("description").GetString());
            Assert.Contains("Required", editProperties.GetProperty("text").GetProperty("description").GetString());
            foreach (var name in new[] { "test_discover", "test_run", "test_run_and_get_results", "test_debug" })
            {
                var properties = catalogTools[name].GetProperty("inputSchema").GetProperty("properties");
                var backendDescription = properties.GetProperty("backend").GetProperty("description").GetString();
                Assert.Contains("cli (default", backendDescription);
                Assert.Contains("test-explorer", backendDescription);
                Assert.Contains("never fall back to CLI", backendDescription);
                Assert.Contains("required", properties.GetProperty("projectName").GetProperty("description").GetString(), StringComparison.OrdinalIgnoreCase);
                if (name == "test_discover") Assert.False(properties.TryGetProperty("filter", out _));
                else
                {
                    var filterDescription = properties.GetProperty("filter").GetProperty("description").GetString();
                    Assert.Contains("--filter", filterDescription);
                    Assert.Contains("id:<testId>", filterDescription);
                    Assert.Contains("exact", filterDescription);
                    Assert.Contains("fullyQualifiedName", filterDescription);
                }
            }
            foreach (var name in new[] { "debug_snapshot", "debug_wait_for_break", "debug_eval_many" })
            {
                var schema = catalog.RootElement.GetProperty("result").GetProperty("tools").EnumerateArray()
                    .Single(tool => tool.GetProperty("name").GetString() == name).GetProperty("inputSchema");
                Assert.False(schema.GetProperty("properties").TryGetProperty("compact", out _));
                if (schema.TryGetProperty("required", out var required))
                    Assert.DoesNotContain(required.EnumerateArray(), item => item.GetString() == "compact");
            }

            using var listResources = await PostMcpAsync(http, new
            {
                jsonrpc = "2.0",
                id = 3,
                method = "resources/list",
                @params = new { }
            });
            listResources.EnsureSuccessStatusCode();

            var resourcesBody = await listResources.Content.ReadAsStringAsync();
            Assert.Contains("guide://netvsmcp/manage-visual-studio.md", resourcesBody);
            Assert.Contains("guide://netvsmcp/build-visual-studio.md", resourcesBody);

            using var readResource = await PostMcpAsync(http, new
            {
                jsonrpc = "2.0",
                id = 4,
                method = "resources/read",
                @params = new
                {
                    uri = "guide://netvsmcp/manage-visual-studio.md"
                }
            });
            readResource.EnsureSuccessStatusCode();

            var readBody = await readResource.Content.ReadAsStringAsync();
            Assert.Contains("Visual Studio", readBody);

            using var listResourceTemplates = await PostMcpAsync(http, new
            {
                jsonrpc = "2.0",
                id = 5,
                method = "resources/templates/list",
                @params = new { }
            });
            listResourceTemplates.EnsureSuccessStatusCode();

            var resourceTemplatesBody = await listResourceTemplates.Content.ReadAsStringAsync();
            Assert.Contains("guide://netvsmcp/{guideName}/references/{fileName}", resourceTemplatesBody);

            using var readReferenceResource = await PostMcpAsync(http, new
            {
                jsonrpc = "2.0",
                id = 6,
                method = "resources/read",
                @params = new
                {
                    uri = "guide://netvsmcp/debug-visual-studio/references/breakpoints.md"
                }
            });
            readReferenceResource.EnsureSuccessStatusCode();

            var readReferenceBody = await readReferenceResource.Content.ReadAsStringAsync();
            Assert.Contains("Breakpoints And Tracepoints", readReferenceBody);
        }
        finally
        {
            await runtime.StopAsync();
        }
    }

    [Fact]
    public async Task WebAutomationTools_AreOnlyServedFromTheOptInEndpoint()
    {
        var port = GetAvailablePort();
        var runtime = CreateRuntime($"http://127.0.0.1:{port}");

        await runtime.StartAsync(CancellationToken.None);

        try
        {
            using var http = new HttpClient
            {
                BaseAddress = new Uri($"http://127.0.0.1:{port}")
            };

            var defaultEndpointTools = await ListToolNamesAsync(http, "/mcp");
            Assert.Contains("vs_list_sessions", defaultEndpointTools);
            Assert.Contains("console_get_info", defaultEndpointTools);
            Assert.DoesNotContain(defaultEndpointTools, name => McpEndpointRouting.IsWebAutomationTool(name));

            var webAutomationEndpointTools = await ListToolNamesAsync(http, "/mcp-wu");
            Assert.Contains("ui_capture_region", webAutomationEndpointTools);
            Assert.Contains("web_connect", webAutomationEndpointTools);
            Assert.Contains("web_blazor_inspect", webAutomationEndpointTools);
            Assert.Contains("web_blazor_wait_ready", webAutomationEndpointTools);
            Assert.Contains("web_blazor_get_components", webAutomationEndpointTools);
            Assert.Contains("web_blazor_get_state", webAutomationEndpointTools);
            Assert.Contains("web_blazor_trigger_event", webAutomationEndpointTools);
            Assert.Contains("web_blazor_inspect_circuit", webAutomationEndpointTools);
            Assert.Contains("web_blazor_inspect_wasm", webAutomationEndpointTools);
            Assert.All(webAutomationEndpointTools, name => Assert.True(McpEndpointRouting.IsWebAutomationTool(name)));
        }
        finally
        {
            await runtime.StopAsync();
        }
    }

    [Fact]
    public async Task WebAutomationTools_DescribeUiSelectorsAsStringMiniLanguage()
    {
        var port = GetAvailablePort();
        var runtime = CreateRuntime($"http://127.0.0.1:{port}");

        await runtime.StartAsync(CancellationToken.None);

        try
        {
            using var http = new HttpClient
            {
                BaseAddress = new Uri($"http://127.0.0.1:{port}")
            };

            using var initialize = await InitializeMcpAsync(http, "/mcp-wu", 1);
            initialize.EnsureSuccessStatusCode();

            using var listTools = await PostMcpAsync(http, "/mcp-wu", new
            {
                jsonrpc = "2.0",
                id = 2,
                method = "tools/list",
                @params = new { }
            });
            listTools.EnsureSuccessStatusCode();

            var body = await listTools.Content.ReadAsStringAsync();
            var jsonStart = body.IndexOf('{');
            Assert.True(jsonStart >= 0, $"Expected JSON response body. Body: {body}");

            using var document = JsonDocument.Parse(body[jsonStart..]);
            var tools = document.RootElement.GetProperty("result").GetProperty("tools");
            var uiFindElements = tools
                .EnumerateArray()
                .Single(tool => tool.GetProperty("name").GetString() == "ui_find_elements");
            var webConnect = tools
                .EnumerateArray()
                .Single(tool => tool.GetProperty("name").GetString() == "web_connect");
            var selector = uiFindElements
                .GetProperty("inputSchema")
                .GetProperty("properties")
                .GetProperty("selector");

            Assert.Equal("string", selector.GetProperty("type").GetString());

            var description = selector.GetProperty("description").GetString();
            Assert.Contains("selector string", description);
            Assert.Contains("type=window", description);
            Assert.Contains("Not a structured object.", description);

            var webConnectDescription = webConnect.GetProperty("description").GetString();
            Assert.Contains("only without dedicated browser tooling", webConnectDescription);
            Assert.Contains("Playwright", webConnectDescription);
            Assert.Contains("Chrome DevTools", webConnectDescription);
            foreach (var tool in tools.EnumerateArray())
            {
                var name = tool.GetProperty("name").GetString()!;
                if (name.StartsWith("web_blazor_", StringComparison.Ordinal) || name is "web_js_execute" or "web_console" or "web_network")
                    Assert.Contains("Needs web_connect to a CDP endpoint first.", tool.GetProperty("description").GetString());
            }

            var initializeBody = await initialize.Content.ReadAsStringAsync();
            using var initialized = JsonDocument.Parse(initializeBody[initializeBody.IndexOf('{')..]);
            var instructions = initialized.RootElement.GetProperty("result").GetProperty("instructions").GetString();
            Assert.Contains("guide://netvsmcp/automate-visual-studio.md", instructions);
            Assert.DoesNotContain("netvs_get_best_practices", instructions);
        }
        finally
        {
            await runtime.StopAsync();
        }
    }

    [Fact]
    public async Task DebugTools_DescribeMaxFramesAndOptionalFrameContext()
    {
        var port = GetAvailablePort();
        var runtime = CreateRuntime($"http://127.0.0.1:{port}");

        await runtime.StartAsync(CancellationToken.None);

        try
        {
            using var http = new HttpClient
            {
                BaseAddress = new Uri($"http://127.0.0.1:{port}")
            };

            using var initialize = await InitializeMcpAsync(http, "/mcp", 1);
            initialize.EnsureSuccessStatusCode();

            using var listTools = await PostMcpAsync(http, "/mcp", new
            {
                jsonrpc = "2.0",
                id = 2,
                method = "tools/list",
                @params = new { }
            });
            listTools.EnsureSuccessStatusCode();

            var body = await listTools.Content.ReadAsStringAsync();
            var jsonStart = body.IndexOf('{');
            Assert.True(jsonStart >= 0, $"Expected JSON response body. Body: {body}");

            using var document = JsonDocument.Parse(body[jsonStart..]);
            var tools = document.RootElement.GetProperty("result").GetProperty("tools");

            foreach (var toolName in new[] { "debug_snapshot", "debug_wait_for_break", "debug_get_callstack" })
            {
                var maxFrames = tools
                    .EnumerateArray()
                    .Single(tool => tool.GetProperty("name").GetString() == toolName)
                    .GetProperty("inputSchema")
                    .GetProperty("properties")
                    .GetProperty("maxFrames");

                Assert.Equal(2, maxFrames.GetProperty("default").GetInt32());
                Assert.Contains("Defaults to 2", maxFrames.GetProperty("description").GetString());
            }
            foreach (var toolName in new[] { "debug_get_locals", "debug_evaluate", "debug_eval_many", "debug_snapshot",
                "debug_wait_for_break", "watch_list", "watch_add", "debug_set_variable", "immediate_execute" })
            {
                var schema = tools.EnumerateArray().Single(tool => tool.GetProperty("name").GetString() == toolName).GetProperty("inputSchema");
                Assert.True(schema.GetProperty("properties").TryGetProperty("stackFrame", out _), toolName);
                Assert.True(schema.GetProperty("properties").TryGetProperty("threadId", out _), toolName);
                if (schema.TryGetProperty("required", out var required))
                    Assert.DoesNotContain(required.EnumerateArray(), item => item.GetString() is "stackFrame" or "threadId");
            }
            var selection = tools.EnumerateArray().Single(tool => tool.GetProperty("name").GetString() == "debug_select_frame");
            Assert.Contains(selection.GetProperty("inputSchema").GetProperty("required").EnumerateArray(), item => item.GetString() == "frameIndex");
        }
        finally
        {
            await runtime.StopAsync();
        }
    }

    [Fact]
    public async Task ToolsList_DescribesCommonArgumentNameMismatches()
    {
        var port = GetAvailablePort();
        var runtime = CreateRuntime($"http://127.0.0.1:{port}");

        await runtime.StartAsync(CancellationToken.None);

        try
        {
            using var http = new HttpClient
            {
                BaseAddress = new Uri($"http://127.0.0.1:{port}")
            };

            using var initialize = await InitializeMcpAsync(http, "/mcp", 1);
            initialize.EnsureSuccessStatusCode();

            var initializeBody = await initialize.Content.ReadAsStringAsync();
            using var initialized = JsonDocument.Parse(initializeBody[initializeBody.IndexOf('{')..]);
            var instructions = initialized.RootElement.GetProperty("result").GetProperty("instructions").GetString();
            Assert.Contains("Tool results use reduced JSON", instructions);
            Assert.Contains("netvs_get_best_practices", instructions);
            Assert.Contains("vs_list_sessions", instructions);
            Assert.DoesNotContain("Compact output", instructions);

            using var listTools = await PostMcpAsync(http, "/mcp", new
            {
                jsonrpc = "2.0",
                id = 2,
                method = "tools/list",
                @params = new { }
            });
            listTools.EnsureSuccessStatusCode();

            var body = await listTools.Content.ReadAsStringAsync();
            var jsonStart = body.IndexOf('{');
            Assert.True(jsonStart >= 0, $"Expected JSON response body. Body: {body}");

            using var document = JsonDocument.Parse(body[jsonStart..]);
            var tools = document.RootElement.GetProperty("result").GetProperty("tools");

            foreach (var toolName in new[] { "document_read", "document_open", "editor_goto_line", "selection_set" })
            {
                var tool = tools
                    .EnumerateArray()
                    .Single(candidate => candidate.GetProperty("name").GetString() == toolName);
                Assert.Contains("path, not documentPath", tool.GetProperty("description").GetString());

                var path = tool
                    .GetProperty("inputSchema")
                    .GetProperty("properties")
                    .GetProperty("path");
                Assert.Contains("argument name path, not documentPath", path.GetProperty("description").GetString());
            }

            var toolwindowShow = tools
                .EnumerateArray()
                .Single(tool => tool.GetProperty("name").GetString() == "toolwindow_show");
            Assert.Contains("caption or objectKind", toolwindowShow.GetProperty("description").GetString());
            Assert.Contains("there is no toolWindow argument", toolwindowShow.GetProperty("description").GetString());

            var immediateExecute = tools
                .EnumerateArray()
                .Single(tool => tool.GetProperty("name").GetString() == "immediate_execute");
            Assert.Contains("statement (not expression)", immediateExecute.GetProperty("description").GetString());
            var statement = immediateExecute
                .GetProperty("inputSchema")
                .GetProperty("properties")
                .GetProperty("statement");
            Assert.Contains("argument name statement, not expression", statement.GetProperty("description").GetString());

            var exceptionSettingsSet = tools
                .EnumerateArray()
                .Single(tool => tool.GetProperty("name").GetString() == "exception_settings_set");
            Assert.Contains("breakOnThrown", exceptionSettingsSet.GetProperty("description").GetString());
            var breakOnThrown = exceptionSettingsSet
                .GetProperty("inputSchema")
                .GetProperty("properties")
                .GetProperty("breakOnThrown");
            Assert.Contains("Use breakOnThrown", breakOnThrown.GetProperty("description").GetString());

            var watchRemove = tools
                .EnumerateArray()
                .Single(tool => tool.GetProperty("name").GetString() == "watch_remove");
            Assert.Contains("Pass expression, not an id", watchRemove.GetProperty("description").GetString());
            var expression = watchRemove
                .GetProperty("inputSchema")
                .GetProperty("properties")
                .GetProperty("expression");
            Assert.Contains("does not accept a watch id", expression.GetProperty("description").GetString());

            var snapshot = tools.EnumerateArray().Single(tool => tool.GetProperty("name").GetString() == "debug_snapshot");
            var annotations = snapshot.GetProperty("annotations");
            Assert.False(annotations.GetProperty("readOnlyHint").GetBoolean());
            Assert.False(annotations.GetProperty("idempotentHint").GetBoolean());

            Assert.Contains(tools.EnumerateArray(), tool => tool.GetProperty("name").GetString() == "module_list");

            foreach (var toolName in new[] { "debug_snapshot", "debug_wait_for_break" })
            {
                var tool = tools.EnumerateArray().Single(candidate => candidate.GetProperty("name").GetString() == toolName);
                Assert.Contains("Modules report symbol", tool.GetProperty("description").GetString());
                var schema = tool.GetProperty("inputSchema");
                Assert.True(schema.GetProperty("properties").TryGetProperty("moduleOptions", out _));
                Assert.Contains("\"processId\"", schema.GetRawText());
                Assert.Contains("\"includeSymbolLoadInformation\"", schema.GetRawText());
            }
        }
        finally
        {
            await runtime.StopAsync();
        }
    }

    [Fact]
    public async Task McpToolCall_MissingRequiredArguments_ReturnsSpecificToolValidation()
    {
        var port = GetAvailablePort();
        var runtime = CreateRuntime($"http://127.0.0.1:{port}");

        await runtime.StartAsync(CancellationToken.None);

        try
        {
            using var http = new HttpClient
            {
                BaseAddress = new Uri($"http://127.0.0.1:{port}")
            };

            using var defaultInitialize = await InitializeMcpAsync(http, "/mcp", 1);
            defaultInitialize.EnsureSuccessStatusCode();

            using var documentRead = await PostMcpAsync(http, "/mcp", new
            {
                jsonrpc = "2.0",
                id = 2,
                method = "tools/call",
                @params = new
                {
                    name = "document_read",
                    arguments = new { }
                }
            });
            documentRead.EnsureSuccessStatusCode();

            var documentReadResponse = await ReadMcpToolResponseAsync<DocumentReadResult>(documentRead);
            Assert.False(documentReadResponse.Success);
            Assert.Equal("Mandatory parameter 'path' was not provided by the agent.", documentReadResponse.Message);

            using var editorInsert = await PostMcpAsync(http, "/mcp", new
            {
                jsonrpc = "2.0",
                id = 3,
                method = "tools/call",
                @params = new
                {
                    name = "editor_insert",
                    arguments = new
                    {
                        path = "src/Program.cs",
                        column = 1,
                        text = "hello"
                    }
                }
            });
            editorInsert.EnsureSuccessStatusCode();

            var editorInsertResponse = await ReadMcpToolResponseAsync<DocumentMutationResult>(editorInsert);
            Assert.False(editorInsertResponse.Success);
            Assert.Equal("Mandatory parameter 'line' was not provided by the agent.", editorInsertResponse.Message);

            using var openRelevantFiles = await PostMcpAsync(http, "/mcp", new
            {
                jsonrpc = "2.0",
                id = 4,
                method = "tools/call",
                @params = new
                {
                    name = "open_relevant_files",
                    arguments = new
                    {
                        path = "src/Program.cs"
                    }
                }
            });
            openRelevantFiles.EnsureSuccessStatusCode();

            var openRelevantFilesResponse = await ReadMcpToolResponseAsync<OpenRelevantFilesResult>(openRelevantFiles);
            Assert.False(openRelevantFilesResponse.Success);
            Assert.Equal("At least one path is required.", openRelevantFilesResponse.Message);

            using var webAutomationInitialize = await InitializeMcpAsync(http, "/mcp-wu", 5);
            webAutomationInitialize.EnsureSuccessStatusCode();

            using var uiFindElements = await PostMcpAsync(http, "/mcp-wu", new
            {
                jsonrpc = "2.0",
                id = 6,
                method = "tools/call",
                @params = new
                {
                    name = "ui_find_elements",
                    arguments = new
                    {
                        query = "Button"
                    }
                }
            });
            uiFindElements.EnsureSuccessStatusCode();

            var uiFindElementsResponse = await ReadMcpToolResponseAsync<AutomationResult>(uiFindElements);
            Assert.False(uiFindElementsResponse.Success);
            Assert.Equal("Selector is required.", uiFindElementsResponse.Message);
            Assert.Equal(ToolErrorCodes.InvalidRequest, uiFindElementsResponse.Metadata!["error_code"]);
            Assert.Contains("tool schema", uiFindElementsResponse.Metadata["nextActions"]);
        }
        finally
        {
            await runtime.StopAsync();
        }
    }

    [Theory]
    [InlineData("console_send", "{}", "Mandatory parameter 'text' was not provided by the agent.")]
    [InlineData("vs_get_logs", "{\"maxFiles\":\"many\"}", "Parameter `maxFiles` must be integer, not the string \"many\".")]
    public async Task McpToolCall_NamesTheArgumentThatIsMissingOrWrong(string tool, string arguments, string message)
    {
        var response = await CallToolAsync<object>(tool, arguments);

        Assert.False(response.Success);
        Assert.Equal(message, response.Message);
        Assert.Equal(ToolErrorCodes.InvalidRequest, response.Metadata!["error_code"]);
    }

    [Fact]
    public async Task McpToolCall_ReportsAnArgumentTheRouterRejectsAsAnInvalidRequest()
    {
        var response = await CallToolAsync<object>("vs_close_instance", "{\"ownershipToken\":\"none\",\"timeoutSeconds\":0}");

        Assert.False(response.Success);
        Assert.StartsWith("timeoutSeconds must be", response.Message);
        Assert.Equal(ToolErrorCodes.InvalidRequest, response.Metadata!["error_code"]);
    }

    [Fact]
    public async Task McpToolCall_KeepsTheErrorOfAToolThatReturnsAPlainValue()
    {
        var response = await CallToolAsync<object>("dialog_respond", "{\"dialogId\":\"\",\"buttonId\":\"\"}");

        Assert.False(response.Success);
        Assert.Equal("dialogId and buttonId from dialog_list are required.", response.Message);
        Assert.Equal(ToolErrorCodes.InvalidRequest, response.Metadata!["error_code"]);
    }

    [Fact]
    public async Task McpToolCall_AcceptsANumberSentAsText()
    {
        var response = await CallToolAsync<object>("vs_get_logs", "{\"maxFiles\":\"2\"}");

        Assert.True(response.Success, response.Message);
    }

    private static async Task<ToolResponse<T>> CallToolAsync<T>(string tool, string arguments)
    {
        var port = GetAvailablePort();
        var runtime = CreateRuntime($"http://127.0.0.1:{port}");
        await runtime.StartAsync(CancellationToken.None);

        try
        {
            using var http = new HttpClient { BaseAddress = new Uri($"http://127.0.0.1:{port}") };
            using var initialize = await InitializeMcpAsync(http, "/mcp", 1);
            initialize.EnsureSuccessStatusCode();

            using var call = await PostMcpAsync(http, "/mcp", new
            {
                jsonrpc = "2.0",
                id = 2,
                method = "tools/call",
                @params = new { name = tool, arguments = JsonSerializer.Deserialize<JsonElement>(arguments) }
            });
            call.EnsureSuccessStatusCode();
            return await ReadMcpToolResponseAsync<T>(call);
        }
        finally
        {
            await runtime.StopAsync();
        }
    }

    [Fact]
    public async Task McpToolCall_AppendsBestPracticeGuideOncePerCategory()
    {
        var port = GetAvailablePort();
        var runtime = CreateRuntime($"http://127.0.0.1:{port}");

        await runtime.StartAsync(CancellationToken.None);

        try
        {
            using var http = new HttpClient
            {
                BaseAddress = new Uri($"http://127.0.0.1:{port}")
            };

            using var initialize = await InitializeMcpAsync(http, "/mcp", 1);
            initialize.EnsureSuccessStatusCode();

            using var firstEditCall = await PostMcpAsync(http, "/mcp", new
            {
                jsonrpc = "2.0",
                id = 2,
                method = "tools/call",
                @params = new
                {
                    name = "document_read",
                    arguments = new { }
                }
            });
            firstEditCall.EnsureSuccessStatusCode();

            var firstEditContent = await ReadMcpToolContentTextAsync(firstEditCall);
            Assert.Equal(2, firstEditContent.Count);
            Assert.Contains("Mandatory parameter", firstEditContent[0]);
            Assert.Contains("path", firstEditContent[0]);
            Assert.Contains("guide://netvsmcp/edit-visual-studio.md", firstEditContent[1]);

            using var secondEditCall = await PostMcpAsync(http, "/mcp", new
            {
                jsonrpc = "2.0",
                id = 3,
                method = "tools/call",
                @params = new
                {
                    name = "editor_insert",
                    arguments = new
                    {
                        path = "src/Program.cs",
                        column = 1,
                        text = "hello"
                    }
                }
            });
            secondEditCall.EnsureSuccessStatusCode();

            var secondEditContent = await ReadMcpToolContentTextAsync(secondEditCall);
            Assert.Single(secondEditContent);
            Assert.Contains("Mandatory parameter", secondEditContent[0]);
            Assert.Contains("line", secondEditContent[0]);

            using var buildCall = await PostMcpAsync(http, "/mcp", new
            {
                jsonrpc = "2.0",
                id = 4,
                method = "tools/call",
                @params = new
                {
                    name = "build_status",
                    arguments = new { }
                }
            });
            buildCall.EnsureSuccessStatusCode();

            var buildContent = await ReadMcpToolContentTextAsync(buildCall);
            Assert.Equal(2, buildContent.Count);
            Assert.Contains("No Visual Studio sessions", buildContent[0]);
            Assert.Contains("guide://netvsmcp/build-visual-studio.md", buildContent[1]);
        }
        finally
        {
            await runtime.StopAsync();
        }
    }

    [Fact]
    public async Task McpToolCall_OmitsNullResponseProperties()
    {
        var port = GetAvailablePort();
        var runtime = CreateRuntime($"http://127.0.0.1:{port}");

        await runtime.StartAsync(CancellationToken.None);

        try
        {
            using var http = new HttpClient
            {
                BaseAddress = new Uri($"http://127.0.0.1:{port}")
            };

            using var initialize = await InitializeMcpAsync(http, "/mcp", 1);
            initialize.EnsureSuccessStatusCode();

            using var toolCall = await PostMcpAsync(http, "/mcp", new
            {
                jsonrpc = "2.0",
                id = 2,
                method = "tools/call",
                @params = new
                {
                    name = "document_read",
                    arguments = new { }
                }
            });
            toolCall.EnsureSuccessStatusCode();

            var body = await toolCall.Content.ReadAsStringAsync();
            var jsonStart = body.IndexOf('{');
            Assert.True(jsonStart >= 0, $"Expected JSON response body. Body: {body}");
            using var responseDocument = JsonDocument.Parse(body[jsonStart..]);
            var text = responseDocument.RootElement
                .GetProperty("result")
                .GetProperty("content")[0]
                .GetProperty("text")
                .GetString();
            Assert.False(StringGuard.IsNullOrWhiteSpace(text));

            using var toolResponse = JsonDocument.Parse(text);
            Assert.True(responseDocument.RootElement.GetProperty("result").GetProperty("isError").GetBoolean());
            Assert.True(toolResponse.RootElement.TryGetProperty("error", out _));
            Assert.False(toolResponse.RootElement.TryGetProperty("value", out _));
            Assert.False(toolResponse.RootElement.TryGetProperty("metadata", out _));
        }
        finally
        {
            await runtime.StopAsync();
        }
    }

    [Fact]
    public async Task McpToolCall_BrokerException_ReturnsStructuredToolFailure()
    {
        var port = GetAvailablePort();
        var runtime = CreateRuntime(
            $"http://127.0.0.1:{port}",
            settingsStore: new ThrowingSettingsStore());

        await runtime.StartAsync(CancellationToken.None);

        try
        {
            using var http = new HttpClient
            {
                BaseAddress = new Uri($"http://127.0.0.1:{port}")
            };

            using var initialize = await InitializeMcpAsync(http, "/mcp", 1);
            initialize.EnsureSuccessStatusCode();

            using var toolCall = await PostMcpAsync(http, "/mcp", new
            {
                jsonrpc = "2.0",
                id = 2,
                method = "tools/call",
                @params = new
                {
                    name = "netvs_doctor",
                    arguments = new { }
                }
            });
            toolCall.EnsureSuccessStatusCode();

            var body = await toolCall.Content.ReadAsStringAsync();
            var jsonStart = body.IndexOf('{');
            Assert.True(jsonStart >= 0, $"Expected JSON response body. Body: {body}");
            using var document = JsonDocument.Parse(body[jsonStart..]);
            Assert.False(document.RootElement.TryGetProperty("error", out _));

            var toolResponse = await ReadMcpToolResponseAsync<BrokerDoctorResult>(toolCall);
            Assert.False(toolResponse.Success);
            Assert.Equal(ToolErrorCodes.BrokerError, toolResponse.Metadata!["error_code"]);
            Assert.Contains("NetVsDoctor failed", toolResponse.Message);
        }
        finally
        {
            await runtime.StopAsync();
        }
    }

    [Fact]
    public async Task McpToolCall_RoundTripsThroughHttpBrokerPipeAndVsixRpc()
    {
        var port = GetAvailablePort();
        var pipeName = $"netvs-mcp-test-{Guid.NewGuid():N}";
        var runtime = CreateRuntime($"http://127.0.0.1:{port}", pipeName);

        await runtime.StartAsync(CancellationToken.None);

        using var clientPipe = new NamedPipeClientStream(
            ".",
            pipeName,
            PipeDirection.InOut,
            PipeOptions.Asynchronous);
        await clientPipe.ConnectAsync(5000);

        using var jsonRpc = new JsonRpc(clientPipe);
        jsonRpc.AddLocalRpcTarget(new FakeVisualStudioSessionRpc(@"C:\Code\NetVsMcp\Program.cs"));
        var registration = jsonRpc.Attach<IBrokerRegistrationRpc>();
        jsonRpc.StartListening();

        using var http = new HttpClient
        {
            BaseAddress = new Uri($"http://127.0.0.1:{port}")
        };

        try
        {
            var registerResponse = await registration.RegisterAsync(
                CreateRegistration("vs-e2e", "NetVsMcp"),
                CancellationToken.None);
            Assert.True(registerResponse.Success);

            using var initialize = await PostMcpAsync(http, new
            {
                jsonrpc = "2.0",
                id = 1,
                method = "initialize",
                @params = new
                {
                    protocolVersion = "2025-11-25",
                    capabilities = new { },
                    clientInfo = new { name = "NetVsMcp.Broker.Tests", version = "1.0" }
                }
            });
            initialize.EnsureSuccessStatusCode();

            using var toolCall = await PostMcpAsync(http, new
            {
                jsonrpc = "2.0",
                id = 2,
                method = "tools/call",
                @params = new
                {
                    name = "document_active",
                    arguments = new
                    {
                        sessionId = "vs-e2e"
                    }
                }
            });
            toolCall.EnsureSuccessStatusCode();

            var toolResponse = await ReadMcpToolResponseAsync<string?>(toolCall);
            Assert.True(toolResponse.Success);
            Assert.Equal("Program.cs", toolResponse.Value);

            var arguments = new Dictionary<string, object?>
                { ["sessionId"] = "vs-e2e", ["expressions"] = new[] { "first", "second" } };
            using var batch = await PostMcpAsync(http, new
            {
                jsonrpc = "2.0", id = 3, method = "tools/call",
                @params = new { name = "debug_eval_many", arguments }
            });
            batch.EnsureSuccessStatusCode();
            var response = await ReadMcpToolResponseAsync<JsonElement>(batch);
            Assert.True(response.Success, response.Message);
            Assert.False(response.Value.TryGetProperty("state", out _));
            var rows = response.Value.GetProperty("results");
            Assert.Equal(JsonValueKind.Object, rows.ValueKind);
            Assert.Equal(2, rows.EnumerateObject().Count());
            Assert.Equal("selected-frame-3", rows.GetProperty("first").GetString());
            using var raw = JsonDocument.Parse((await ReadMcpToolContentTextAsync(batch))[0]);
            Assert.False(raw.RootElement.TryGetProperty("success", out _));
            Assert.False(raw.RootElement.TryGetProperty("value", out _));

        }
        finally
        {
            jsonRpc.Dispose();
            await runtime.StopAsync();
        }
    }

    [Theory]
    [InlineData("debug_get_locals")]
    [InlineData("debug_evaluate")]
    public async Task DebugClient_OmittedNullAndExplicitSelectorsUseCurrentFrameRpc(string tool)
    {
        var port = GetAvailablePort();
        var pipeName = $"netvs-mcp-test-{Guid.NewGuid():N}";
        var runtime = CreateRuntime($"http://127.0.0.1:{port}", pipeName);
        await runtime.StartAsync(CancellationToken.None);

        using var clientPipe = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
        await clientPipe.ConnectAsync(5000);
        using var jsonRpc = new JsonRpc(clientPipe);
        // Exercise the current frame-inspection contract through the full HTTP/pipe boundary.
        jsonRpc.AddLocalRpcTarget(new FakeVisualStudioSessionRpc("Program.cs"));
        var registration = jsonRpc.Attach<IBrokerRegistrationRpc>();
        jsonRpc.StartListening();
        using var http = new HttpClient { BaseAddress = new Uri($"http://127.0.0.1:{port}") };

        try
        {
            Assert.True((await registration.RegisterAsync(CreateRegistration("vs-frames", "NetVsMcp"), CancellationToken.None)).Success);
            using var initialize = await InitializeMcpAsync(http, "/mcp", 1);
            initialize.EnsureSuccessStatusCode();

            // Explicit selectors must not change subsequent selected-frame requests.
            for (var attempt = 0; attempt < 6; attempt++)
            {
                var arguments = new Dictionary<string, object?> { ["sessionId"] = "vs-frames" };
                if (tool == "debug_evaluate")
                    arguments["expression"] = "currentLocal";
                if (attempt == 1)
                {
                    arguments["stackFrame"] = null;
                    arguments["threadId"] = null;
                }
                if (attempt == 2)
                    arguments["stackFrame"] = 2;
                if (attempt == 4)
                    arguments["threadId"] = 42;

                using var call = await PostMcpAsync(http, "/mcp", new
                {
                    jsonrpc = "2.0", id = attempt + 2, method = "tools/call",
                    @params = new { name = tool, arguments }
                });
                call.EnsureSuccessStatusCode();
                var response = await ReadMcpToolResponseAsync<JsonElement>(call);
                Assert.True(response.Success, response.Message);
                var value = response.Value;
                var expression = tool == "debug_get_locals"
                    ? value
                    : value.GetProperty("expression");
                var expected = attempt switch { 2 => "frame-2", 4 => "thread-42-frame-1", _ => "selected-frame-3" };
                Assert.Equal(expected, expression.GetProperty("currentLocal").GetString());
            }
        }
        finally
        {
            jsonRpc.Dispose();
            await runtime.StopAsync();
        }
    }

    [Fact]
    public async Task LogsEndpoint_ReturnsRecentAuditLogs()
    {
        var port = GetAvailablePort();
        var runtime = CreateRuntime($"http://127.0.0.1:{port}");

        await runtime.StartAsync(CancellationToken.None);

        try
        {
            Directory.CreateDirectory(runtime.Options.EffectiveLogsDirectory);
            var auditLogName = $"audit-{DateTimeOffset.UtcNow:yyyyMMdd}.jsonl";
            var auditLogPath = Path.Combine(runtime.Options.EffectiveLogsDirectory, auditLogName);
            File.WriteAllText(
                auditLogPath,
                """{"timestampUtc":"2026-08-28T00:00:00Z","toolName":"breakpoint_set","success":false,"level":"Error","message":"Failed."}""");
            File.SetLastWriteTimeUtc(auditLogPath, DateTime.UtcNow.AddMinutes(1));

            using var http = new HttpClient
            {
                BaseAddress = new Uri($"http://127.0.0.1:{port}")
            };

            using var response = await http.GetAsync("/logs?minLevel=error&maxFiles=1");

            response.EnsureSuccessStatusCode();
            var body = await response.Content.ReadAsStringAsync();
            var logs = JsonSerializer.Deserialize<BrokerLogResult>(body, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
            var entry = Assert.Single(logs!.Files);
            Assert.Equal(auditLogName, entry.Name);
            Assert.Contains("breakpoint_set", entry.Text);
        }
        finally
        {
            await runtime.StopAsync();
        }
    }

    private static async Task<HashSet<string>> ListToolNamesAsync(HttpClient http, string path)
    {
        using var initialize = await InitializeMcpAsync(http, path, 1);
        initialize.EnsureSuccessStatusCode();

        using var listTools = await PostMcpAsync(http, path, new
        {
            jsonrpc = "2.0",
            id = 2,
            method = "tools/list",
            @params = new { }
        });
        listTools.EnsureSuccessStatusCode();

        var body = await listTools.Content.ReadAsStringAsync();
        var jsonStart = body.IndexOf('{');
        using var document = JsonDocument.Parse(body[jsonStart..]);
        var tools = document.RootElement.GetProperty("result").GetProperty("tools");
        return tools.EnumerateArray().Select(tool => tool.GetProperty("name").GetString()!).ToHashSet();
    }

    private static Task<HttpResponseMessage> InitializeMcpAsync(HttpClient http, string path, int id) =>
        PostMcpAsync(http, path, new
        {
            jsonrpc = "2.0",
            id,
            method = "initialize",
            @params = new
            {
                protocolVersion = "2025-11-25",
                capabilities = new { },
                clientInfo = new { name = "NetVsMcp.Broker.Tests", version = "1.0" }
            }
        });

    private static BrokerRuntime CreateRuntime(string endpoint)
    {
        return CreateRuntime(endpoint, $"netvs-mcp-test-{Guid.NewGuid():N}");
    }

    private static BrokerRuntime CreateRuntime(
        string endpoint,
        string? pipeName = null,
        IBrokerSettingsStore? settingsStore = null,
        string? sessionsDirectory = null)
    {
        var root = Path.Combine(Path.GetTempPath(), "NetVsMcp.Broker.Tests", Guid.NewGuid().ToString("N"));
        var options = new BrokerOptions(
            endpoint,
            $@"\\.\pipe\{pipeName ?? $"netvs-mcp-test-{Guid.NewGuid():N}"}",
            LogsDirectory: Path.Combine(root, "Logs"),
            SessionsDirectory: sessionsDirectory ?? Path.Combine(root, "Sessions"),
            SettingsFilePath: Path.Combine(root, "settings.json"),
            AnalyticsDatabasePath: Path.Combine(root, "Analytics", "analytics.db"));
        var sessions = new SessionRegistry();
        var connections = new VsSessionConnectionMap();
        return new BrokerRuntime(
            options,
            sessions,
            connections,
            new VisualStudioLauncher(sessions),
            new BrokerRegistrationRpcService(sessions, connections),
            new AuditLogService(options.EffectiveLogsDirectory),
            new DisabledToolUsageAnalyticsService(options.AnalyticsDatabaseFilePath),
            new SessionManifestService(options.EffectiveSessionsDirectory),
            settingsStore ?? new BrokerSettingsStore(options.EffectiveSettingsFilePath),
            new BestPracticeGuideCatalog());
    }

    private static VsSessionRegistration CreateRegistration(string sessionId, string solutionName)
    {
        return new VsSessionRegistration(
            SessionId: sessionId,
            ProcessId: 1234,
            VisualStudioVersion: "18.0",
            Edition: "Enterprise",
            SolutionName: solutionName,
            SolutionPath: $@"C:\Code\{solutionName}\{solutionName}.slnx",
            ActiveDocument: @"C:\Code\NetVsMcp\Program.cs",
            DebuggerMode: DebuggerMode.Design,
            IsActiveWindow: true,
            Capabilities: [VsCapability.Editor, VsCapability.Navigation]);
    }

    private static Task<HttpResponseMessage> PostMcpAsync(HttpClient http, object request) =>
        PostMcpAsync(http, "/mcp", request);

    private static async Task<HttpResponseMessage> PostMcpAsync(HttpClient http, string path, object request)
    {
        var json = JsonSerializer.Serialize(request);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        var message = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = content
        };
        message.Headers.Accept.ParseAdd("application/json");
        message.Headers.Accept.ParseAdd("text/event-stream");

        return await http.SendAsync(message);
    }

    private static async Task<ToolResponse<T>> ReadMcpToolResponseAsync<T>(HttpResponseMessage response)
    {
        var text = (await ReadMcpToolContentTextAsync(response))[0];

        Assert.False(StringGuard.IsNullOrWhiteSpace(text));
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        using var document = JsonDocument.Parse(text);
        var root = document.RootElement;
        if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("success", out _))
            return JsonSerializer.Deserialize<ToolResponse<T>>(text, options)!;
        if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("error", out var error))
            return new(false, default, error.GetString(), root.TryGetProperty("metadata", out var metadata)
                ? metadata.Deserialize<Dictionary<string, string>>(options) : null);
        return ToolResponse<T>.Ok(root.Deserialize<T>(options)!);
    }

    private static async Task<IReadOnlyList<string>> ReadMcpToolContentTextAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        var jsonStart = body.IndexOf('{');
        Assert.True(jsonStart >= 0, $"Expected JSON response body. Body: {body}");

        using var document = JsonDocument.Parse(body[jsonStart..]);
        return document.RootElement
            .GetProperty("result")
            .GetProperty("content")
            .EnumerateArray()
            .Select(content => content.GetProperty("text").GetString()!)
            .ToArray();
    }

    private static int GetAvailablePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        try { return ((IPEndPoint)listener.LocalEndpoint).Port; }
        finally { listener.Stop(); }
    }

    private sealed class FakeVisualStudioSessionRpc
    {
        private readonly string _activeDocument;

        public FakeVisualStudioSessionRpc(string activeDocument)
        {
            _activeDocument = activeDocument;
        }

        public Task<ToolResponse<string?>> GetActiveDocumentAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult(ToolResponse<string?>.Ok(_activeDocument));
        }

        public Task<LocalsResult> DebugGetLocalsAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new LocalsResult(new DebuggerStateInfo("dbgBreakMode"),
                [new DebugExpressionInfo("currentLocal", "selected-frame-3", "string", true)]));

        public Task<DebugFrameInspectionResult> DebugInspectFrameAsync(DebugFrameInspectionRequest request, CancellationToken cancellationToken)
        {
            var state = new DebuggerStateInfo("dbgBreakMode");
            var value = request.ThreadId is { } thread ? $"thread-{thread}-frame-{request.StackFrame}"
                : request.StackFrame > 0 ? $"frame-{request.StackFrame}" : "selected-frame-3";
            return Task.FromResult(new DebugFrameInspectionResult(state,
                request.IncludeLocals ? new LocalsResult(state, [new("currentLocal", value, "string", true)]) : null,
                request.Expressions.Select(expression => new EvaluateExpressionResult(state, new(expression, value, "string", true))).ToArray(), null));
        }

        public Task<DebugFrameInspectionResult> DebugInspectThreadFrameAsync(DebugFrameInspectionRequest request, CancellationToken cancellationToken) =>
            DebugInspectFrameAsync(request, cancellationToken);

        public Task<DebugFrameInspectionResult> DebugInspectStoppedFrameAsync(DebugFrameInspectionRequest request, CancellationToken cancellationToken) =>
            DebugInspectFrameAsync(request, cancellationToken);

        public Task<DebuggerStateInfo> DebugStatusAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new DebuggerStateInfo("dbgBreakMode"));

        public Task<EvaluateExpressionResult> DebugEvaluateAsync(EvaluateExpressionRequest request, CancellationToken cancellationToken) =>
            Task.FromResult(new EvaluateExpressionResult(new DebuggerStateInfo("dbgBreakMode"),
                new DebugExpressionInfo(request.Expression, "selected-frame-3", "string", true)));
    }

    private sealed class ThrowingSettingsStore : IBrokerSettingsStore
    {
        public string FilePath => @"C:\NetVsMcp.Tests\throwing-settings.json";

        public BrokerSettings Load() => throw new InvalidOperationException("settings store unavailable");

        public void Update(Func<BrokerSettings, BrokerSettings> mutate) =>
            throw new InvalidOperationException("settings store unavailable");
    }
}
