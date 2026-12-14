using System.ComponentModel;
using ModelContextProtocol.Server;
using NetVsMcp.Broker.Services;
using NetVsMcp.Contracts.Debugging;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Tools;

namespace NetVsMcp.Broker.Core.ToolServices.Debugging;

internal sealed partial class DebuggingToolService : BrokerToolServiceBase
{
    private const string BreakpointActionMetadataWarning =
        "This extension did not confirm enforcement of 'dependsOnBreakpointName'. The breakpoint may stop before its prerequisite is hit.";

    private static bool HasUnsupportedBreakpointActionMetadata(BreakpointSetRequest request) =>
        !StringGuard.IsNullOrWhiteSpace(request.DependsOnBreakpointName);

    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "breakpoint_set", Title = "Breakpoint Set", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Sets a source breakpoint, conditional breakpoint, hit-count breakpoint, or tracepoint in Visual Studio. Use actionMessage with continueAfterAction=true to log without stopping, then tracepoint_data to read collected messages with sequence and collection status. dependsOnBreakpointName configures Visual Studio's native prerequisite relationship; requires a unique exact prerequisite name. A created breakpoint can remain unbound; inspect breakpoint_diagnostics when binding matters. Returns the exact breakpoint name string used by follow-up operations.")]
    public Task<ToolResponse<BreakpointInfo>> BreakpointSet(
        [Description(DocumentPathParameterDescription)]
        string documentPath,
        [Description(LineParameterDescription)]
        int line,
        [Description(ColumnParameterDescription)]
        int column = 1,
        [Description("Optional debugger boolean expression; the breakpoint stops when it evaluates true.")]
        string? condition = null,
        [Description("Optional informational action label; use actionMessage and continueAfterAction to configure tracepoint behavior.")]
        string? action = null,
        [Description("Optional tracepoint message; {expression} placeholders interpolate debugger values when hit.")]
        string? actionMessage = null,
        [Description("Resume automatically after logging actionMessage when true; false retains normal breakpoint stopping behavior.")]
        bool continueAfterAction = false,
        [Description("Optional hit count. Zero or omission disables hit-count filtering; positive values use hitCountType.")]
        int? hitCount = null,
        [Description("Hit-count comparison: equals (default), multiple, or greaterThanOrEqual.")]
        string? hitCountType = null,
        [Description("Only enable after this exact, uniquely named stopping prerequisite breakpoint is hit. Unsupported Visual Studio versions fail before creation. Non-stopping tracepoint prerequisites are unsupported. Does not change the prerequisite's stopping behavior.")]
        string? dependsOnBreakpointName = null,
        [Description("Optional group label for breakpoint_group_list, breakpoint_group_enable, and breakpoint_group_remove.")]
        string? groupName = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) =>
        BreakpointSetCore(documentPath, line, column, condition, action, actionMessage, continueAfterAction,
            hitCount, hitCountType, dependsOnBreakpointName, groupName, sessionId, solutionName, solutionPath, cancellationToken);

    private async Task<ToolResponse<BreakpointInfo>> BreakpointSetCore(
        string documentPath,
        int line,
        int column = 1,
        string? condition = null,
        string? action = null,
        string? actionMessage = null,
        bool continueAfterAction = false,
        int? hitCount = null,
        string? hitCountType = null,
        string? dependsOnBreakpointName = null,
        string? groupName = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default,
        string? tracepointFilePath = null)
    {
        if (StringGuard.IsNullOrWhiteSpace(documentPath))
        {
            return AuditLocalFailure<BreakpointInfo>(
                nameof(BreakpointSet),
                sessionId,
                solutionName,
                solutionPath,
                "Document path is required.");
        }

        if (line < 1)
        {
            return AuditLocalFailure<BreakpointInfo>(
                nameof(BreakpointSet),
                sessionId,
                solutionName,
                solutionPath,
                "Breakpoint line must be greater than zero.");
        }

        if (column < 1)
        {
            return AuditLocalFailure<BreakpointInfo>(
                nameof(BreakpointSet),
                sessionId,
                solutionName,
                solutionPath,
                "Breakpoint column must be greater than zero.");
        }

        if (hitCount is < 0)
        {
            return AuditLocalFailure<BreakpointInfo>(
                nameof(BreakpointSet),
                sessionId,
                solutionName,
                solutionPath,
                "Breakpoint hit count must be zero or greater.");
        }

        var request = new BreakpointSetRequest
        {
            DocumentPath = documentPath.Trim(),
            Line = line,
            Column = column,
            Condition = NormalizeOptional(condition),
            Action = NormalizeOptional(action),
            ActionMessage = NormalizeOptional(actionMessage),
            ContinueAfterAction = continueAfterAction,
            HitCount = hitCount,
            HitCountType = NormalizeOptional(hitCountType),
            DependsOnBreakpointName = NormalizeOptional(dependsOnBreakpointName),
            GroupName = NormalizeOptional(groupName),
            TracepointFilePath = tracepointFilePath
        };

        var response = await DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.BreakpointSetAsync(request, ct),
            cancellationToken);

        if (response.Success && HasUnsupportedBreakpointActionMetadata(request) && response.Value?.DependencyEnforced != true)
        {
            return response with { Message = BreakpointActionMetadataWarning };
        }

        return response;
    }

    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "breakpoint_list", Title = "Breakpoint List", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Lists breakpoints from the routed VS session. Returns exact breakpoint names and configured settings including tracepoint messages/continuation. Default enabled/Break flags and repeated source coordinates are omitted.")]
    public Task<ToolResponse<BreakpointListResult>> BreakpointList(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            static (connection, ct) => connection.BreakpointListAsync(ct),
            cancellationToken);
    }

    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "breakpoint_group_list", Title = "Breakpoint Group List", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Lists breakpoint groups from the routed VS session. Returns groups as object keys with breakpoint arrays; the empty-string key holds ungrouped entries. Set groupName to select one group.")]
    public Task<ToolResponse<BreakpointGroupListResult>> BreakpointGroupList(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default,
        string? groupName = null)
    {
        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            async (connection, ct) =>
            {
                var breakpoints = await connection.BreakpointListAsync(ct);
                var selected = groupName is null ? breakpoints.Breakpoints : breakpoints.Breakpoints
                    .Where(breakpoint => string.Equals(NormalizeOptional(breakpoint.GroupName),
                        NormalizeOptional(groupName), StringComparison.OrdinalIgnoreCase)).ToArray();
                var groups = selected
                    .Select(breakpoint => NormalizeOptional(breakpoint.GroupName))
                    .Where(group => group is not null)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Select(group => group!)
                    .ToArray();
                return new BreakpointGroupListResult(groups, selected);
            },
            cancellationToken);
    }

    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "breakpoint_remove", Title = "Breakpoint Remove", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Removes breakpoints in the routed VS session. Returns true if at least one breakpoint was removed; false if none matched.")]
    public Task<ToolResponse<BreakpointRemoveResult>> BreakpointRemove(
        string? name = null,
        [Description(OptionalDocumentPathParameterDescription)]
        string? documentPath = null,
        [Description("1-based line number; used with documentPath to identify the breakpoint to remove.")]
        int line = 0,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        var validation = ValidateBreakpointLookup(name, documentPath, line);
        if (validation is not null)
        {
            return Task.FromResult(ToolResponse<BreakpointRemoveResult>.Fail(validation));
        }

        var request = new BreakpointRemoveRequest
        {
            Name = NormalizeOptional(name),
            DocumentPath = NormalizeOptional(documentPath),
            Line = line
        };

        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.BreakpointRemoveAsync(request, ct),
            cancellationToken);
    }

    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "breakpoint_enable", Title = "Breakpoint Enable", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Enables or disables breakpoints in the routed VS session. Pass continueExecution when disabling to resume the debugger afterward; such calls retain observed execution state. Returns true when updated or false when unmatched. Resume requests return updated and resumeOutcome; pending or modal results retain recovery evidence.")]
    public Task<ToolResponse<BreakpointEnableResult>> BreakpointEnable(
        bool enabled,
        string? name = null,
        [Description(OptionalDocumentPathParameterDescription)]
        string? documentPath = null,
        [Description("1-based line number; used with documentPath to identify the breakpoint to enable or disable.")]
        int line = 0,
        [Description("When disabling, continue debugger execution afterward if it is paused.")]
        bool continueExecution = false,
        int settleTimeoutMilliseconds = 300,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        var validation = ValidateBreakpointLookup(name, documentPath, line);
        if (validation is not null)
        {
            return Task.FromResult(ToolResponse<BreakpointEnableResult>.Fail(validation));
        }

        if (settleTimeoutMilliseconds < 0)
        {
            return Task.FromResult(ToolResponse<BreakpointEnableResult>.Fail("settleTimeoutMilliseconds must be zero or greater."));
        }

        var request = new BreakpointEnableRequest
        {
            Name = NormalizeOptional(name),
            DocumentPath = NormalizeOptional(documentPath),
            Line = line,
            Enabled = enabled
        };

        return DispatchDebugValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            async (connection, session, ct) =>
            {
                var result = await connection.BreakpointEnableAsync(request, ct);

                if (enabled)
                {
                    return result;
                }

                var state = await SettleDebuggerStateAsync(connection, session, continueExecution, settleTimeoutMilliseconds, ct);
                return result with { State = state };
            },
            cancellationToken);
    }

    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "breakpoint_group_enable", Title = "Breakpoint Group Enable", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Enables or disables all breakpoints in a group through the routed VS session. Pass continueExecution when disabling to resume the debugger afterward; such calls retain observed execution state. Returns matched/updated counts, with execution state when applicable.")]
    public Task<ToolResponse<BreakpointGroupOperationResult>> BreakpointGroupEnable(
        string groupName,
        bool enabled,
        [Description("When disabling, continue debugger execution afterward if it is paused.")]
        bool continueExecution = false,
        int settleTimeoutMilliseconds = 300,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (StringGuard.IsNullOrWhiteSpace(groupName))
        {
            return Task.FromResult(ToolResponse<BreakpointGroupOperationResult>.Fail("Breakpoint group name is required."));
        }

        if (settleTimeoutMilliseconds < 0)
        {
            return Task.FromResult(ToolResponse<BreakpointGroupOperationResult>.Fail("settleTimeoutMilliseconds must be zero or greater."));
        }

        var normalizedGroupName = groupName.Trim();
        return DispatchDebugValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            async (connection, session, ct) =>
            {
                var result = await connection.BreakpointGroupMutateAsync(new(normalizedGroupName, enabled), ct);

                DebuggerStateInfo? state = null;
                if (!enabled)
                {
                    state = await SettleDebuggerStateAsync(connection, session, continueExecution, settleTimeoutMilliseconds, ct);
                }

                return result with { State = state };
            },
            cancellationToken, unsupportedByVsixMessage: "Breakpoint group ownership validation is unavailable in the selected session. No location-based fallback was attempted.");
    }

    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "breakpoint_group_remove", Title = "Breakpoint Group Remove", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Removes all breakpoints in a group through the routed VS session. Returns the number removed directly.")]
    public Task<ToolResponse<BreakpointGroupOperationResult>> BreakpointGroupRemove(
        string groupName,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (StringGuard.IsNullOrWhiteSpace(groupName))
        {
            return Task.FromResult(ToolResponse<BreakpointGroupOperationResult>.Fail("Breakpoint group name is required."));
        }

        var normalizedGroupName = groupName.Trim();
        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            async (connection, ct) =>
            {
                return await connection.BreakpointGroupMutateAsync(new(normalizedGroupName), ct);
            },
            cancellationToken, unsupportedByVsixMessage: "Breakpoint group ownership validation is unavailable in the selected session. No location-based fallback was attempted.");
    }

    private static IEnumerable<BreakpointInfo> BreakpointsInGroup(
        IEnumerable<BreakpointInfo> breakpoints,
        string groupName)
    {
        return breakpoints.Where(breakpoint =>
            string.Equals(breakpoint.GroupName, groupName, StringComparison.OrdinalIgnoreCase));
    }

    private static string? ValidateBreakpointLookup(
        string? name,
        string? documentPath,
        int line)
    {
        if (!StringGuard.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        if (StringGuard.IsNullOrWhiteSpace(documentPath))
        {
            return "Breakpoint name or document path is required.";
        }

        return line < 1
            ? "Breakpoint line must be greater than zero."
            : null;
    }
}
