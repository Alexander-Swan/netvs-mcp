using System.ComponentModel;
using ModelContextProtocol.Server;
using NetVsMcp.Contracts.Logging;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Tools;

namespace NetVsMcp.Broker.Core.ToolServices.Diagnostics;

internal sealed partial class DiagnosticsToolService : BrokerToolServiceBase
{
    [BrokerToolMetadata(BrokerToolCategory.Broker, requiresVisualStudioSession: false, CompactOutput = true)]
    [McpServerTool(Name = "vs_get_logs", Title = "Get NetVsMcp Logs", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Returns recent NetVsMcp router log files with bounded tail text. Level filtering searches the recent file window; truncated marks omitted older content. Returns log file entries directly without duplicated filename/directory fields; truncation remains explicit.")]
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
        // Bound the input too: audit files can exceed the CLR string limit.
        // Snapshot the length so an actively appended log cannot extend the read.
        const int maxWindowBytes = 4 * 1024 * 1024;
        using var input = new FileStream(file.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var length = input.Length;
        System.Text.Encoding encoding;
        using (var probe = new StreamReader(input, System.Text.Encoding.UTF8, true, 128, leaveOpen: true))
        {
            probe.Peek();
            encoding = probe.CurrentEncoding;
        }
        var budget = minLevel is null ? Math.Min(maxWindowBytes, (long)maxChars * 4 + 8) : maxWindowBytes;
        var start = Math.Max(0, length - budget);
        var alignment = encoding.CodePage is 12000 or 12001 ? 4 : encoding.CodePage is 1200 or 1201 ? 2 : 1;
        start -= start % alignment;
        input.Position = start;
        var bytes = new byte[(int)(length - start)];
        var read = 0;
        while (read < bytes.Length)
        {
            var count = input.Read(bytes, read, bytes.Length - read);
            if (count == 0) break;
            read += count;
        }
        using var window = new MemoryStream(bytes, 0, read);
        using var reader = new StreamReader(window, encoding, detectEncodingFromByteOrderMarks: start == 0);
        var text = reader.ReadToEnd();
        if (minLevel is not null)
        {
            // A seek can land inside a JSON record or a UTF-8 sequence.
            if (start > 0)
            {
                var newline = text.IndexOf('\n');
                text = newline < 0 ? "" : text.Substring(newline + 1);
            }
            text = FilterLogTextByLevel(text, minLevel.Value);
        }

        var truncated = start > 0 || text.Length > maxChars;
        if (text.Length > maxChars)
        {
            text = text.Substring(text.Length - maxChars, maxChars);
        }

        return new BrokerLogEntry(
            file.FullName,
            file.Name,
            new DateTimeOffset(file.LastWriteTimeUtc, TimeSpan.Zero),
            length,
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
