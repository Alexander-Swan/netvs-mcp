using NetVsMcp.Contracts;
using ModelContextProtocol.Server;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using NetVsMcp.Contracts.Debugging;
using NetVsMcp.Contracts.Interfaces;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Sessions;
using NetVsMcp.Contracts.Testing;
using NetVsMcp.Contracts.Tools;
using NetVsMcp.Contracts.Projects;

namespace NetVsMcp.Broker.Services;

internal sealed partial class BrokerToolService
{
    private const int DefaultCallStackFrameLimit = 2;
    private const string SnapshotIncludeDescription = "Sections: callStack, locals, watch, breakpoints, threads, parallelStacks, parallelWatch, modules. Omit for callStack only; [] returns state only. Locals require 'locals'; watchExpressions require 'watch'.";
    private const string InspectionFrameDescription = "Optional 1-based frameIndex from debug_get_callstack. Omit for the selected frame; with threadId, omission selects frame 1 on that thread. Inspection preserves the selected thread and frame.";
    private const string InspectionContextDescription = "Include the observed stopId, generation, processId, threadId, frame index/depth, function and source location in the result's context. Requires an updated VSIX; omitted by default.";
    // TODO: Negotiate per-session frame-inspection capabilities during registration instead
    // of discovering older VSIX versions through a missing RPC method at call time.
    private const string ThreadInspectionUnsupportedMessage = "This Visual Studio extension does not support thread-specific inspection yet. Omit threadId to inspect the current thread, or update the extension.";
    private const string StopGuardUnsupportedMessage = "Guarded debugger inspection requires an updated Visual Studio extension. Update the VSIX; the guard was not bypassed.";
    private static Task<DebugFrameInspectionResult> InspectDebugFrameAsync(IVisualStudioSessionRpc connection,
        DebugFrameInspectionRequest request, CancellationToken cancellationToken) =>
        request.ExpectedStopId is not null || request.ExpectedGeneration.HasValue
            ? connection.DebugInspectStoppedFrameAsync(request, cancellationToken)
            : request.ThreadId.HasValue ? connection.DebugInspectThreadFrameAsync(request, cancellationToken)
            : connection.DebugInspectFrameAsync(request, cancellationToken);

    private const string StackFrameUnsupportedMessage = "This Visual Studio extension does not support frame-specific operations yet. Omit stackFrame to use the current frame, or update the extension.";

    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "debug_status", Title = "Debug Status", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Returns the current debugger state with a coherent eventCursor when supported, and breakReason when paused (breakpoint, stepCompleted, exception, manualPause, unknown, or other), including broker-defined dbgModalBlock with dialogs when VS is waiting on a modal window. Modal detection runs outside the VS UI thread, including when a dialog appears after debug_continue returned. underlyingMode preserves the last known native mode and underlyingModeIsStale indicates a cached reading. Respond to an appropriate enabled button with dialog_respond, then call debug_status again. If an earlier command returned an operationId, pass it to retrieve that original command's running/completed/failed outcome in operation without repeating the command. Without operationId, includes the latest retained operation for the selected session. Completed outcomes are retained for 10 minutes. Canceling a status check does not cancel a retained command. Compact output. Returns debugger state directly, preserving mode, breakReason, outcome, pause identity and event cursor. Modal/pending outcomes remain explicit.")]
    public Task<ToolResponse<DebuggerStateInfo>> DebugStatus(
        [Description(DialogSessionDescription)] string? sessionId = null,
        [Description(DialogSolutionNameDescription)] string? solutionName = null,
        [Description(DialogSolutionPathDescription)] string? solutionPath = null,
        [Description("Optional exact operationId from an earlier modal-blocked command's state.operation.operationId or metadata.operationId. Retrieves that original command's outcome without executing it again. If routing is omitted, the ID selects its original VS session; explicit routing must match. Omit to inspect current state and the latest retained operation for the selected session.")] string? operationId = null,
        CancellationToken cancellationToken = default) =>
        ReadDebuggerStatus(sessionId, solutionName, solutionPath, operationId, cancellationToken);

    private async Task<ToolResponse<DebuggerStateInfo>> ReadDebuggerStatus(string? sessionId, string? solutionName,
        string? solutionPath, string? operationId, CancellationToken cancellationToken,
        [CallerMemberName] string toolName = "")
    {
        if (operationId is not null && StringGuard.IsNullOrWhiteSpace(operationId))
            return FailWithCode<DebuggerStateInfo>("operationId must be a non-empty ID when supplied.", ToolErrorCodes.InvalidRequest);
        var target = CreateTarget(sessionId, solutionName, solutionPath);
        var watch = Stopwatch.StartNew();
        var response = await _runtime.DialogOperations.GetDebugStatusAsync(target, operationId, cancellationToken);
        AuditToolResult(toolName, target, response.Success, response.Value?.SessionId, response.Message,
            requestPayload: new { target, operationId }, responsePayload: response, duration: watch.Elapsed);
        return response;
    }
    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "debug_hot_reload_apply", Title = "Debug Hot Reload Apply", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Requests pending code changes via Hot Reload (Debug.ApplyCodeChanges) in a routed Visual Studio session. Requires an active debug session. Success means the command returned without throwing and no compile errors were reported; it does not verify runtime behavior. If paused, step or continue to a fresh stop before checking updated values. Compact output. Returns true on success; failures are MCP errors retaining compilation/initialization evidence.")]
    public Task<ToolResponse<HotReloadApplyResult>> DebugHotReloadApply(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            static (connection, ct) => connection.DebugHotReloadApplyAsync(ct),
            cancellationToken);
    }
    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "debug_get_mode", Title = "Debug Get Mode", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Returns the debugger mode, retaining dbgModalBlock details and dialogs when VS has a modal window. Respond with dialog_respond and check debug_status afterward. Use debug_status(operationId: ...) to retrieve the outcome of a specific modal-blocked command. Compact output. Returns the mode string directly; modal blocks retain an object with dialogs and underlying mode.")]
    public Task<ToolResponse<DebuggerStateInfo>> DebugGetMode(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        return ReadDebuggerStatus(sessionId, solutionName, solutionPath, null, cancellationToken);
    }
    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "debug_start", Title = "Debug Start", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Launches the configured startup project under the Visual Studio debugger (F5) and waits up to ten seconds for a new debugger notification. Updated VSIX versions return outcome, generation, stopId, and executionSequence. running means launch was observed, not that a breakpoint was reached; use debug_wait_for_break. timedOut does not cancel the launch. Older VSIX versions omit the new fields. Compact output. Returns debugger state directly, preserving mode, breakReason, outcome, pause identity and event cursor. Modal/pending outcomes remain explicit.")]
    public Task<ToolResponse<DebuggerStateInfo>> DebugStart(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            static (connection, ct) => connection.DebugStartAsync(ct),
            cancellationToken);
    }
    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "debug_stop", Title = "Debug Stop", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Stops an active debug session in a routed Visual Studio session. Call debug_status first; this tool is expected to fail when the debugger is already in design mode. After stopping, call debug_status again because Visual Studio can report the pre-stop mode in the immediate debug_stop response. Compact output. Returns debugger state directly, preserving mode, breakReason, outcome, pause identity and event cursor. Modal/pending outcomes remain explicit.")]
    public Task<ToolResponse<DebuggerStateInfo>> DebugStop(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            static (connection, ct) => connection.DebugStopAsync(ct),
            cancellationToken);
    }
    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "debug_continue", Title = "Debug Continue", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Continues debugging in a routed Visual Studio session. An updated VSIX invalidates the old stopId before resuming and waits up to ten seconds for a new notification. Inspect outcome: running, stopped, exited, or timedOut. Use debug_wait_for_break for the next pause. A timed-out or canceled wait does not undo the command. Compact output. Returns debugger state directly, preserving mode, breakReason, outcome, pause identity and event cursor. Modal/pending outcomes remain explicit.")]
    public Task<ToolResponse<DebuggerStateInfo>> DebugContinue(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            static (connection, ct) => connection.DebugContinueAsync(ct),
            cancellationToken);
    }
    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "debug_break", Title = "Debug Break", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Pauses a running application under the Visual Studio debugger (Break All) so its call stack, locals, and watches can be inspected. Compact output. Returns debugger state directly, preserving mode, breakReason, outcome, pause identity and event cursor. Modal/pending outcomes remain explicit.")]
    public Task<ToolResponse<DebuggerStateInfo>> DebugBreak(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            static (connection, ct) => connection.DebugBreakAsync(ct),
            cancellationToken);
    }
    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "debug_step", Title = "Debug Step", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Steps the paused debugger in a routed Visual Studio session. An updated VSIX waits up to ten seconds for a new pause or session end, rather than returning the old break state. outcome=stopped carries a new stopId; exited means debugging ended; timedOut preserves the observed mode and does not cancel execution. Refresh debug_status or use debug_wait_for_break before inspection after a timeout. Compact output. Returns debugger state directly, preserving mode, breakReason, outcome, pause identity and event cursor. Modal/pending outcomes remain explicit.")]
    public Task<ToolResponse<DebuggerStateInfo>> DebugStep(
        DebugStepKind stepKind = DebugStepKind.Over,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(typeof(DebugStepKind), stepKind))
        {
            return Task.FromResult(ToolResponse<DebuggerStateInfo>.Fail("Debug step kind is invalid."));
        }

        var request = new DebugStepRequest
        {
            StepKind = stepKind
        };

        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.DebugStepAsync(request, ct),
            cancellationToken);
    }
    private const string BreakpointActionMetadataWarning =
        "'dependsOnBreakpointName' is stored as informational metadata only. Visual Studio's EnvDTE automation API " +
        "does not expose breakpoint dependencies, so this breakpoint will not actually wait for another breakpoint " +
        "to be hit first. 'actionMessage' + 'continueAfterAction' are real: when this breakpoint is hit, the broker's " +
        "VSIX extension logs the (expression-interpolated, e.g. \"value={x}\") message to the Debug output pane and, " +
        "if requested, resumes execution automatically instead of breaking.";
    private static bool HasUnsupportedBreakpointActionMetadata(BreakpointSetRequest request) =>
        !StringGuard.IsNullOrWhiteSpace(request.DependsOnBreakpointName);
    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "breakpoint_set", Title = "Breakpoint Set", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Sets a source breakpoint, conditional breakpoint, hit-count breakpoint, or tracepoint in Visual Studio. Use actionMessage with continueAfterAction=true to log without stopping, then tracepoint_data to read collected messages with sequence and collection status. dependsOnBreakpointName configures Visual Studio's native prerequisite relationship; requires a unique exact prerequisite name. A created breakpoint can remain unbound; inspect breakpoint_diagnostics when binding matters. Compact output: the exact breakpoint name string used by follow-up operations.")]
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
        [Description("Informational metadata only. Does not make this breakpoint wait for another breakpoint.")]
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

        if (response.Success && HasUnsupportedBreakpointActionMetadata(request))
        {
            return response with { Message = BreakpointActionMetadataWarning };
        }

        return response;
    }
    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "breakpoint_list", Title = "Breakpoint List", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Lists breakpoints from a routed Visual Studio session. Compact output. Returns exact breakpoint names and configured settings including tracepoint messages/continuation. Default enabled/Break flags and repeated source coordinates are omitted.")]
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

    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "tracepoint_set", Title = "Tracepoint Set", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Creates a continuing source tracepoint. Messages interpolate {expression} debugger values. Without filePath, query retained hits with tracepoint_data. With an absolute filePath, append JSONL hits directly to that file instead of retaining them in memory; concurrent readers may tail the file. Parent directory must exist. Writers drain and flush when debugging ends. Compact output: exact breakpoint name.")]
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
    [Description("Removes one exact continuing tracepoint or all continuing tracepoints in a group. Supply exactly one of name/groupName. Stopping breakpoints are preserved. Optional filePath appends a snapshot of selected memory-backed points' retained data to JSONL before removal; failure prevents removal. Already file-backed points are only removed and their files remain unchanged. A fully file-backed selection ignores filePath. Dumping preserves retained data and reports throughSequence; hits completed after the snapshot remain only in retained data. Compact output: matched/removed counts and optional dump path/count/cursor.")]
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
    [Description("Reads retained in-memory source-tracepoint messages without pausing. File-backed hits are only in their JSONL files; collectionError also reports file failures and dropped hits. Select groupName, documentPath (optional line), or exact breakpoint name; omit for the session. Records preserve name/group/location, process/thread and evaluation errors after breakpoint removal. Returns sequence cursors, hasMore, truncation, collectionStatus and retainedRecords/matchingRecords. Pass nextSequence as afterSequence; reads do not consume records. Empty results do not prove no hits. Clear the investigation's results with tracepoint_data_clear when finished unless preservation is requested; all=true is only for intended session-wide cleanup. No additional count/message-length limit. Compact output: records and collection metadata; false flags omitted.")]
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
    [Description("Deletes stored tracepoint messages, leaving tracepoints and collection active. Select one groupName, documentPath (optionally line), exact name, or all=true for the routed session. Works on retained results after breakpoint removal. Session sequence numbers never reset. Older cursors conservatively report truncation after cleanup. Compact output: removed count, remainingRecords and nextSequence.")]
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

    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "breakpoint_group_list", Title = "Breakpoint Group List", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Lists breakpoint groups from a routed Visual Studio session. Compact output. Returns groups as object keys with breakpoint arrays; the empty-string key holds ungrouped entries. Set groupName to select one group.")]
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
    [Description("Removes breakpoints in a routed Visual Studio session. Compact output. Returns true if at least one breakpoint was removed; false if none matched.")]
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
    [Description("Enables or disables breakpoints in a routed Visual Studio session. Pass continueExecution when disabling to resume the debugger afterward; such calls retain observed execution state. Compact output. Returns true when updated or false when unmatched. Resume requests return updated and resumeOutcome; pending or modal results retain recovery evidence.")]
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
    [Description("Enables or disables all breakpoints in a group through a routed Visual Studio session. Pass continueExecution when disabling to resume the debugger afterward; such calls retain observed execution state. Compact output. Returns matched/updated counts, with execution state when applicable.")]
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
            cancellationToken, unsupportedByVsixMessage: "Breakpoint group mutations require an updated VSIX to validate ownership inside the IDE. No location-based fallback was attempted.");
    }
    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "breakpoint_group_remove", Title = "Breakpoint Group Remove", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Removes all breakpoints in a group through a routed Visual Studio session. Compact output. Returns the number removed directly.")]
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
            cancellationToken, unsupportedByVsixMessage: "Breakpoint group mutations require an updated VSIX to validate ownership inside the IDE. No location-based fallback was attempted.");
    }
    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "debug_get_callstack", Title = "Debug Get Callstack", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Lists the paused debugger's call stack and caller frames. maxFrames defaults to 2; hasMore signals omitted frames. Updated VSIX versions return a 1-based index and isCurrent. Use a returned index with debug_get_locals or debug_evaluate to inspect a caller without changing selection, or debug_select_frame to change selection. Optional threadId targets that debugger thread. expectedStopId/expectedGeneration reject a changed pause atomically; guards require an updated VSIX and never fall back. Compact output. Returns ordered frames with function/location and explicit 1-based index when available. hasMore appears when true.")]
    public Task<ToolResponse<CallStackResult>> DebugGetCallstack(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        [Description("Maximum number of call-stack frames to return. Defaults to 2.")]
        int maxFrames = DefaultCallStackFrameLimit,
        CancellationToken cancellationToken = default,
        string? expectedStopId = null, long? expectedGeneration = null, int? threadId = null)
    {
        if (expectedStopId is not null && StringGuard.IsNullOrWhiteSpace(expectedStopId) || expectedGeneration is < 0 || threadId is <= 0)
            return Task.FromResult(FailWithCode<CallStackResult>("Supply a nonempty expectedStopId, nonnegative generation, and positive threadId when specified.", ToolErrorCodes.InvalidRequest));
        if (!IsValidMaxFrames(maxFrames))
        {
            return Task.FromResult(ToolResponse<CallStackResult>.Fail("maxFrames must be greater than zero when specified."));
        }

        var request = new CallStackRequest { MaxFrames = maxFrames };
        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            async (connection, ct) => expectedStopId is null && expectedGeneration is null && threadId is null
                ? await GetCallStackAsync(connection, request, ct)
                : (await InspectDebugFrameAsync(connection, new DebugFrameInspectionRequest
                { CallStack = request, ThreadId = threadId, StackFrame = threadId.HasValue ? 1 : 0,
                    ExpectedStopId = expectedStopId, ExpectedGeneration = expectedGeneration }, ct)).CallStack
                    ?? throw new InvalidOperationException("Frame inspection did not return a call stack."),
            cancellationToken, unsupportedByVsixMessage: expectedStopId is not null || expectedGeneration.HasValue ? StopGuardUnsupportedMessage : threadId.HasValue ? ThreadInspectionUnsupportedMessage : null);
    }
    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "debug_select_frame", Title = "Select Debugger Stack Frame", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Selects a 1-based frameIndex from the current thread's debug_get_callstack result. Requires a paused debugger. Changes the inspection context for subsequent debug_get_locals, debug_evaluate, and watch queries without resuming execution or moving the instruction pointer. Refresh the call stack after stepping, continuing, or switching threads because frame indices may change. Requires an updated VSIX. Compact output. Returns only the selected frame with index/function/location; no repeated state.")]
    public Task<ToolResponse<DebugSelectFrameResult>> DebugSelectFrame(
        [Description("1-based frameIndex from the current thread's latest call stack.")] int frameIndex,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (frameIndex < 1)
            return Task.FromResult(ToolResponse<DebugSelectFrameResult>.Fail("frameIndex must be 1 or greater."));
        return DispatchValueAsync(sessionId, solutionName, solutionPath,
            (connection, ct) => connection.DebugSelectFrameAsync(new DebugSelectFrameRequest { FrameIndex = frameIndex }, ct), cancellationToken,
            unsupportedByVsixMessage: "Stack-frame selection is not available in this Visual Studio extension yet. Continue inspecting the current frame, or update the extension to select another frame.");
    }

    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "debug_get_locals", Title = "Debug Get Locals", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Returns locals from a routed Visual Studio session. Omit both threadId and stackFrame to use the currently selected frame. Optional stackFrame is a 1-based index from the current thread's call stack; inspection uses that frame without changing the original selection. Requires a paused debugger when stackFrame is specified. Optional threadId targets another debugger thread without changing thread or frame selection; requires a paused debugger and an updated VSIX. With threadId, stackFrame indexes that thread and defaults to 1. Compact output. Values are expression-keyed objects of debugger-formatted strings; objects use $preview and failed evaluations use $error. Duplicate or unnamed expressions retain arrays. Returns the locals map or array directly on successful inspection.")]
    public Task<ToolResponse<LocalsResult>> DebugGetLocals(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        [Description("Optional 1-based call-stack frame index. Omit to inspect the current frame.")]
        int? stackFrame = null,
        [Description("Optional debugger thread ID from debug_get_threads. Requires break mode. Defaults stackFrame to 1 on this thread; leaves the selected thread and frame unchanged.")]
        int? threadId = null,
        CancellationToken cancellationToken = default,
        [Description("Optional opaque stopId from debug_status/debug_snapshot. Rejects stale context before inspection; requires an updated VSIX.")]
        string? expectedStopId = null,
        [Description("Optional generation from debug_status/debug_snapshot. Rejects context from a previous debugging session.")]
        long? expectedGeneration = null)
    {
        if (expectedStopId is not null && StringGuard.IsNullOrWhiteSpace(expectedStopId))
            return Task.FromResult(ToolResponse<LocalsResult>.Fail("expectedStopId must be non-empty."));
        if (expectedGeneration is < 0)
            return Task.FromResult(ToolResponse<LocalsResult>.Fail("expectedGeneration must be zero or greater."));
        if (stackFrame is <= 0)
            return Task.FromResult(ToolResponse<LocalsResult>.Fail("stackFrame must be 1 or greater."));
        if (threadId is <= 0)
            return Task.FromResult(ToolResponse<LocalsResult>.Fail("threadId must be 1 or greater."));
        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            async (connection, ct) => stackFrame is null && threadId is null && expectedStopId is null && expectedGeneration is null
                ? await connection.DebugGetLocalsAsync(ct)
                : (await InspectDebugFrameAsync(connection, new DebugFrameInspectionRequest { ThreadId = threadId, StackFrame = stackFrame ?? (threadId.HasValue ? 1 : 0), ExpectedStopId = expectedStopId, ExpectedGeneration = expectedGeneration, IncludeLocals = true }, ct)).Locals
                    ?? throw new InvalidOperationException("Frame inspection did not return locals."),
            cancellationToken,
            unsupportedByVsixMessage: expectedStopId is not null || expectedGeneration.HasValue ? StopGuardUnsupportedMessage : threadId.HasValue ? ThreadInspectionUnsupportedMessage : stackFrame.HasValue ? StackFrameUnsupportedMessage : null);
    }
    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "debug_evaluate", Title = "Debug Evaluate", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Evaluates an expression in a routed Visual Studio session. Omit both threadId and stackFrame for the current frame. Optional stackFrame is a 1-based index from the current thread's call stack; the original frame selection remains unchanged. Optional threadId targets another debugger thread without changing thread or frame selection; requires a paused debugger and an updated VSIX. With threadId, stackFrame indexes that thread and defaults to 1. Compact output. Values are expression-keyed objects of debugger-formatted strings; objects use $preview and failed evaluations use $error. Duplicate or unnamed expressions retain arrays. Inspection state/context and different observations remain explicit.")]
    public Task<ToolResponse<EvaluateExpressionResult>> DebugEvaluate(
        string expression,
        int timeoutMilliseconds = 5000,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        [Description(InspectionFrameDescription)]
        int? stackFrame = null,
        [Description("Optional debugger thread ID from debug_get_threads. Requires break mode. Defaults stackFrame to 1 on this thread; leaves the selected thread and frame unchanged.")]
        int? threadId = null,
        CancellationToken cancellationToken = default,
        [Description("Optional opaque stopId from debug_status/debug_snapshot. Rejects stale context before inspection; requires an updated VSIX.")]
        string? expectedStopId = null,
        [Description("Optional generation from debug_status/debug_snapshot. Rejects context from a previous debugging session.")]
        long? expectedGeneration = null, bool includeContext = false)
    {
        if (StringGuard.IsNullOrWhiteSpace(expression))
        {
            return Task.FromResult(ToolResponse<EvaluateExpressionResult>.Fail("Expression is required."));
        }

        if (timeoutMilliseconds < 1)
        {
            return Task.FromResult(ToolResponse<EvaluateExpressionResult>.Fail("Timeout milliseconds must be greater than zero."));
        }

        if (expectedStopId is not null && StringGuard.IsNullOrWhiteSpace(expectedStopId))
            return Task.FromResult(ToolResponse<EvaluateExpressionResult>.Fail("expectedStopId must be non-empty."));
        if (expectedGeneration is < 0)
            return Task.FromResult(ToolResponse<EvaluateExpressionResult>.Fail("expectedGeneration must be zero or greater."));
        if (stackFrame is <= 0)
            return Task.FromResult(ToolResponse<EvaluateExpressionResult>.Fail("stackFrame must be 1 or greater."));
        if (threadId is <= 0)
            return Task.FromResult(ToolResponse<EvaluateExpressionResult>.Fail("threadId must be 1 or greater."));
        var request = new EvaluateExpressionRequest
        {
            Expression = expression.Trim(),
            TimeoutMilliseconds = timeoutMilliseconds
        };

        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            async (connection, ct) => stackFrame is null && threadId is null && expectedStopId is null && expectedGeneration is null
                ? await connection.DebugEvaluateAsync(request, ct)
                : (await InspectDebugFrameAsync(connection, new DebugFrameInspectionRequest
                {
                    ThreadId = threadId, StackFrame = stackFrame ?? (threadId.HasValue ? 1 : 0), ExpectedStopId = expectedStopId, ExpectedGeneration = expectedGeneration, Expressions = [request.Expression], TimeoutMilliseconds = timeoutMilliseconds
                }, ct)).Results.Single(),
            cancellationToken,
            unsupportedByVsixMessage: expectedStopId is not null || expectedGeneration.HasValue ? StopGuardUnsupportedMessage : threadId.HasValue ? ThreadInspectionUnsupportedMessage : stackFrame.HasValue ? StackFrameUnsupportedMessage : includeContext ? "Inspection context requires an updated VSIX; no legacy fallback was attempted." : null, includeContext: includeContext);
    }
    private Task<ToolResponse<T>> DispatchDebugValueAsync<T>(string? sessionId, string? solutionName, string? solutionPath,
        Func<IVisualStudioSessionRpc, VsSessionInfo, CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken, [CallerMemberName] string toolName = "", string? unsupportedByVsixMessage = null, bool includeContext = false)
    {
        var target = CreateTarget(sessionId, solutionName, solutionPath);
        var route = _runtime.Sessions.Resolve(target);
        if (!route.Success || route.Session is null)
        {
            var response = new ToolResponse<T>(false, default, route.Message, CreateRouteFailureMetadata(route));
            AuditToolResult(toolName, target, false, null, response.Message, responsePayload: response);
            return Task.FromResult(response);
        }
        var session = route.Session;
        return DispatchValueAsync(session.SessionId, null, null,
            (connection, ct) => operation(connection, session, ct), cancellationToken, toolName: toolName, unsupportedByVsixMessage: unsupportedByVsixMessage, includeContext: includeContext);
    }

    private async Task<DebuggerStateInfo> SettleDebuggerStateAsync(
        IVisualStudioSessionRpc connection,
        VsSessionInfo session,
        bool continueExecution,
        int settleTimeoutMilliseconds,
        CancellationToken cancellationToken)
    {
        var eventCursor = _runtime.DialogOperations.CaptureEventCursor(session);
        var state = await _runtime.DialogOperations.ReadDebugStateAsync(session, connection, cancellationToken);

        if (!continueExecution || state.Mode != "dbgBreakMode")
        {
            return state;
        }

        state = await connection.DebugContinueAsync(cancellationToken);
        _runtime.DialogOperations.RememberState(session, state);

        var stopwatch = Stopwatch.StartNew();
        while ((state.Mode == "dbgRunMode" || state.Outcome == "pending") && stopwatch.ElapsedMilliseconds < settleTimeoutMilliseconds)
        {
            state = await _runtime.DialogOperations.WaitForDebugStateAsync(session, connection, state, eventCursor, cancellationToken);
        }

        return state;
    }
    private static readonly string[] DebugSnapshotKnownIncludeKeys =
    [
        "callStack",
        "locals",
        "breakpoints",
        "watch",
        "threads",
        "parallelStacks",
        "parallelWatch",
        "modules"
    ];
    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "debug_snapshot", Title = "Debug Snapshot", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Reads debugger state and requested inspection sections, optionally after one execution action. Timeouts do not undo the action. Use state.eventCursor with vs_events when available. callStack.hasMore signals omitted frames. Modules report symbol status once paused. For dbgModalBlock, use dialog_respond, then check debug_status with any operationId. Never replay the action to recover its result. Compact output.")]
    public Task<ToolResponse<DebugSnapshotResult>> DebugSnapshot(
        [Description("Optional execution action: stepInto, stepOver, stepOut, continue, or break. Omit for read-only inspection.")]
        DebugAdvanceAction? action = null,
        [Description(SnapshotIncludeDescription)]
        string[]? include = null,
        [Description("Nonnegative wait in milliseconds for debugger state to settle after action. Defaults to 300. Zero skips waiting.")]
        int settleTimeoutMilliseconds = 300,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        [Description("Optional one-shot expressions to evaluate when include contains 'watch'. When omitted, 'watch' evaluates the session's configured watch list.")]
        string[]? watchExpressions = null,
        [Description("Maximum number of call-stack frames when include contains 'callStack' or is omitted. Defaults to 2. An empty include array does not fetch the call stack.")]
        int maxFrames = DefaultCallStackFrameLimit,
        [Description(InspectionFrameDescription)]
        int? stackFrame = null,
        [Description("Optional debugger thread ID from debug_get_threads. Requires break mode. Defaults stackFrame to 1 on this thread; leaves the selected thread and frame unchanged.")]
        int? threadId = null,
        [Description("Options for include: ['modules']: optional processId, case-insensitive name/path substring, and includeSymbolLoadInformation. Omit to list all Concord modules without search diagnostics. Ignored unless modules is included; requires an updated VSIX.")]
        ModuleListRequest? moduleOptions = null,
        CancellationToken cancellationToken = default,
        [Description("Optional opaque stopId from debug_status/debug_snapshot. Rejects stale context before inspection; requires an updated VSIX.")]
        string? expectedStopId = null,
        [Description("Optional generation from debug_status/debug_snapshot. Rejects context from a previous debugging session.")]
        long? expectedGeneration = null,
        [Description(InspectionContextDescription)] bool includeContext = false)
    {
        if (expectedStopId is not null && StringGuard.IsNullOrWhiteSpace(expectedStopId))
            return Task.FromResult(ToolResponse<DebugSnapshotResult>.Fail("expectedStopId must be non-empty."));
        if (expectedGeneration is < 0)
            return Task.FromResult(ToolResponse<DebugSnapshotResult>.Fail("expectedGeneration must be zero or greater."));
        if (stackFrame is <= 0)
            return Task.FromResult(ToolResponse<DebugSnapshotResult>.Fail("stackFrame must be 1 or greater."));
        if (threadId is <= 0)
            return Task.FromResult(ToolResponse<DebugSnapshotResult>.Fail("threadId must be 1 or greater."));
        if (settleTimeoutMilliseconds < 0)
        {
            return Task.FromResult(ToolResponse<DebugSnapshotResult>.Fail("settleTimeoutMilliseconds must be zero or greater."));
        }

        if (!IsValidMaxFrames(maxFrames))
        {
            return Task.FromResult(ToolResponse<DebugSnapshotResult>.Fail("maxFrames must be greater than zero when specified."));
        }

        var (includeKeys, unrecognizedInclude) = ParseDebugSnapshotInclude(include);
        if (includeKeys.Contains("modules") && moduleOptions?.ProcessId is <= 0)
            return Task.FromResult(FailWithCode<DebugSnapshotResult>("moduleOptions.processId must be positive.", ToolErrorCodes.InvalidRequest));
        var watchRequest = CreateWatchListRequest(watchExpressions);
        var callStackRequest = new CallStackRequest { MaxFrames = maxFrames };

        return DispatchDebugValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            async (connection, session, ct) =>
            {
                var eventCursor = _runtime.DialogOperations.CaptureEventCursor(session);
                DebuggerStateInfo state;

                if (action is null)
                {
                    state = await _runtime.DialogOperations.ReadDebugStateAsync(session, connection, ct);
                }
                else
                {
                    if (expectedStopId is not null || expectedGeneration.HasValue)
                        await InspectDebugFrameAsync(connection, new DebugFrameInspectionRequest
                        {
                            ThreadId = threadId, StackFrame = stackFrame ?? (threadId.HasValue ? 1 : 0),
                            ExpectedStopId = expectedStopId, ExpectedGeneration = expectedGeneration
                        }, ct);
                    state = action.Value switch
                    {
                        DebugAdvanceAction.StepInto => await connection.DebugStepAsync(new DebugStepRequest { StepKind = DebugStepKind.Into }, ct),
                        DebugAdvanceAction.StepOver => await connection.DebugStepAsync(new DebugStepRequest { StepKind = DebugStepKind.Over }, ct),
                        DebugAdvanceAction.StepOut => await connection.DebugStepAsync(new DebugStepRequest { StepKind = DebugStepKind.Out }, ct),
                        DebugAdvanceAction.Continue => await connection.DebugContinueAsync(ct),
                        DebugAdvanceAction.Break => await connection.DebugBreakAsync(ct),
                        _ => await _runtime.DialogOperations.ReadDebugStateAsync(session, connection, ct)
                    };

                    _runtime.DialogOperations.RememberState(session, state);
                    var stopwatch = Stopwatch.StartNew();
                    while ((state.Mode == "dbgRunMode" || state.Outcome == "pending") && stopwatch.ElapsedMilliseconds < settleTimeoutMilliseconds)
                    {
                        state = await _runtime.DialogOperations.WaitForDebugStateAsync(session, connection, state, eventCursor, ct);
                    }
                    if (settleTimeoutMilliseconds > 0 && (state.Mode == "dbgRunMode" || state.Outcome == "pending"))
                        state = state with { Outcome = "timedOut" };
                }

                var timedOut = state.Outcome == "timedOut";
                if (action is not null && state.Mode != "dbgModalBlock")
                {
                    // Reconcile only after execution; never repeat the action to obtain a cursor.
                    state = await _runtime.DialogOperations.ReadDebugStateAsync(session, connection, ct, fallbackState: state);
                    if (timedOut) state = state with { Outcome = "timedOut" };
                }
                return await CollectDebugSnapshotAsync(connection, state, includeKeys, callStackRequest, watchRequest, unrecognizedInclude, ct, timedOut: timedOut, stackFrame: stackFrame, threadId: threadId, moduleOptions: moduleOptions, expectedStopId: action is null ? expectedStopId : null, expectedGeneration: action is null ? expectedGeneration : null);
            },
            cancellationToken,
            unsupportedByVsixMessage: expectedStopId is not null || expectedGeneration.HasValue ? StopGuardUnsupportedMessage : threadId.HasValue ? ThreadInspectionUnsupportedMessage : stackFrame.HasValue ? StackFrameUnsupportedMessage : includeContext ? "Inspection context requires an updated VSIX; no legacy fallback was attempted." : null, includeContext: includeContext);
    }
    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "debug_wait_for_break", Title = "Debug Wait For Break", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Uses session events to wait for a breakpoint, exception, step completion, or other debugger stop and requested frame readiness; does not start, continue, or step execution. Start/continue first unless already paused. Sections: callStack, locals, watch, breakpoints, threads, parallelStacks, parallelWatch, modules. Omitted include fetches callStack only, up to maxFrames (default 2); callStack.hasMore signals omitted frames. [] returns state only. Locals require explicit inclusion; use watch with watchExpressions for targeted values. Frame indexes are 1-based; an explicit thread defaults to its frame 1. Inspection preserves selection. A readiness timeout preserves paused state with inspectionStatus/inspectionMessage and unavailable sections; it does not resume or cancel execution. Caller pause guards are never refreshed. Output omits identical child states and uses solution-relative frame paths; includeContext=true adds identity. dbgModalBlock returns dialogs without inspection: use dialog_respond, then debug_status. Modules expose symbol status once paused and use process/session scope. Compact output. Returns state and requested sections. Named expressions are objects, modules are grouped by process and identical child states are inherited. Frame indexes remain explicit. No compact parameter.")]
    public Task<ToolResponse<DebugSnapshotResult>> DebugWaitForBreak(
        [Description("Maximum time in seconds to wait for a stop and requested frame readiness. A timeout preserves current debugger state and reports unavailable inspection explicitly.")]
        int timeoutSeconds = 30,
        [Description(SnapshotIncludeDescription)]
        string[]? include = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        [Description("Optional one-shot expressions to evaluate when include contains 'watch'. When omitted, 'watch' evaluates the session's configured watch list.")]
        string[]? watchExpressions = null,
        [Description("Maximum number of call-stack frames when include contains 'callStack' or is omitted. Defaults to 2. An empty include array does not fetch the call stack.")]
        int maxFrames = DefaultCallStackFrameLimit,
        [Description(InspectionFrameDescription)]
        int? stackFrame = null,
        [Description("Optional debugger thread ID from debug_get_threads. Requires break mode. Defaults stackFrame to 1 on this thread; leaves the selected thread and frame unchanged.")]
        int? threadId = null,
        [Description("Options for include: ['modules']: optional processId, case-insensitive name/path substring, and includeSymbolLoadInformation. Omit to list all Concord modules without search diagnostics. Ignored unless modules is included; requires an updated VSIX.")]
        ModuleListRequest? moduleOptions = null,
        CancellationToken cancellationToken = default,
        [Description("Optional opaque stopId from debug_status/debug_snapshot. Rejects stale context before inspection; requires an updated VSIX.")]
        string? expectedStopId = null,
        [Description("Optional generation from debug_status/debug_snapshot. Rejects context from a previous debugging session.")]
        long? expectedGeneration = null,
        [Description(InspectionContextDescription)] bool includeContext = false)
    {
        if (expectedStopId is not null && StringGuard.IsNullOrWhiteSpace(expectedStopId))
            return Task.FromResult(ToolResponse<DebugSnapshotResult>.Fail("expectedStopId must be non-empty."));
        if (expectedGeneration is < 0)
            return Task.FromResult(ToolResponse<DebugSnapshotResult>.Fail("expectedGeneration must be zero or greater."));
        if (stackFrame is <= 0)
            return Task.FromResult(ToolResponse<DebugSnapshotResult>.Fail("stackFrame must be 1 or greater."));
        if (threadId is <= 0)
            return Task.FromResult(ToolResponse<DebugSnapshotResult>.Fail("threadId must be 1 or greater."));
        if (timeoutSeconds <= 0)
        {
            return Task.FromResult(ToolResponse<DebugSnapshotResult>.Fail("timeoutSeconds must be greater than zero."));
        }

        if (!IsValidMaxFrames(maxFrames))
        {
            return Task.FromResult(ToolResponse<DebugSnapshotResult>.Fail("maxFrames must be greater than zero when specified."));
        }

        var (includeKeys, unrecognizedInclude) = ParseDebugSnapshotInclude(include);
        if (includeKeys.Contains("modules") && moduleOptions?.ProcessId is <= 0)
            return Task.FromResult(FailWithCode<DebugSnapshotResult>("moduleOptions.processId must be positive.", ToolErrorCodes.InvalidRequest));
        var watchRequest = CreateWatchListRequest(watchExpressions);
        var callStackRequest = new CallStackRequest { MaxFrames = maxFrames };
        var timeoutMilliseconds = timeoutSeconds * 1000L;

        return DispatchDebugValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            async (connection, session, ct) =>
            {
                var eventCursor = _runtime.DialogOperations.CaptureEventCursor(session);
                var state = await _runtime.DialogOperations.ReadDebugStateAsync(session, connection, ct);

                var stopwatch = Stopwatch.StartNew();
                while (true)
                {
                    while ((state.Mode == "dbgRunMode" || state.Outcome == "pending") && stopwatch.ElapsedMilliseconds < timeoutMilliseconds)
                        state = await _runtime.DialogOperations.WaitForDebugStateAsync(session, connection, state, eventCursor, ct);

                    var timedOut = (state.Mode == "dbgRunMode" || state.Outcome == "pending") && stopwatch.ElapsedMilliseconds >= timeoutMilliseconds;
                    if (timedOut) state = state with { Outcome = "timedOut" };
                    try
                    {
                        return await CollectDebugSnapshotAsync(connection, state, includeKeys, callStackRequest, watchRequest, unrecognizedInclude, ct, timedOut, stackFrame, threadId, moduleOptions, expectedStopId, expectedGeneration);
                    }
                    catch (StreamJsonRpc.RemoteRpcException ex) when ((int?)ex.ErrorCode == VsRpcErrorCodes.InspectionUnavailable ||
                        ((int?)ex.ErrorCode == VsRpcErrorCodes.StaleDebuggerContext && expectedStopId is null && expectedGeneration is null))
                    {
                        var remaining = timeoutMilliseconds - stopwatch.ElapsedMilliseconds;
                        if (remaining <= 0)
                        {
                            state = await _runtime.DialogOperations.ReadDebugStateAsync(session, connection, ct);
                            return new DebugSnapshotResult(state, null, null, null, UnrecognizedInclude: unrecognizedInclude,
                                TimedOut: true, InspectionStatus: (int?)ex.ErrorCode == VsRpcErrorCodes.InspectionUnavailable ? "unavailable" : "contextChanged", InspectionMessage: ex.Message);
                        }
                        // A mode event can precede frame availability. Retry reads only, within the
                        // original deadline; never replay Continue/Step or substitute another thread.
                        await Task.Delay((int)Math.Min(50, remaining), ct);
                        state = await _runtime.DialogOperations.ReadDebugStateAsync(session, connection, ct);
                    }
                }
            },
            cancellationToken,
            unsupportedByVsixMessage: expectedStopId is not null || expectedGeneration.HasValue ? StopGuardUnsupportedMessage : threadId.HasValue ? ThreadInspectionUnsupportedMessage : stackFrame.HasValue ? StackFrameUnsupportedMessage : includeContext ? "Inspection context requires an updated VSIX; no legacy fallback was attempted." : null, includeContext: includeContext);
    }
    private static async Task<DebugSnapshotResult> CollectDebugSnapshotAsync(
        IVisualStudioSessionRpc connection,
        DebuggerStateInfo state,
        HashSet<string> includeKeys,
        CallStackRequest callStackRequest,
        WatchListRequest watchRequest,
        IReadOnlyCollection<string>? unrecognizedInclude,
        CancellationToken cancellationToken,
        bool timedOut = false,
        int? stackFrame = null,
        int? threadId = null,
        ModuleListRequest? moduleOptions = null,
        string? expectedStopId = null,
        long? expectedGeneration = null)
    {
        timedOut |= state.Outcome == "timedOut";
        if (state.Mode != "dbgBreakMode" || state.Outcome is "pending" or "timedOut" or "unknown")
        {
            if (expectedStopId is not null || expectedGeneration.HasValue)
                throw new InvalidOperationException("Stale debugger context: the expected pause is no longer available. Read debug_status before inspecting again.");
            return new DebugSnapshotResult(state, null, null, null, UnrecognizedInclude: unrecognizedInclude, TimedOut: timedOut);
        }

        if (includeKeys.Count == 0 && expectedStopId is null && !expectedGeneration.HasValue)
            return new DebugSnapshotResult(state, null, null, null, UnrecognizedInclude: unrecognizedInclude, TimedOut: timedOut);

        // Pin a snapshot to the observed pause, including untargeted inspection. Older VSIX
        // versions omit stop IDs and keep their existing behavior unless a guard was requested.
        expectedStopId ??= state.StopId;
        expectedGeneration ??= state.Generation;
        DebugFrameInspectionResult? frameInspection = null;
        if (expectedStopId is not null || expectedGeneration.HasValue ||
            ((stackFrame.HasValue || threadId.HasValue) && (includeKeys.Contains("locals") || includeKeys.Contains("watch") || (threadId.HasValue && includeKeys.Contains("callStack")))))
            frameInspection = await InspectDebugFrameAsync(connection, new DebugFrameInspectionRequest
            {
                ThreadId = threadId, StackFrame = stackFrame ?? (threadId.HasValue ? 1 : 0),
                ExpectedStopId = expectedStopId, ExpectedGeneration = expectedGeneration,
                CallStack = includeKeys.Contains("callStack") ? callStackRequest : null,
                IncludeLocals = includeKeys.Contains("locals"),
                Watch = includeKeys.Contains("watch") ? watchRequest : null
            }, cancellationToken);
        var locals = includeKeys.Contains("locals") ? frameInspection is not null ? frameInspection.Locals : await connection.DebugGetLocalsAsync(cancellationToken) : null;
        CallStackResult? callStack = null;
        if (includeKeys.Contains("callStack"))
            callStack = frameInspection?.CallStack is not null ? frameInspection.CallStack : threadId.HasValue
                ? frameInspection?.CallStack ?? throw new InvalidOperationException("Thread inspection did not return a call stack.")
                : await GetCallStackAsync(connection, callStackRequest, cancellationToken);
        var breakpoints = includeKeys.Contains("breakpoints") ? await connection.BreakpointListAsync(cancellationToken) : null;
        var watch = includeKeys.Contains("watch") ? frameInspection is not null ? frameInspection.Watch : await connection.WatchListAsync(watchRequest, cancellationToken) : null;
        var threads = includeKeys.Contains("threads") ? await connection.DebugGetThreadsAsync(cancellationToken) : null;
        var parallelStacks = includeKeys.Contains("parallelStacks") ? await connection.ParallelStacksAsync(cancellationToken) : null;
        var parallelWatch = includeKeys.Contains("parallelWatch") ? await connection.ParallelWatchAsync(cancellationToken) : null;

        ModuleListResult? modules = null;
        if (includeKeys.Contains("modules"))
        {
            try
            {
                modules = await connection.ModuleListAsync(moduleOptions ?? new ModuleListRequest(), cancellationToken);
            }
            catch (StreamJsonRpc.RemoteMethodNotFoundException)
            {
                modules = new ModuleListResult(false,
                    "This Visual Studio extension does not support module listing. Update the extension or omit modules from include.", []);
            }
        }

        var inspectedState = frameInspection?.State ?? state;
        // Keep the cursor only when the guarded inspection confirms the captured identity.
        if (inspectedState.Mode == state.Mode && inspectedState.StopId == state.StopId &&
            inspectedState.Generation == state.Generation && inspectedState.ExecutionSequence == state.ExecutionSequence)
            inspectedState = inspectedState with { EventCursor = state.EventCursor };
        return new DebugSnapshotResult(
            inspectedState,
            callStack,
            locals,
            breakpoints,
            watch,
            threads,
            parallelStacks,
            parallelWatch,
            unrecognizedInclude,
            timedOut,
            Modules: modules);
    }

    private static WatchListRequest CreateWatchListRequest(string[]? watchExpressions)
    {
        var expressions = watchExpressions?
            .Where(expression => !StringGuard.IsNullOrWhiteSpace(expression))
            .Select(expression => expression.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        return new WatchListRequest
        {
            Expressions = expressions is { Length: > 0 } ? expressions : null
        };
    }

    private static Task<CallStackResult> GetCallStackAsync(
        IVisualStudioSessionRpc connection,
        CallStackRequest request,
        CancellationToken cancellationToken)
    {
        return request.MaxFrames == DefaultCallStackFrameLimit
            ? connection.DebugGetCallstackAsync(cancellationToken)
            : connection.DebugGetCallstackWithOptionsAsync(request, cancellationToken);
    }

    private static bool IsValidMaxFrames(int maxFrames) => maxFrames > 0;

    private static (HashSet<string> Keys, IReadOnlyCollection<string>? Unrecognized) ParseDebugSnapshotInclude(string[]? include)
    {
        if (include is null)
        {
            return (new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "callStack" }, null);
        }

        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        List<string>? unrecognized = null;

        foreach (var entry in include)
        {
            if (entry is null)
            {
                continue;
            }

            var matched = Array.Find(
                DebugSnapshotKnownIncludeKeys,
                known => string.Equals(known, entry, StringComparison.OrdinalIgnoreCase));

            if (matched is not null)
            {
                keys.Add(matched);
            }
            else
            {
                (unrecognized ??= []).Add(entry);
            }
        }

        return (keys, unrecognized is { Count: > 0 } ? unrecognized : null);
    }
    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "debug_eval_many", Title = "Debug Eval Many", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Evaluates multiple debugger expressions in one pinned pause and frame; use this for a batch of targeted variable values instead of fetching all locals. Requires a paused debugger. stackFrame is a 1-based frameIndex; omit threadId/stackFrame for the selected frame, or supply threadId to default to its frame 1. Selection is preserved. Plain calls retain legacy compatibility; explicit selectors/guards require an updated VSIX and never fall back. Compact output. Values are expression-keyed objects of debugger-formatted strings; objects use $preview and failed evaluations use $error. Duplicate or unnamed expressions retain arrays. Returns results without debugger state on successful inspection.")]
    public Task<ToolResponse<DebugEvalManyResult>> DebugEvalMany(
        [Description("Required non-empty array of debugger expressions, evaluated in one pause and frame.")]
        string[] expressions,
        int timeoutMilliseconds = 5000,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        [Description(InspectionFrameDescription)]
        int? stackFrame = null,
        [Description("Optional debugger thread ID from debug_get_threads. Requires break mode. Defaults stackFrame to 1 on this thread; leaves the selected thread and frame unchanged.")]
        int? threadId = null,
        CancellationToken cancellationToken = default,
        [Description("Optional opaque stopId from debug_status/debug_snapshot. Rejects stale context before inspection; requires an updated VSIX.")]
        string? expectedStopId = null,
        [Description("Optional generation from debug_status/debug_snapshot. Rejects context from a previous debugging session.")]
        long? expectedGeneration = null)
    {
        if (expectedStopId is not null && StringGuard.IsNullOrWhiteSpace(expectedStopId))
            return Task.FromResult(ToolResponse<DebugEvalManyResult>.Fail("expectedStopId must be non-empty."));
        if (expectedGeneration is < 0)
            return Task.FromResult(ToolResponse<DebugEvalManyResult>.Fail("expectedGeneration must be zero or greater."));
        if (stackFrame is <= 0)
            return Task.FromResult(ToolResponse<DebugEvalManyResult>.Fail("stackFrame must be 1 or greater."));
        if (threadId is <= 0)
            return Task.FromResult(ToolResponse<DebugEvalManyResult>.Fail("threadId must be 1 or greater."));
        if (expressions is null || expressions.Length == 0)
        {
            return Task.FromResult(ToolResponse<DebugEvalManyResult>.Fail("At least one expression is required."));
        }

        if (timeoutMilliseconds < 1)
        {
            return Task.FromResult(ToolResponse<DebugEvalManyResult>.Fail("Timeout milliseconds must be greater than zero."));
        }

        var normalizedExpressions = expressions
            .Where(expression => !StringGuard.IsNullOrWhiteSpace(expression))
            .Select(expression => expression.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        if (normalizedExpressions.Length == 0)
        {
            return Task.FromResult(ToolResponse<DebugEvalManyResult>.Fail("At least one expression is required."));
        }

        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            async (connection, ct) =>
            {
                try
                {
                    var inspection = await InspectDebugFrameAsync(connection, new DebugFrameInspectionRequest
                    {
                        ThreadId = threadId, StackFrame = stackFrame ?? (threadId.HasValue ? 1 : 0), ExpectedStopId = expectedStopId,
                        ExpectedGeneration = expectedGeneration, Expressions = normalizedExpressions, TimeoutMilliseconds = timeoutMilliseconds
                    }, ct);
                    return new DebugEvalManyResult(inspection.State, inspection.Results, inspection.Context);
                }
                catch (StreamJsonRpc.RemoteMethodNotFoundException) when (stackFrame is null && threadId is null &&
                    expectedStopId is null && expectedGeneration is null)
                {
                    // A missing method cannot have evaluated any expression. Preserve the original
                    // current-frame API on older extensions; never bypass explicit targeting/guards.
                    var state = await connection.DebugStatusAsync(ct);
                    var results = new List<EvaluateExpressionResult>();
                    foreach (var text in normalizedExpressions)
                    {
                        var result = await connection.DebugEvaluateAsync(new EvaluateExpressionRequest
                        { Expression = text, TimeoutMilliseconds = timeoutMilliseconds }, ct);
                        if (state.StopId is not null && result.State.StopId != state.StopId ||
                            state.Generation.HasValue && result.State.Generation != state.Generation)
                            throw new InvalidOperationException("Debugger context changed during legacy evaluation. Inspect current state before retrying.");
                        results.Add(result);
                    }
                    return new DebugEvalManyResult(state, results);
                }
            },
            cancellationToken,
            unsupportedByVsixMessage: expectedStopId is not null || expectedGeneration.HasValue ? StopGuardUnsupportedMessage : threadId.HasValue ? ThreadInspectionUnsupportedMessage : stackFrame.HasValue ? StackFrameUnsupportedMessage : null);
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
    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "debug_start_without_debugging", Title = "Debug Start Without Debugging", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Starts the current startup project without debugging. Compact output. Returns observed launched process ID(s) when available; otherwise reports launched/processIdUnavailable explicitly.")]
    public Task<ToolResponse<DebuggerStateInfo>> DebugStartWithoutDebugging(string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) =>
        DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            static (connection, ct) => connection.DebugStartWithoutDebuggingAsync(ct),
            cancellationToken);
    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "debug_restart", Title = "Debug Restart", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Restarts the active debug session. Compact output. Returns debugger state directly, preserving mode, breakReason, outcome, pause identity and event cursor. Modal/pending outcomes remain explicit.")]
    public Task<ToolResponse<DebuggerStateInfo>> DebugRestart(string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) =>
        DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            static (connection, ct) => connection.DebugRestartAsync(ct),
            cancellationToken);
    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "debug_attach", Title = "Debug Attach", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Attaches the Visual Studio debugger to a local process by id or name, or to a process on a remote debugger transport (SSH/WSL/Docker/etc.) when transport is set. Compact output. Returns attached process identity and observed debugger state; process IDs use id inside the process object.")]
    public Task<ToolResponse<DebugAttachResult>> DebugAttach(
        int? processId = null,
        string? processName = null,
        string? transport = null,
        string? transportQualifier = null,
        string? engine = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (processId is null && StringGuard.IsNullOrWhiteSpace(processName))
        {
            return Task.FromResult(FailWithCode<DebugAttachResult>("Process id or process name is required.", ToolErrorCodes.InvalidRequest));
        }

        var request = new DebugAttachRequest
        {
            ProcessId = processId,
            ProcessName = NormalizeOptional(processName),
            Transport = NormalizeOptional(transport),
            TransportQualifier = NormalizeOptional(transportQualifier),
            Engine = NormalizeOptional(engine)
        };
        return DispatchValueAsync(sessionId, solutionName, solutionPath, (connection, ct) => connection.DebugAttachAsync(request, ct), cancellationToken);
    }
    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "debug_get_threads", Title = "Debug Get Threads", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Lists debugger threads for the current debug program. Compact output. Returns thread entries with id/name and isCurrent only when true.")]
    public Task<ToolResponse<DebugThreadListResult>> DebugGetThreads(string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) =>
        DispatchValueAsync(sessionId, solutionName, solutionPath, static (connection, ct) => connection.DebugGetThreadsAsync(ct), cancellationToken);
    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "debug_set_variable", Title = "Debug Set Variable", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Sets a debugger variable by evaluating an assignment expression. Optional stackFrame is a 1-based frame index; omit for the current frame. The requested frame's variable is changed while the original inspection frame remains unchanged. Assignment side effects persist. Optional threadId targets another debugger thread without changing thread or frame selection; requires a paused debugger and an updated VSIX. With threadId, stackFrame indexes that thread and defaults to 1. Compact output. Returns the verified value directly; $unavailable means assignment completed but verification was unavailable.")]
    public Task<ToolResponse<DebugSetVariableResult>> DebugSetVariable(string name, string value, int timeoutMilliseconds = 5000, string? sessionId = null, string? solutionName = null, string? solutionPath = null, int? stackFrame = null, int? threadId = null, CancellationToken cancellationToken = default)
    {
        if (StringGuard.IsNullOrWhiteSpace(name))
        {
            return Task.FromResult(FailWithCode<DebugSetVariableResult>("Variable name is required.", ToolErrorCodes.InvalidRequest));
        }

        if (value is null)
        {
            return Task.FromResult(FailWithCode<DebugSetVariableResult>("Value is required.", ToolErrorCodes.InvalidRequest));
        }

        if (timeoutMilliseconds <= 0)
        {
            return Task.FromResult(FailWithCode<DebugSetVariableResult>("Timeout must be greater than zero.", ToolErrorCodes.InvalidRequest));
        }

        var request = new DebugSetVariableRequest { Name = name, Value = value, TimeoutMilliseconds = timeoutMilliseconds };
        if (stackFrame is <= 0)
            return Task.FromResult(FailWithCode<DebugSetVariableResult>("stackFrame must be 1 or greater.", ToolErrorCodes.InvalidRequest));
        if (threadId is <= 0)
            return Task.FromResult(FailWithCode<DebugSetVariableResult>("threadId must be 1 or greater.", ToolErrorCodes.InvalidRequest));
        return DispatchValueAsync(sessionId, solutionName, solutionPath, async (connection, ct) =>
        {
            if (stackFrame is null && threadId is null)
                return await connection.DebugSetVariableAsync(request, ct);
            var inspection = await InspectDebugFrameAsync(connection, new DebugFrameInspectionRequest
            {
                ThreadId = threadId, StackFrame = stackFrame ?? 1, Expressions = [$"{name} = {value}"], TimeoutMilliseconds = timeoutMilliseconds
            }, ct);
            var evaluation = inspection.Results.Single();
            return new DebugSetVariableResult(evaluation.Expression.IsValidValue,
                evaluation.Expression.IsValidValue ? null : "Debugger rejected the assignment expression.", evaluation);
        }, cancellationToken, unsupportedByVsixMessage: threadId.HasValue ? ThreadInspectionUnsupportedMessage : stackFrame.HasValue ? StackFrameUnsupportedMessage : null);
    }
    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "watch_add", Title = "Watch Add", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Saves and evaluates a debugger watch. Optional stackFrame evaluates it in a 1-based frame for this call without changing the original selection; omit for the current frame. The saved expression is not bound to a frame. Later watch_list calls evaluate in their own requested or current frame. Optional threadId targets another debugger thread without changing thread or frame selection; requires a paused debugger and an updated VSIX. With threadId, stackFrame indexes that thread and defaults to 1. expectedStopId/expectedGeneration atomically guard the pause; require an updated VSIX and never fall back. includeContext adds identity. Compact output. Returns the evaluated value directly, $preview for objects, or $unavailable when added but not currently evaluable. Failure to add is an MCP error.")]
    public Task<ToolResponse<WatchOperationResult>> WatchAdd(string expression, string? sessionId = null, string? solutionName = null, string? solutionPath = null, int? stackFrame = null, int? threadId = null, CancellationToken cancellationToken = default,
        string? expectedStopId = null, long? expectedGeneration = null, bool includeContext = false)
    {
        if (expectedStopId is not null && StringGuard.IsNullOrWhiteSpace(expectedStopId) || expectedGeneration is < 0)
            return Task.FromResult(FailWithCode<WatchOperationResult>("Supply a nonempty expectedStopId and nonnegative generation when specified.", ToolErrorCodes.InvalidRequest));
        if (StringGuard.IsNullOrWhiteSpace(expression))
        {
            return Task.FromResult(FailWithCode<WatchOperationResult>("Watch expression is required.", ToolErrorCodes.InvalidRequest));
        }

        var request = new WatchAddRequest { Expression = expression };
        if (stackFrame is <= 0)
            return Task.FromResult(FailWithCode<WatchOperationResult>("stackFrame must be 1 or greater.", ToolErrorCodes.InvalidRequest));
        if (threadId is <= 0)
            return Task.FromResult(FailWithCode<WatchOperationResult>("threadId must be 1 or greater.", ToolErrorCodes.InvalidRequest));
        return DispatchValueAsync(sessionId, solutionName, solutionPath, async (connection, ct) =>
        {
            if (stackFrame is null && threadId is null && expectedStopId is null && expectedGeneration is null)
                return await connection.WatchAddAsync(request, ct);
            var inspection = await InspectDebugFrameAsync(connection, new DebugFrameInspectionRequest
            {
                ThreadId = threadId, StackFrame = stackFrame ?? (threadId.HasValue ? 1 : 0), AddWatchExpression = expression,
                ExpectedStopId = expectedStopId, ExpectedGeneration = expectedGeneration
            }, ct);
            return new WatchOperationResult(true, true, null, inspection.Results.Single().Expression, inspection.Context);
        }, cancellationToken, unsupportedByVsixMessage: expectedStopId is not null || expectedGeneration.HasValue ? StopGuardUnsupportedMessage : threadId.HasValue ? ThreadInspectionUnsupportedMessage : stackFrame.HasValue ? StackFrameUnsupportedMessage : includeContext ? "Inspection context requires an updated VSIX; no legacy fallback was attempted." : null, includeContext: includeContext);
    }
    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "watch_remove", Title = "Watch Remove", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Removes a debugger watch by expression text when supported by the VSIX debugger service. Pass expression, not an id. Compact output. Returns true on success; failures use MCP isError with an error message.")]
    public Task<ToolResponse<WatchOperationResult>> WatchRemove(
        [Description("The watch expression text to remove; watch_remove does not accept a watch id.")]
        string expression,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (StringGuard.IsNullOrWhiteSpace(expression))
        {
            return Task.FromResult(FailWithCode<WatchOperationResult>("Watch expression is required.", ToolErrorCodes.InvalidRequest));
        }

        var request = new WatchRemoveRequest { Expression = expression };
        return DispatchValueAsync(sessionId, solutionName, solutionPath, (connection, ct) => connection.WatchRemoveAsync(request, ct), cancellationToken);
    }
    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "watch_list", Title = "Watch List", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Evaluates saved debugger watches. Optional stackFrame is a 1-based frame index; omit for the current frame. The original inspection frame remains unchanged; saved watch expressions are unchanged. Optional threadId targets another debugger thread without changing thread or frame selection; requires a paused debugger and an updated VSIX. With threadId, stackFrame indexes that thread and defaults to 1. expectedStopId/expectedGeneration atomically guard the pause; require an updated VSIX and never fall back. includeContext adds identity. Compact output. Values are expression-keyed objects of debugger-formatted strings; objects use $preview and failed evaluations use $error. Duplicate or unnamed expressions retain arrays. Inspection state/context and different observations remain explicit.")]
    public Task<ToolResponse<WatchListResult>> WatchList(string? sessionId = null, string? solutionName = null, string? solutionPath = null, int? stackFrame = null, int? threadId = null, CancellationToken cancellationToken = default,
        string? expectedStopId = null, long? expectedGeneration = null, bool includeContext = false)
    {
        if (expectedStopId is not null && StringGuard.IsNullOrWhiteSpace(expectedStopId) || expectedGeneration is < 0)
            return Task.FromResult(FailWithCode<WatchListResult>("Supply a nonempty expectedStopId and nonnegative generation when specified.", ToolErrorCodes.InvalidRequest));
        if (stackFrame is <= 0)
            return Task.FromResult(FailWithCode<WatchListResult>("stackFrame must be 1 or greater.", ToolErrorCodes.InvalidRequest));
        if (threadId is <= 0)
            return Task.FromResult(FailWithCode<WatchListResult>("threadId must be 1 or greater.", ToolErrorCodes.InvalidRequest));
        return DispatchValueAsync(sessionId, solutionName, solutionPath, async (connection, ct) => stackFrame is null && threadId is null && expectedStopId is null && expectedGeneration is null
            ? await connection.WatchListAsync(new WatchListRequest(), ct)
            : (await InspectDebugFrameAsync(connection, new DebugFrameInspectionRequest { ThreadId = threadId, StackFrame = stackFrame ?? (threadId.HasValue ? 1 : 0), Watch = new WatchListRequest(),
                ExpectedStopId = expectedStopId, ExpectedGeneration = expectedGeneration }, ct)).Watch
                ?? throw new InvalidOperationException("Frame inspection did not return watches."),
            cancellationToken, unsupportedByVsixMessage: expectedStopId is not null || expectedGeneration.HasValue ? StopGuardUnsupportedMessage : threadId.HasValue ? ThreadInspectionUnsupportedMessage : stackFrame.HasValue ? StackFrameUnsupportedMessage : includeContext ? "Inspection context requires an updated VSIX; no legacy fallback was attempted." : null, includeContext: includeContext);
    }
    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "thread_switch", Title = "Thread Switch", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Switches the active debugger thread. Compact output. Returns true on success; failures use MCP isError with an error message.")]
    public Task<ToolResponse<ThreadSwitchResult>> ThreadSwitch(int threadId, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default)
    {
        if (threadId <= 0)
        {
            return Task.FromResult(FailWithCode<ThreadSwitchResult>("Thread id must be greater than zero.", ToolErrorCodes.InvalidRequest));
        }

        var request = new ThreadSwitchRequest { ThreadId = threadId };
        return DispatchValueAsync(sessionId, solutionName, solutionPath, (connection, ct) => connection.ThreadSwitchAsync(request, ct), cancellationToken);
    }
    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "thread_set_frozen", Title = "Thread Set Frozen", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Freezes or thaws a debugger thread when supported by the active debug engine. Compact output. Returns true on success; failures use MCP isError with an error message.")]
    public Task<ToolResponse<ThreadSetFrozenResult>> ThreadSetFrozen(int threadId, bool frozen, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default)
    {
        if (threadId <= 0)
        {
            return Task.FromResult(FailWithCode<ThreadSetFrozenResult>("Thread id must be greater than zero.", ToolErrorCodes.InvalidRequest));
        }

        var request = new ThreadSetFrozenRequest { ThreadId = threadId, Frozen = frozen };
        return DispatchValueAsync(sessionId, solutionName, solutionPath, (connection, ct) => connection.ThreadSetFrozenAsync(request, ct), cancellationToken);
    }
    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "thread_get_callstack", Title = "Thread Get Callstack", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Returns the call stack for a debugger thread when supported by the active debug engine. Compact output. Returns ordered frames with function/location and explicit 1-based index when available. hasMore appears when true; inspection/thread identity remains where applicable.")]
    public Task<ToolResponse<ThreadCallStackResult>> ThreadGetCallstack(int threadId, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default)
    {
        if (threadId <= 0)
        {
            return Task.FromResult(FailWithCode<ThreadCallStackResult>("Thread id must be greater than zero.", ToolErrorCodes.InvalidRequest));
        }

        var request = new ThreadCallStackRequest { ThreadId = threadId };
        return DispatchValueAsync(sessionId, solutionName, solutionPath, (connection, ct) => connection.ThreadGetCallstackAsync(request, ct), cancellationToken);
    }
    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "process_list_debugged", Title = "Process List Debugged", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Lists processes currently being debugged by Visual Studio. Compact output. Returns the process array directly with id/name, optional transport/user information and isBeingDebugged only when true.")]
    public Task<ToolResponse<IReadOnlyList<ProcessListEntry>>> ProcessListDebugged(string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) =>
        DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            async (connection, ct) => _inspectionResponseFormatter.FormatDebuggedProcesses(
                await connection.ProcessListDebuggedAsync(ct)),
            cancellationToken);
    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "process_list_local", Title = "Process List Local", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Lists local processes visible to Visual Studio for debugger attach. Compact output. Returns an array with id/name, optional user information, and isBeingDebugged when true.")]
    public Task<ToolResponse<IReadOnlyList<ProcessListEntry>>> ProcessListLocal(string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) =>
        DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            async (connection, ct) => _inspectionResponseFormatter.FormatLocalProcesses(
                await connection.ProcessListLocalAsync(ct)),
            cancellationToken);
    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "process_detach", Title = "Process Detach", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Detaches the Visual Studio debugger from a debugged process by id or name. Compact output. Returns true on success; failures use MCP isError with an error message.")]
    public Task<ToolResponse<ProcessDetachResult>> ProcessDetach(int? processId = null, string? processName = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default)
    {
        if (processId is null && StringGuard.IsNullOrWhiteSpace(processName))
        {
            return Task.FromResult(FailWithCode<ProcessDetachResult>("Process id or process name is required.", ToolErrorCodes.InvalidRequest));
        }

        var request = new ProcessDetachRequest
        {
            ProcessId = processId,
            ProcessName = NormalizeOptional(processName)
        };
        return DispatchValueAsync(sessionId, solutionName, solutionPath, (connection, ct) => connection.ProcessDetachAsync(request, ct), cancellationToken);
    }
    [BrokerToolMetadata(BrokerToolCategory.Admin, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "process_terminate", Title = "Process Terminate", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Terminates a debugged process by id or name when supported by the active debug engine. Compact output. Returns true on success; failures use MCP isError with an error message.")]
    public Task<ToolResponse<ProcessTerminateResult>> ProcessTerminate(int? processId = null, string? processName = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default)
    {
        if (processId is null && StringGuard.IsNullOrWhiteSpace(processName))
        {
            return Task.FromResult(FailWithCode<ProcessTerminateResult>("Process id or process name is required.", ToolErrorCodes.InvalidRequest));
        }

        var request = new ProcessTerminateRequest
        {
            ProcessId = processId,
            ProcessName = NormalizeOptional(processName)
        };
        return DispatchValueAsync(sessionId, solutionName, solutionPath, (connection, ct) => connection.ProcessTerminateAsync(request, ct), cancellationToken);
    }
    [BrokerToolMetadata(BrokerToolCategory.Admin, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "immediate_execute", Title = "Immediate Execute", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Executes text in the immediate window when supported by the VSIX debugger service. Pass statement, not expression. Optional stackFrame is a 1-based frame index; omit for the current frame. The original inspection frame remains unchanged; any statement side effects persist. Optional threadId targets another debugger thread without changing thread or frame selection; requires a paused debugger and an updated VSIX. With threadId, stackFrame indexes that thread and defaults to 1. Compact output. Returns Immediate window output directly as a string.")]
    public Task<ToolResponse<ImmediateExecuteResult>> ImmediateExecute(
        [Description("Immediate-window text to execute. Use the argument name statement, not expression.")]
        string? statement = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        int? stackFrame = null,
        [Description("Optional debugger thread ID from debug_get_threads. Requires break mode. Defaults stackFrame to 1 on this thread; leaves the selected thread and frame unchanged.")]
        int? threadId = null,
        CancellationToken cancellationToken = default)
    {
        if (StringGuard.IsNullOrWhiteSpace(statement))
        {
            return Task.FromResult(FailWithCode<ImmediateExecuteResult>("Statement is required.", ToolErrorCodes.InvalidRequest));
        }

        var request = new ImmediateExecuteRequest { Statement = statement };
        if (stackFrame is <= 0)
            return Task.FromResult(FailWithCode<ImmediateExecuteResult>("stackFrame must be 1 or greater.", ToolErrorCodes.InvalidRequest));
        if (threadId is <= 0)
            return Task.FromResult(FailWithCode<ImmediateExecuteResult>("threadId must be 1 or greater.", ToolErrorCodes.InvalidRequest));
        return DispatchValueAsync(sessionId, solutionName, solutionPath, async (connection, ct) =>
        {
            if (stackFrame is null && threadId is null)
                return await connection.ImmediateExecuteAsync(request, ct);
            var inspection = await InspectDebugFrameAsync(connection, new DebugFrameInspectionRequest
            {
                ThreadId = threadId, StackFrame = stackFrame ?? 1, Expressions = [statement]
            }, ct);
            var expression = inspection.Results.Single().Expression;
            var output = expression.IsValidValue && !StringGuard.IsNullOrEmpty(expression.Type)
                ? $"{expression.Value} ({expression.Type})" : expression.Value;
            return new ImmediateExecuteResult(true, expression.IsValidValue, null, output);
        }, cancellationToken, unsupportedByVsixMessage: threadId.HasValue ? ThreadInspectionUnsupportedMessage : stackFrame.HasValue ? StackFrameUnsupportedMessage : null);
    }
    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "exception_settings_get", Title = "Exception Settings Get", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Returns debugger exception settings when supported by the VSIX debugger service. Compact output. Returns settings keyed by exception name; duplicate names retain their full list and group identity.")]
    public Task<ToolResponse<ExceptionSettingsResult>> ExceptionSettingsGet(string? exceptionName = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default)
    {
        var request = new ExceptionSettingsRequest { ExceptionName = exceptionName };
        return DispatchValueAsync(sessionId, solutionName, solutionPath, (connection, ct) => connection.ExceptionSettingsGetAsync(request, ct), cancellationToken);
    }
    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "exception_settings_set", Title = "Exception Settings Set", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Sets debugger exception settings when supported by the VSIX debugger service. Pass breakOnThrown for thrown-exception behavior. Compact output. Returns true on success; failures use MCP isError with an error message.")]
    public Task<ToolResponse<ExceptionSettingsResult>> ExceptionSettingsSet(
        string exceptionName,
        [Description("Whether to break when this exception is thrown. Use breakOnThrown.")]
        bool breakOnThrown,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (StringGuard.IsNullOrWhiteSpace(exceptionName))
        {
            return Task.FromResult(FailWithCode<ExceptionSettingsResult>("Exception name is required.", ToolErrorCodes.InvalidRequest));
        }

        var request = new ExceptionSettingsRequest { ExceptionName = exceptionName, BreakOnThrown = breakOnThrown };
        return DispatchValueAsync(sessionId, solutionName, solutionPath, (connection, ct) => connection.ExceptionSettingsSetAsync(request, ct), cancellationToken);
    }
    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "parallel_stacks", Title = "Parallel Stacks", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Returns parallel stack information when the active Visual Studio debug engine exposes it. Compact output. Returns threads grouped by ID/name, each containing frames; shared thread metadata appears once.")]
    public Task<ToolResponse<ParallelStacksResult>> ParallelStacks(string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) =>
        DispatchValueAsync(sessionId, solutionName, solutionPath, static (connection, ct) => connection.ParallelStacksAsync(ct), cancellationToken);
    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "parallel_watch", Title = "Parallel Watch", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Returns parallel watch expressions when the active Visual Studio debug engine exposes them. Compact output. Values are expression-keyed objects of debugger-formatted strings; objects use $preview and failed evaluations use $error. Duplicate or unnamed expressions retain arrays. Inspection state/context and different observations remain explicit.")]
    public Task<ToolResponse<ParallelWatchResult>> ParallelWatch(string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) =>
        DispatchValueAsync(sessionId, solutionName, solutionPath, static (connection, ct) => connection.ParallelWatchAsync(ct), cancellationToken);
    [BrokerToolMetadata(BrokerToolCategory.Test, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "test_debug", Title = "Test Debug", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Debugs selected tests with an idle debugger. Attaches only to a verified owned runner testhost; failed setup cleans owned processes. VSTest may pause in DebuggerBreakpoint.WaitForDebugger/Break: confirm that stack before continuing once to the intended test breakpoint. Test Explorer returns an accepted runId. Check debugger state to confirm attachment. No implicit fallback or replay after timeout. Compact output. Returns runId/outcome/backend and processes grouped as testHost/testRunner. Attachment failures retain launch diagnostics.")]
    public Task<ToolResponse<TestDebugResult>> TestDebug(
        [Description(TestProjectDescription)]
        string? projectName = null,
        [Description("Required non-empty selector. In CLI mode, use FullyQualifiedName=... to target a specific method. " + TestFilterDescription)]
        string? filter = null,
        [Description("CLI testhost attach deadline in seconds (1\u2013120). Not used by the Test Explorer backend.")]
        int attachTimeoutSeconds = 30,
        [Description("CLI only: skip building before the test run. Must remain false for Test Explorer; build the project separately.")]
        bool noBuild = false,
        [Description("CLI only: build configuration, such as Debug. Omit for Test Explorer, which uses the IDE project configuration.")]
        string? configuration = null,
        [Description("Required target framework for CLI debugging, e.g. net10.0. Omit for Test Explorer; select a discovered case from one source/framework instead.")]
        string? framework = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default,
        [Description(TestBackendDescription)] string? backend = null)
    {
        if (!ValidTestBackend(backend)) return Task.FromResult(FailWithCode<TestDebugResult>("backend must be cli or test-explorer.", ToolErrorCodes.InvalidRequest));
        if (backend == "test-explorer")
        {
            if (StringGuard.IsNullOrWhiteSpace(projectName) || StringGuard.IsNullOrWhiteSpace(filter))
                return Task.FromResult(FailWithCode<TestDebugResult>("Test Explorer needs projectName and an exact native ID or fully qualified name.", ToolErrorCodes.InvalidRequest));
            if (noBuild || configuration is not null || framework is not null)
                return Task.FromResult(FailWithCode<TestDebugResult>("CLI build options do not apply to Test Explorer; select an exact discovered native ID.", ToolErrorCodes.InvalidRequest));
            return DispatchValueAsync(sessionId, solutionName, solutionPath,
                (connection, ct) => connection.TestExplorerDebugAsync(new TestExplorerRequest { ProjectName = projectName.Trim(), Filter = filter.Trim(), RunId = Guid.NewGuid().ToString("N") }, ct),
                cancellationToken, unsupportedByVsixMessage: "Test Explorer requires an updated VSIX; no CLI fallback was started.");
        }
        if (StringGuard.IsNullOrWhiteSpace(filter))
        {
            return Task.FromResult(ToolResponse<TestDebugResult>.Fail("Filter is required so test_debug does not start every test under the debugger."));
        }

        if (attachTimeoutSeconds is < 1 or > 120)
        {
            return Task.FromResult(ToolResponse<TestDebugResult>.Fail("Attach timeout seconds must be between 1 and 120."));
        }

        if (StringGuard.IsNullOrWhiteSpace(projectName) || StringGuard.IsNullOrWhiteSpace(framework))
            return Task.FromResult(FailWithCode<TestDebugResult>("projectName and framework are required to identify one test project and target framework.", ToolErrorCodes.InvalidRequest));

        var request = new TestDebugRequest
        {
            ProjectName = NormalizeOptional(projectName),
            Filter = filter.Trim(),
            AttachTimeoutSeconds = attachTimeoutSeconds,
            NoBuild = noBuild,
            Configuration = NormalizeOptional(configuration),
            Framework = NormalizeOptional(framework)
        };

        return AddTestDebugHandoffAsync(DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.TestDebugOwnedAsync(request, ct),
            cancellationToken));
    }

    private static async Task<ToolResponse<TestDebugResult>> AddTestDebugHandoffAsync(Task<ToolResponse<TestDebugResult>> operation)
    {
        var response = await operation;
        if (!response.Success || response.Value?.Supported != true) return response;
        var metadata = response.Metadata is null ? new Dictionary<string, string>() : response.Metadata.ToDictionary(pair => pair.Key, pair => pair.Value);
        metadata["nextActions"] = "Read debug_wait_for_break with callStack. VSTest can first pause in Microsoft.VisualStudio.TestPlatform.Execution.DebuggerBreakpoint.WaitForDebugger/Break; continue once only when that entry shim is confirmed, then wait for the intended test-method breakpoint. Inspect unexpected exceptions or other stops instead of continuing blindly.";
        return response with { Metadata = metadata };
    }
}

