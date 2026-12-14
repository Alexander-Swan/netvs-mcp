using System.ComponentModel;
using ModelContextProtocol.Server;
using NetVsMcp.Broker.Services;
using NetVsMcp.Contracts.Debugging;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Tools;

namespace NetVsMcp.Broker.Core.ToolServices.Debugging;

internal sealed partial class DebuggingToolService : BrokerToolServiceBase
{
    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "tracepoint_set", Title = "Tracepoint Set", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Creates a continuing source tracepoint. Messages interpolate {expression} debugger values. Without filePath, query retained hits with tracepoint_data. With an absolute filePath, append JSONL hits directly to that file instead of retaining them in memory; concurrent readers may tail the file. Parent directory must exist. Writers drain and flush when debugging ends. Returns exact breakpoint name.")]
    public Task<ToolResponse<BreakpointInfo>> TracepointSet(
        string documentPath, int line, string message,
        [Description("Optional absolute JSONL destination on the Visual Studio machine. Created if missing, appended if existing. Shared by tracepoints targeting the same path.")] string? filePath = null,
        string? groupName = null, string? condition = null, int column = 1,
        int? hitCount = null, string? hitCountType = null,
        [Description(SessionSelectorDescription)] string? session = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(message) || (filePath is not null && string.IsNullOrWhiteSpace(filePath)))
            return Task.FromResult(FailWithCode<BreakpointInfo>("A message and, when supplied, nonempty filePath are required.", ToolErrorCodes.InvalidRequest));
        return WithSessionSelector(session, id => BreakpointSetCore(documentPath, line, column, condition, "Print", message, true,
            hitCount, hitCountType, groupName: groupName, sessionId: id, cancellationToken: cancellationToken,
            tracepointFilePath: filePath));
    }

    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "tracepoint_remove", Title = "Tracepoint Remove", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Removes one exact continuing tracepoint or all continuing tracepoints in a group. Supply exactly one of name/groupName. Stopping breakpoints are preserved. Optional filePath appends a snapshot of selected memory-backed points' retained data to JSONL before removal; failure prevents removal. Already file-backed points are only removed and their files remain unchanged. A fully file-backed selection ignores filePath. Dumping preserves retained data and reports throughSequence; hits completed after the snapshot remain only in retained data. Returns matched/removed counts and optional dump path/count/cursor.")]
    public Task<ToolResponse<TracepointRemoveResult>> TracepointRemove(
        [Description("Unique exact tracepoint name. Mutually exclusive with groupName.")] string? name = null,
        [Description("Remove all continuing tracepoints in this group, case-insensitively. Empty selects ungrouped tracepoints. Mutually exclusive with name.")] string? groupName = null,
        [Description("Optional absolute JSONL dump path on the VS machine. Parent directory must exist. Existing files are appended; live capture destinations cannot be used.")] string? filePath = null,
        [Description(SessionSelectorDescription)] string? session = null,
        CancellationToken cancellationToken = default)
    {
        if ((name is null) == (groupName is null) || name is not null && string.IsNullOrWhiteSpace(name) ||
            filePath is not null && string.IsNullOrWhiteSpace(filePath))
            return Task.FromResult(FailWithCode<TracepointRemoveResult>("Select exactly one exact name or groupName; filePath must be nonempty when supplied.", ToolErrorCodes.InvalidRequest));
        var request = new TracepointRemoveRequest(name, groupName?.Trim(), filePath);
        return WithSessionSelector(session, id => DispatchValueAsync(id, null, null,
            (connection, ct) => connection.TracepointRemoveAsync(request, ct), cancellationToken));
    }

    private static bool InvalidTracepointScope(string? name, string? groupName, string? documentPath, int? line, bool all, bool clearing)
    {
        var count = (name is null ? 0 : 1) + (groupName is null ? 0 : 1) + (documentPath is null ? 0 : 1) + (all ? 1 : 0);
        return count > 1 || (clearing && count != 1) || (name is not null && StringGuard.IsNullOrWhiteSpace(name)) ||
            (documentPath is not null && StringGuard.IsNullOrWhiteSpace(documentPath)) || (line.HasValue && (line < 1 || documentPath is null));
    }


    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "tracepoint_data", Title = "Tracepoint Data", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Reads retained in-memory source-tracepoint messages without pausing. File-backed hits are only in their JSONL files; collectionError also reports file failures and dropped hits. Select groupName, documentPath (optional line), or exact breakpoint name; omit for the session. Records preserve name/group/location, process/thread and evaluation errors after breakpoint removal. Returns sequence cursors, hasMore, truncation, collectionStatus and retainedRecords/matchingRecords. Pass nextSequence as afterSequence; reads do not consume records. Empty results do not prove no hits. Clear the investigation's results with tracepoint_data_clear when finished unless preservation is requested; all=true is only for intended session-wide cleanup. No additional count/message-length limit. Returns records and collection metadata; false flags omitted.")]
    public Task<ToolResponse<TracepointResultsResult>> TracepointResults(
        [Description("Optional exact breakpoint name; records remain readable after its removal.")] string? name = null,
        [Description("Exclusive session-wide cursor; pass nextSequence from the preceding page. Zero reads retained history.")] long afterSequence = 0,
        [Description("Maximum records to return, 1-500; defaults to 100.")] int maxRecords = 100,
        [Description(SessionSelectorDescription)] string? session = null,
        CancellationToken cancellationToken = default,
        [Description("Select this group, case-insensitively; empty string selects ungrouped tracepoints. Mutually exclusive with name/documentPath.")] string? groupName = null,
        [Description("Select a source file, optionally narrowed by line. Mutually exclusive with name/groupName.")] string? documentPath = null,
        [Description("Optional 1-based source line; requires documentPath.")] int? line = null)
    {
        if (InvalidTracepointScope(name, groupName, documentPath, line, false, false) || afterSequence < 0 || maxRecords is < 1 or > 500)
            return Task.FromResult(FailWithCode<TracepointResultsResult>("Select name, groupName, or documentPath with optional positive line; afterSequence must be nonnegative and maxRecords 1-500.", ToolErrorCodes.InvalidRequest));
        var request = new TracepointResultsRequest(name, afterSequence, maxRecords, groupName?.Trim(), documentPath, line);
        return WithSessionSelector(session, id => DispatchValueAsync(id, null, null,
            (connection, ct) => connection.TracepointResultsAsync(request, ct), cancellationToken));
    }


    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "tracepoint_data_clear", Title = "Tracepoint Data Clear", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false)]
    [Description("Deletes stored tracepoint messages, leaving tracepoints and collection active. Select one groupName, documentPath (optionally line), exact name, or all=true for the routed session. Works on retained results after breakpoint removal. Session sequence numbers never reset. Older cursors conservatively report truncation after cleanup. Returns removed count, remainingRecords and nextSequence.")]
    public Task<ToolResponse<TracepointResultsClearResult>> TracepointResultsClear(
        [Description("Optional exact breakpoint name. Mutually exclusive with all/groupName/documentPath.")] string? name = null,
        [Description("Delete all retained messages in this VS session.")] bool all = false,
        [Description(SessionSelectorDescription)] string? session = null,
        CancellationToken cancellationToken = default,
        [Description("Delete messages from this group; empty string selects ungrouped tracepoints.")] string? groupName = null,
        [Description("Delete messages from this source file, optionally narrowed by line.")] string? documentPath = null,
        [Description("Optional 1-based source line; requires documentPath.")] int? line = null)
    {
        if (InvalidTracepointScope(name, groupName, documentPath, line, all, true))
            return Task.FromResult(FailWithCode<TracepointResultsClearResult>("Select exactly one of name, groupName, documentPath (with optional positive line), or all=true.", ToolErrorCodes.InvalidRequest));
        var request = new TracepointResultsClearRequest(name, all, groupName?.Trim(), documentPath, line);
        return WithSessionSelector(session, id => DispatchValueAsync(id, null, null,
            (connection, ct) => connection.TracepointResultsClearAsync(request, ct), cancellationToken));
    }
}
