using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Xunit;

namespace NetVsMcp.Hosting.Tests;

public sealed class McpFrameworkCompatibilityTests
{
    [Fact]
    public async Task StreamableHttpTransport_InitializesOnNetFramework()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        await using var transport = new StreamableHttpServerTransport { Stateless = true };
        await using var server = McpServer.Create(transport, new McpServerOptions
        {
            ServerInfo = new Implementation { Name = "NetVsMcp", Version = "1.0.0" }
        });
        var running = server.RunAsync(timeout.Token);
        try
        {
            var request = JsonSerializer.Deserialize<JsonRpcMessage>(
                "{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"initialize\",\"params\":{\"protocolVersion\":\"2025-03-26\",\"capabilities\":{},\"clientInfo\":{\"name\":\"test\",\"version\":\"1\"}}}")!;
            using var response = new MemoryStream();
            await transport.HandlePostRequestAsync(request, response, timeout.Token);
            var body = Encoding.UTF8.GetString(response.ToArray());
            Assert.Contains("NetVsMcp", body);
            Assert.Contains("protocolVersion", body);
        }
        finally
        {
            timeout.Cancel();
            try { await running; }
            catch (OperationCanceledException) { }
        }
    }
}
