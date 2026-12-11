using NetVsMcp.Contracts;
using ModelContextProtocol.Server;
using System.ComponentModel;
using System.IO;
using NetVsMcp.Contracts.Logging;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Tools;

namespace NetVsMcp.Broker.Services;

internal sealed partial class BrokerToolService
{
    [BrokerToolMetadata(BrokerToolCategory.Broker, requiresVisualStudioSession: false, CompactOutput = true)]
    [McpServerTool(Name = "vs_get_logs", Title = "Get Broker Logs", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Returns recent broker log files with bounded tail text. Compact output. Returns log file entries directly without duplicated filename/directory fields; truncation remains explicit.")]
    public ToolResponse<BrokerLogResult> VsGetLogs(int maxFiles = 5, int maxCharsPerFile = 8000, string? minLevel = null)
    {
        if (maxFiles <= 0)
        {
            return FailWithCode<BrokerLogResult>("Max files must be greater than zero.", ToolErrorCodes.InvalidRequest);
        }

        if (maxCharsPerFile <= 0)
        {
            return FailWithCode<BrokerLogResult>("Max chars per file must be greater than zero.", ToolErrorCodes.InvalidRequest);
        }

        if (!TryParseLogLevel(minLevel, out var parsedMinLevel))
        {
            return FailWithCode<BrokerLogResult>("minLevel must be one of: debug, info, warning, error.", ToolErrorCodes.InvalidRequest);
        }

        var request = new { maxFiles, maxCharsPerFile, minLevel };
        try
        {
            var logsDirectory = _runtime.Options.EffectiveLogsDirectory;
            if (!Directory.Exists(logsDirectory))
            {
                var empty = ToolResponse<BrokerLogResult>.Ok(new BrokerLogResult(logsDirectory, []));
                AuditToolResult(nameof(VsGetLogs), null, empty.Success, null, empty.Message);
                return empty;
            }

            var files = Directory.EnumerateFiles(logsDirectory)
                .Select(path => new FileInfo(path))
                .OrderByDescending(file => file.LastWriteTimeUtc)
                .Take(maxFiles)
                .Select(file => ReadBrokerLogEntry(file, maxCharsPerFile, parsedMinLevel))
                .ToArray();
            var response = ToolResponse<BrokerLogResult>.Ok(new BrokerLogResult(logsDirectory, files));
            AuditToolResult(nameof(VsGetLogs), null, response.Success, null, response.Message);
            return response;
        }
        catch (Exception ex)
        {
            return AuditBrokerException<BrokerLogResult>(nameof(VsGetLogs), ex, requestPayload: request);
        }
    }

    private static BrokerLogEntry ReadBrokerLogEntry(FileInfo file, int maxChars, BrokerLogLevel? minLevel)
    {
        var text = File.ReadAllText(file.FullName);
        if (minLevel is not null)
        {
            text = FilterLogTextByLevel(text, minLevel.Value);
        }

        var truncated = text.Length > maxChars;
        if (truncated)
        {
            text = text.Substring(text.Length - maxChars, maxChars);
        }

        return new BrokerLogEntry(
            file.FullName,
            file.Name,
            new DateTimeOffset(file.LastWriteTimeUtc, TimeSpan.Zero),
            file.Length,
            text,
            truncated);
    }

    private static bool TryParseLogLevel(string? value, out BrokerLogLevel? level)
    {
        if (StringGuard.IsNullOrWhiteSpace(value))
        {
            level = null;
            return true;
        }

        if (Enum.TryParse<BrokerLogLevel>(value.Trim(), ignoreCase: true, out var parsed))
        {
            level = parsed;
            return true;
        }

        level = null;
        return false;
    }

    private static string FilterLogTextByLevel(string text, BrokerLogLevel minLevel)
    {
        var lines = text.Split(
            new[] { "\r\n", "\n" },
            StringSplitOptions.None);
        var matches = lines.Where(line =>
            !StringGuard.IsNullOrWhiteSpace(line) &&
            TryReadLogLevel(line, out var level) &&
            level >= minLevel);
        return string.Join(Environment.NewLine, matches);
    }

    private static bool TryReadLogLevel(string line, out BrokerLogLevel level)
    {
        try
        {
            using var document = System.Text.Json.JsonDocument.Parse(line);
            if (!document.RootElement.TryGetProperty("level", out var levelElement))
            {
                level = BrokerLogLevel.Info;
                return true;
            }

            if (levelElement.ValueKind == System.Text.Json.JsonValueKind.String &&
                Enum.TryParse(levelElement.GetString(), ignoreCase: true, out level))
            {
                return true;
            }

            if (levelElement.ValueKind == System.Text.Json.JsonValueKind.Number &&
                levelElement.TryGetInt32(out var numeric) &&
                Enum.IsDefined(typeof(BrokerLogLevel), numeric))
            {
                level = (BrokerLogLevel)numeric;
                return true;
            }
        }
        catch (System.Text.Json.JsonException)
        {
        }

        level = BrokerLogLevel.Info;
        return false;
    }
}
