using System.ComponentModel;
using ModelContextProtocol.Server;
using NetVsMcp.Broker.Services;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Tools;

namespace NetVsMcp.Broker.Core.ToolServices.Debugging;

[McpServerToolType]
internal sealed partial class DebuggingToolService : BrokerToolServiceBase
{
    private readonly BrokerToolService _tools;
    internal DebuggingToolService(BrokerToolService tools, BrokerRuntime runtime, IInspectionResponseFormatter formatter, DialogAutomationCoordinator dialogs)
        : base(runtime, formatter, dialogs) => _tools = tools;
    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "breakpoint_diagnostics", Title = "Inspect Breakpoint Binding Evidence", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Reads binding evidence without changing breakpoints/execution in design, running or paused mode. Pages 50 roots by default (max 100), with up to 20 bound locations per root/200 per response; returns bound/pending/disabled/notDebugging/unknown, automation type, counts, process/source locations and truncation. Includes up to 32 historical generation-local warnings/errors, newest first. Notifications are not correlated to roots or proof of current errors; missing notifications do not prove error-free binding, and observation may start late. Refresh volatile pages after edits. Never infers binding from Enabled/filenames. While paused, use module_list/debug_source_evidence for symbol/source mismatches. Returns direct evidence with pagination, truncation, unavailable states and distinct identities.")]
    public Task<ToolResponse<BreakpointDiagnosticsOutput>> BreakpointDiagnostics(int offset = 0, int maxItems = 50,
        string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default)
    {
        if (offset < 0 || maxItems is < 1 or > 100)
            return Task.FromResult(FailWithCode<BreakpointDiagnosticsOutput>("offset must be nonnegative and maxItems must be 1–100.", ToolErrorCodes.InvalidRequest));
        return DispatchValueAsync(sessionId, solutionName, solutionPath,
            async (connection, ct) => _inspectionResponseFormatter.FormatBreakpointDiagnostics(
                await connection.BreakpointDiagnosticsAsync(new(offset, maxItems), ct)), cancellationToken);
    }

}
