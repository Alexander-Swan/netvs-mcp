using System.Text.Json;
using NetVsMcp.Broker.Services;

namespace NetVsMcp.Broker.Tests.Settings;

public sealed class BrokerOptionsTests
{
    [Fact]
    public void FromArgs_UsesDefaultEndpointWhenNoOverridesAreProvided()
    {
        var options = BrokerOptions.FromArgs([]);

        Assert.Equal($"http://127.0.0.1:{BrokerOptions.DefaultPort}/mcp", options.McpEndpoint);
        Assert.Equal($@"\\.\pipe\{BrokerOptions.DefaultPipeName}", options.PipeName);
    }

    [Fact]
    public void FromArgs_AcceptsMcpPortArgument()
    {
        var options = BrokerOptions.FromArgs(["--mcp-port", "5051"]);

        Assert.Equal("http://127.0.0.1:5051/mcp", options.McpEndpoint);
    }

    [Fact]
    public void FromArgs_AcceptsEqualsStyleEndpointArgument()
    {
        var options = BrokerOptions.FromArgs(["--mcp-endpoint=http://localhost:6060/mcp"]);

        Assert.Equal("http://localhost:6060/mcp", options.McpEndpoint);
    }

    [Fact]
    public void FromArgs_NormalizesBarePipeName()
    {
        var options = BrokerOptions.FromArgs(["--pipe-name", "netvs-mcp-debug"]);

        Assert.Equal(@"\\.\pipe\netvs-mcp-debug", options.PipeName);
    }

    [Fact]
    public void FromArgs_RejectsInvalidPort()
    {
        var exception = Assert.Throws<InvalidOperationException>(
            () => BrokerOptions.FromArgs(["--mcp-port", "70000"]));

        Assert.Contains("Invalid MCP port", exception.Message);
    }

    [Fact]
    public void ApplyPersistedSettings_OverridesOnlyProvidedFields()
    {
        var options = BrokerOptions.LocalDefault.ApplyPersistedSettings(
            new BrokerSettings(Port: 5099));

        Assert.Equal("http://127.0.0.1:5099/mcp", options.McpEndpoint);
        Assert.Equal(BrokerOptions.LocalDefault.PipeName, options.PipeName);
    }

    [Fact]
    public void FromArgs_AcceptsAnalyticsDatabasePathArgument()
    {
        var options = BrokerOptions.FromArgs(["--analytics-db", @"C:\Temp\netvs-analytics-test.db"]);

        Assert.Equal(@"C:\Temp\netvs-analytics-test.db", options.AnalyticsDatabaseFilePath);
    }

    [Fact]
    public void DefaultAnalyticsDatabasePath_IsSeparatedByBuildConfiguration()
    {
#if DEBUG
        Assert.Equal(
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "NetVsMcp", "Debug", "Analytics", "analytics.db"),
            BrokerOptions.DefaultAnalyticsDatabasePath);
#else
        Assert.EndsWith(Path.Combine("Analytics", "analytics.db"), BrokerOptions.DefaultAnalyticsDatabasePath);
        Assert.Contains(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            BrokerOptions.DefaultAnalyticsDatabasePath);
#endif
    }

    [Fact]
    public void McpRegistrationJson_IncludesDefaultAndWebAutomationServers()
    {
        using var document = JsonDocument.Parse(BrokerOptions.LocalDefault.McpRegistrationJson);
        var servers = document.RootElement.GetProperty("mcpServers");

        Assert.Equal("http", servers.GetProperty(BrokerOptions.DefaultMcpServerName).GetProperty("type").GetString());
        Assert.Equal(
            BrokerOptions.LocalDefault.McpEndpoint,
            servers.GetProperty(BrokerOptions.DefaultMcpServerName).GetProperty("url").GetString());
        Assert.Equal("http", servers.GetProperty(BrokerOptions.DefaultMcpWebAutomationServerName).GetProperty("type").GetString());
        Assert.Equal(
            BrokerOptions.LocalDefault.McpWebAutomationEndpoint,
            servers.GetProperty(BrokerOptions.DefaultMcpWebAutomationServerName).GetProperty("url").GetString());
    }
}
