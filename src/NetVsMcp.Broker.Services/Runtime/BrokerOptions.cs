using System.IO;
using System.Security.Principal;
using NetVsMcp.Contracts;

namespace NetVsMcp.Broker.Services;

public sealed record BrokerOptions(
    string McpEndpoint,
    string PipeName,
    string? LogsDirectory = null,
    string? TokenFilePath = null,
    string? SessionsDirectory = null,
    string? SettingsFilePath = null,
    string? AnalyticsDatabasePath = null,
    bool RequireRetainedSessionState = false)
{
    public static BrokerOptions LocalDefault { get; } = new(
        $"http://127.0.0.1:{DefaultPort}/mcp",
        $@"\\.\pipe\{DefaultPipeName}",
        DefaultLogsDirectory);

    public static BrokerOptions FromArgs(string[]? args) => LocalDefault.WithArgs(args);

    /// <summary>Applies command-line argument overrides on top of this instance. CLI args take the highest precedence.</summary>
    public BrokerOptions WithArgs(string[]? args)
    {
        var options = this;

        foreach (var (name, value) in ParseArgs(args ?? []))
        {
            options = ApplyOption(options, name, value);
        }

        return options;
    }

    /// <summary>Applies persisted settings on top of the compiled-in defaults. Call <see cref="WithArgs"/> afterwards so CLI args still win.</summary>
    public BrokerOptions ApplyPersistedSettings(BrokerSettings settings)
    {
        var options = this;

        if (settings.Port is int port)
        {
            options = options.WithPort(port);
        }

        if (!StringGuard.IsNullOrWhiteSpace(settings.LogsDirectory))
        {
            options = options with { LogsDirectory = settings.LogsDirectory };
        }

        if (!StringGuard.IsNullOrWhiteSpace(settings.SessionsDirectory))
        {
            options = options with { SessionsDirectory = settings.SessionsDirectory };
        }

        return options;
    }

    // Debug builds use a different port/pipe name than Release builds so a developer can run a
    // locally-built Debug broker side by side with a Release broker installed via the MSI.
#if DEBUG
    public static int DefaultPort => 5051;

    public static string DefaultPipeName => "netvs-mcp-debug-" + SanitizeUserKey(CurrentUserKey);

    public static string DefaultMcpServerName => "netvs-debug";

    public static string DefaultMcpWebAutomationServerName => "netvs-debug-web-automation";
#else
    public static int DefaultPort => 5050;

    public static string DefaultPipeName => "netvs-mcp-" + SanitizeUserKey(CurrentUserKey);

    public static string DefaultMcpServerName => "netvs";

    public static string DefaultMcpWebAutomationServerName => "netvs-web-automation";
#endif

    private static string CurrentUserKey
    {
        get
        {
            using var identity = WindowsIdentity.GetCurrent();
            return identity.User?.Value ?? Environment.UserName;
        }
    }

    public static string DefaultLogsDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "NetVsMcp",
        "Logs");

    public string EffectiveLogsDirectory =>
        StringGuard.IsNullOrWhiteSpace(LogsDirectory) ? DefaultLogsDirectory : LogsDirectory;

    public static string DefaultTokenFilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "NetVsMcp",
        "broker.token");

    public string EffectiveTokenFilePath =>
        StringGuard.IsNullOrWhiteSpace(TokenFilePath) ? DefaultTokenFilePath : TokenFilePath;

    public static string DefaultSessionsDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "NetVsMcp",
        "Sessions");

    public string EffectiveSessionsDirectory =>
        StringGuard.IsNullOrWhiteSpace(SessionsDirectory) ? DefaultSessionsDirectory : SessionsDirectory;

    public static string DefaultSettingsFilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "NetVsMcp",
        "settings.json");

    public string EffectiveSettingsFilePath =>
        StringGuard.IsNullOrWhiteSpace(SettingsFilePath) ? DefaultSettingsFilePath : SettingsFilePath;

#if DEBUG && NET472
    public static string DefaultAnalyticsDatabasePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "NetVsMcp",
        "Debug",
        "Analytics",
        "analytics.db");
#elif DEBUG
    public static string DefaultAnalyticsDatabasePath => Path.Combine(
        AppContext.BaseDirectory,
        "Analytics",
        "analytics.db");
#else
    public static string DefaultAnalyticsDatabasePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "NetVsMcp",
        "Analytics",
        "analytics.db");
#endif

    public string AnalyticsDatabaseFilePath =>
        StringGuard.IsNullOrWhiteSpace(AnalyticsDatabasePath) ? DefaultAnalyticsDatabasePath : AnalyticsDatabasePath;

    public int Port => Uri.TryCreate(McpEndpoint, UriKind.Absolute, out var uri) ? uri.Port : DefaultPort;

    public string McpWebAutomationEndpoint =>
        McpEndpoint.EndsWith("/mcp", StringComparison.Ordinal)
            ? McpEndpoint[..^"/mcp".Length] + "/mcp-wu"
            : McpEndpoint + "-wu";

    public BrokerOptions WithPort(int port) => this with { McpEndpoint = ReplaceEndpointPort(McpEndpoint, port.ToString()) };

    private static BrokerOptions ApplyOption(BrokerOptions options, string name, string? value)
    {
        if (StringGuard.IsNullOrWhiteSpace(value))
        {
            return options;
        }

        return NormalizeOptionName(name) switch
        {
            "mcp-endpoint" => options with { McpEndpoint = value },
            "mcp-port" => options with { McpEndpoint = ReplaceEndpointPort(options.McpEndpoint, value) },
            "pipe-name" => options with { PipeName = NormalizePipeName(value) },
            "logs-dir" => options with { LogsDirectory = value },
            "token-file" => options with { TokenFilePath = value },
            "sessions-dir" => options with { SessionsDirectory = value },
            "settings-file" => options with { SettingsFilePath = value },
            "analytics-db" => options with { AnalyticsDatabasePath = value },
            _ => options
        };
    }

    private static IEnumerable<(string Name, string Value)> ParseArgs(string[] args)
    {
        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            if (!arg.StartsWith("--", StringComparison.Ordinal))
            {
                continue;
            }

            var option = arg[2..];
            var separator = option.IndexOf('=');
            if (separator >= 0)
            {
                yield return (option[..separator], option[(separator + 1)..]);
                continue;
            }

            if (i + 1 < args.Length && !args[i + 1].StartsWith("--", StringComparison.Ordinal))
            {
                yield return (option, args[++i]);
            }
        }
    }

    private static string ReplaceEndpointPort(string endpoint, string portText)
    {
        if (!int.TryParse(portText, out var port) || port is < 0 or > 65535)
        {
            throw new InvalidOperationException($"Invalid MCP port '{portText}'.");
        }

        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri))
        {
            throw new InvalidOperationException($"Invalid MCP endpoint '{endpoint}'.");
        }

        var builder = new UriBuilder(uri)
        {
            Port = port
        };
        return builder.Uri.ToString().TrimEnd('/');
    }

    private static string NormalizePipeName(string value)
    {
        return value.StartsWith(@"\\.\pipe\", StringComparison.OrdinalIgnoreCase)
            ? value
            : $@"\\.\pipe\{value}";
    }

    private static string NormalizeOptionName(string name) =>
        name.Trim().Replace('_', '-').ToLowerInvariant();

    private static string SanitizeUserKey(string value)
    {
        foreach (var invalid in new[] { '\\', '/', ':', '*', '?', '"', '<', '>', '|', ' ' })
        {
            value = value.Replace(invalid, '-');
        }

        return value;
    }

    public string McpRegistrationJson =>
        $$"""
        {
          "mcpServers": {
            "{{DefaultMcpServerName}}": {
              "type": "http",
              "url": "{{McpEndpoint}}"
            },
            "{{DefaultMcpWebAutomationServerName}}": {
              "type": "http",
              "url": "{{McpWebAutomationEndpoint}}"
            }
          }
        }
        """;
}
