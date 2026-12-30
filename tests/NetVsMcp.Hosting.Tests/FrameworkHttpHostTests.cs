using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NetVsMcp.Broker.Services;
using Xunit;

namespace NetVsMcp.Hosting.Tests;

public sealed class FrameworkHttpHostTests
{
    [Fact]
    public async Task HttpHost_ExposesSameEndpointsAndProfilesOnFramework()
    {
        var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        var port = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();
        var root = Path.Combine(Path.GetTempPath(), "NetVsMcp.Hosting.Tests", Guid.NewGuid().ToString("N"));
        var options = new BrokerOptions($"http://127.0.0.1:{port}/mcp", "netvs-test-" + Guid.NewGuid().ToString("N"),
            LogsDirectory: root, SessionsDirectory: Path.Combine(root, "Sessions"), SettingsFilePath: Path.Combine(root, "settings.json"));
        var runtime = new BrokerRuntime(options, new SessionRegistry());
        await runtime.StartAsync(CancellationToken.None);
        try
        {
            using var http = new HttpClient { BaseAddress = new Uri($"http://127.0.0.1:{port}"), Timeout = TimeSpan.FromSeconds(20) };
            Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/health")).StatusCode);
            Assert.Contains("protocolVersion", await PostAsync(http, "/mcp", "{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"initialize\",\"params\":{\"protocolVersion\":\"2025-03-26\",\"capabilities\":{},\"clientInfo\":{\"name\":\"test\",\"version\":\"1\"}}}"));
            var tools = await PostAsync(http, "/mcp", "{\"jsonrpc\":\"2.0\",\"id\":2,\"method\":\"tools/list\"}");
            Assert.Contains("debug_status", tools);
            Assert.DoesNotContain("web_screenshot", tools);
            var web = await PostAsync(http, "/mcp-wu", "{\"jsonrpc\":\"2.0\",\"id\":3,\"method\":\"tools/list\"}");
            Assert.Contains("web_screenshot", web);
            Assert.DoesNotContain("debug_status", web);
            Assert.DoesNotContain("\"default\":null", tools);
            Assert.DoesNotContain("\"default\":null", web);
            var nullArgument = await PostAsync(http, "/mcp", "{\"jsonrpc\":\"2.0\",\"id\":7,\"method\":\"tools/call\",\"params\":{\"name\":\"get_help\",\"arguments\":{\"query\":null,\"compact\":true}}}");
            Assert.DoesNotContain("\"isError\":true", nullArgument);
            var profile = await PostAsync(http, "/mcp?profile=debug", "{\"jsonrpc\":\"2.0\",\"id\":4,\"method\":\"tools/list\"}");
            Assert.Contains("debug_status", profile);
            Assert.DoesNotContain("document_write", profile);
            var resources = await PostAsync(http, "/mcp", "{\"jsonrpc\":\"2.0\",\"id\":5,\"method\":\"resources/list\"}");
            Assert.Contains("guide://netvsmcp/", resources);
            using var unsupported = new HttpRequestMessage(HttpMethod.Post, "/mcp")
            { Content = new StringContent("{\"jsonrpc\":\"2.0\",\"id\":6,\"method\":\"tools/list\"}", Encoding.UTF8, "application/json") };
            unsupported.Headers.Accept.ParseAdd("application/json");
            unsupported.Headers.Accept.ParseAdd("text/event-stream");
            unsupported.Headers.Add("MCP-Protocol-Version", "2099-01-01");
            using var rejected = await http.SendAsync(unsupported);
            Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
            using var notification = new HttpRequestMessage(HttpMethod.Post, "/mcp")
            { Content = new StringContent("{\"jsonrpc\":\"2.0\",\"method\":\"notifications/initialized\"}", Encoding.UTF8, "application/json") };
            notification.Headers.Accept.ParseAdd("application/json");
            notification.Headers.Accept.ParseAdd("text/event-stream");
            using var accepted = await http.SendAsync(notification);
            Assert.Equal(HttpStatusCode.Accepted, accepted.StatusCode);
            Assert.Empty(await accepted.Content.ReadAsStringAsync());
        }
        finally { await runtime.StopAsync(); if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    private static async Task<string> PostAsync(HttpClient http, string path, string json)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        request.Headers.Accept.ParseAdd("application/json");
        request.Headers.Accept.ParseAdd("text/event-stream");
        using var response = await http.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync();
    }

    [Fact]
    public async Task HttpHost_ReleasesItsPortWhileAChildStartedDuringListeningIsStillRunning()
    {
        // Visual Studio starts processes (debuggee consoles, WebView2, launched instances) while the router
        // listens. Such a child must not keep the port, or a handoff target can never take it over.
        var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        var port = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();
        var root = Path.Combine(Path.GetTempPath(), "NetVsMcp.Hosting.Tests", Guid.NewGuid().ToString("N"));
        var options = new BrokerOptions($"http://127.0.0.1:{port}/mcp", "netvs-test-" + Guid.NewGuid().ToString("N"),
            LogsDirectory: root, SessionsDirectory: Path.Combine(root, "Sessions"), SettingsFilePath: Path.Combine(root, "settings.json"));
        var runtime = new BrokerRuntime(options, new SessionRegistry());
        await runtime.StartAsync(CancellationToken.None);
        var child = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("ping.exe", "-n 60 127.0.0.1")
            { UseShellExecute = false, CreateNoWindow = true });
        try
        {
            await runtime.StopAsync();
            Assert.False(child.HasExited);
            var rebound = new TcpListener(IPAddress.Loopback, port);
            rebound.Start();
            rebound.Stop();
            var restarted = new BrokerRuntime(options, new SessionRegistry());
            await restarted.StartAsync(CancellationToken.None);
            try
            {
                using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
                Assert.Equal(HttpStatusCode.OK, (await http.GetAsync($"http://127.0.0.1:{port}/health")).StatusCode);
            }
            finally { await restarted.StopAsync(); }
        }
        finally
        {
            if (!child.HasExited) { child.Kill(); child.WaitForExit(); }
            child.Dispose();
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }
}
