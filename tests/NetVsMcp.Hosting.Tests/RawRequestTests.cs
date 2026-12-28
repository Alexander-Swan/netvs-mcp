using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NetVsMcp.Broker.Services;
using Xunit;

namespace NetVsMcp.Hosting.Tests;

/// <summary>
/// Requests as they are on the wire: refused ones, and chunked ones as the official C# MCP library sends them. An
/// HttpClient on .NET Framework hides a missing answer, because it asks for "100 Continue" first.
/// </summary>
public sealed class RawRequestTests : IAsyncLifetime
{
    private const string Initialize = "{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"initialize\",\"params\":{\"protocolVersion\":\"2025-03-26\",\"capabilities\":{},\"clientInfo\":{\"name\":\"test\",\"version\":\"1\"}}}";
    private const string Ping = "{\"jsonrpc\":\"2.0\",\"id\":7,\"method\":\"ping\"}";
    private readonly string root = Path.Combine(Path.GetTempPath(), "NetVsMcp.Hosting.Tests", Guid.NewGuid().ToString("N"));
    private BrokerRuntime runtime = null!;
    private int port;

    public async Task InitializeAsync()
    {
        var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        port = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();
        runtime = new BrokerRuntime(new BrokerOptions($"http://127.0.0.1:{port}/mcp", "netvs-test-" + Guid.NewGuid().ToString("N"),
            LogsDirectory: root, SessionsDirectory: Path.Combine(root, "Sessions"), SettingsFilePath: Path.Combine(root, "settings.json")), new SessionRegistry());
        await runtime.StartAsync(CancellationToken.None);
    }

    public async Task DisposeAsync()
    {
        await runtime.StopAsync();
        if (Directory.Exists(root)) Directory.Delete(root, true);
    }

    [Theory]
    [InlineData("GET", "/mcp", 405)]
    [InlineData("DELETE", "/mcp", 405)]
    [InlineData("GET", "/unknown", 404)]
    [InlineData("POST", "/unknown", 404)]
    [InlineData("POST", "/mcp", 415)]
    public async Task ARefusedRequestIsAnsweredAndTheConnectionStaysUsable(string method, string path, int status)
    {
        using var connection = await Connection.OpenAsync(port);
        var body = method == "POST" ? "Content-Type: text/plain\r\nContent-Length: 2\r\n\r\n{}" : "\r\n";
        await connection.SendAsync($"{method} {path} HTTP/1.1\r\nHost: 127.0.0.1\r\n{body}");
        Assert.Contains($" {status} ", await connection.ReadUntilAsync("\r\n\r\n"));
        await connection.SendAsync("GET /health HTTP/1.1\r\nHost: 127.0.0.1\r\n\r\n");
        Assert.Contains("running", await connection.ReadUntilAsync("running"));
    }

    [Fact]
    public async Task HttpClientCanSendChunkedRequestsOneAfterAnother()
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        foreach (var expected in new[] { "protocolVersion", "protocolVersion", "protocolVersion" })
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, $"http://127.0.0.1:{port}/mcp")
            { Content = new StringContent(Initialize, Encoding.UTF8, "application/json") };
            request.Headers.TransferEncodingChunked = true;
            request.Headers.Accept.ParseAdd("application/json");
            request.Headers.Accept.ParseAdd("text/event-stream");
            using var response = await http.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Contains(expected, await response.Content.ReadAsStringAsync());
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(100_000)]
    public async Task ABodyOfAnyChunkSizeIsRead(int chunk)
    {
        using var connection = await Connection.OpenAsync(port);
        var padded = Initialize + new string(' ', chunk == 1 ? 0 : 300_000);
        await connection.SendAsync(Head() + Chunks(padded, chunk) + "0\r\n\r\n");
        Assert.Contains("protocolVersion", await connection.ReadUntilAsync("protocolVersion"));
    }

    [Fact]
    public async Task ExtensionsTrailersAndSplitPacketsAreAccepted()
    {
        using var connection = await Connection.OpenAsync(port);
        var body = $"{Initialize.Length:X};name=value\r\n{Initialize}\r\n0\r\nX-Trailer: 1\r\n\r\n";
        await connection.SendAsync(Head());
        foreach (var part in new[] { body.Substring(0, 1), body.Substring(1, 30), body.Substring(31) })
        {
            await Task.Delay(50);
            await connection.SendAsync(part);
        }
        Assert.Contains("protocolVersion", await connection.ReadUntilAsync("protocolVersion"));
    }

    [Fact]
    public async Task TheConnectionStaysUsableAfterAChunkedRequest()
    {
        using var connection = await Connection.OpenAsync(port);
        await connection.SendAsync(Head() + Chunks(Initialize, 50) + "0\r\n\r\n");
        await connection.ReadUntilAsync("\r\n0\r\n\r\n");
        await connection.SendAsync(Head() + Chunks(Ping, 5) + "0\r\n\r\n");
        Assert.Contains("\"id\":7", await connection.ReadUntilAsync("\"id\":7"));
        await connection.ReadUntilAsync("\r\n0\r\n\r\n");
        await connection.SendAsync("GET /health HTTP/1.1\r\nHost: 127.0.0.1\r\n\r\n");
        Assert.Contains("running", await connection.ReadUntilAsync("running"));
    }

    [Fact]
    public async Task ARefusedChunkedRequestDoesNotSpoilTheNextOne()
    {
        using var connection = await Connection.OpenAsync(port);
        await connection.SendAsync(Head(path: "/unknown") + Chunks(Initialize, 50) + "0\r\n\r\n");
        Assert.Contains(" 404 ", await connection.ReadUntilAsync("\r\n\r\n"));
        await connection.SendAsync("GET /health HTTP/1.1\r\nHost: 127.0.0.1\r\n\r\n");
        Assert.Contains("running", await connection.ReadUntilAsync("running"));
    }

    [Theory]
    [InlineData("xyz\r\n{}\r\n0\r\n\r\n")]
    [InlineData("-2\r\n{}\r\n0\r\n\r\n")]
    [InlineData("FFFFFFFFFFFFFFFF\r\n{}\r\n0\r\n\r\n")]
    [InlineData("2\r\n{}garbage\r\n0\r\n\r\n")]
    public async Task ABrokenChunkIsABadRequestAndEndsTheConnection(string body)
    {
        using var connection = await Connection.OpenAsync(port);
        await connection.SendAsync(Head() + body);
        Assert.Contains(" 400 ", await connection.ReadUntilAsync("\r\n\r\n"));
        await connection.ReadToEndAsync();
    }

    [Theory]
    [InlineData("/mcp", "zz\r\n", 400)]
    [InlineData("/unknown", "", 404)]
    [InlineData("/unknown", "5\r\n{", 404)]
    public async Task ARefusedClientThatStopsSendingIsStillAnswered(string path, string body, int status)
    {
        using var connection = await Connection.OpenAsync(port);
        await connection.SendAsync(Head(path) + body);
        Assert.Contains($" {status} ", await connection.ReadUntilAsync("\r\n\r\n"));
        await connection.ReadToEndAsync();
    }

    [Fact]
    public async Task AnUnknownTransferEncodingIsRefused()
    {
        using var connection = await Connection.OpenAsync(port);
        await connection.SendAsync(Head(encoding: "gzip, chunked") + Chunks(Initialize, 50) + "0\r\n\r\n");
        Assert.Contains(" 501 ", await connection.ReadUntilAsync("\r\n\r\n"));
        await connection.ReadToEndAsync();
    }

    [Fact]
    public async Task ATooLargeChunkedBodyIsRefused()
    {
        using var connection = await Connection.OpenAsync(port);
        await connection.SendAsync(Head() + Chunks(new string(' ', 30_000_001), 1_000_000) + "0\r\n\r\n");
        Assert.Contains(" 413 ", await connection.ReadUntilAsync("\r\n\r\n"));
    }

    private static string Head(string path = "/mcp", string encoding = "chunked") =>
        $"POST {path} HTTP/1.1\r\nHost: 127.0.0.1\r\nContent-Type: application/json\r\nAccept: application/json, text/event-stream\r\nTransfer-Encoding: {encoding}\r\n\r\n";

    private static string Chunks(string body, int size)
    {
        var text = new StringBuilder();
        for (var start = 0; start < body.Length; start += size)
        {
            var length = Math.Min(size, body.Length - start);
            text.Append(length.ToString("x")).Append("\r\n").Append(body, start, length).Append("\r\n");
        }
        return text.ToString();
    }

    /// <summary>One plain connection, so that the test decides what is sent when.</summary>
    private sealed class Connection : IDisposable
    {
        private readonly TcpClient client = new();

        public static async Task<Connection> OpenAsync(int port)
        {
            var connection = new Connection();
            await connection.client.ConnectAsync(IPAddress.Loopback, port);
            connection.client.NoDelay = true;
            return connection;
        }

        public async Task SendAsync(string text)
        {
            var bytes = Encoding.ASCII.GetBytes(text);
            await client.GetStream().WriteAsync(bytes, 0, bytes.Length);
        }

        public Task<string> ReadUntilAsync(string expected) => ReadAsync(text => text.Contains(expected));

        public Task<string> ReadToEndAsync() => ReadAsync(_ => false);

        private async Task<string> ReadAsync(Func<string, bool> done)
        {
            var text = new StringBuilder();
            var buffer = new byte[8192];
            while (!done(text.ToString()))
            {
                var read = client.GetStream().ReadAsync(buffer, 0, buffer.Length);
                if (await Task.WhenAny(read, Task.Delay(TimeSpan.FromSeconds(8))) != read)
                    throw new TimeoutException("No answer. Received so far: " + text);
                if (await read == 0) break;
                text.Append(Encoding.UTF8.GetString(buffer, 0, read.Result));
            }
            return text.ToString();
        }

        public void Dispose() => client.Dispose();
    }
}
