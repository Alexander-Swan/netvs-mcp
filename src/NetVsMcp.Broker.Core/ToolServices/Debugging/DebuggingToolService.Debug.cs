using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using ModelContextProtocol.Server;
using NetVsMcp.Broker.Services;
using NetVsMcp.Contracts.Debugging;
using NetVsMcp.Contracts.Projects;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Sessions;
using NetVsMcp.Contracts.Testing;
using NetVsMcp.Contracts.Tools;

namespace NetVsMcp.Broker.Core.ToolServices.Debugging;

internal sealed partial class DebuggingToolService : BrokerToolServiceBase
{
    internal const int DefaultCallStackFrameLimit = 2;

    private const string SnapshotIncludeDescription = "Sections: callStack, locals, watch, breakpoints, threads, parallelStacks, parallelWatch, modules. Omit for callStack only; [] returns state only. Locals require 'locals'; watchExpressions require 'watch'.";

    private const string InspectionFrameDescription = "1-based frameIndex from debug_get_callstack. Omit for the selected frame, or frame 1 if threadId is supplied. Preserves selection.";

    private const string InspectionContextDescription = "Include stopId/generation, processId/threadId, frame index/depth, function and source location in context. Default: omitted.";

    private static Task<DebugFrameInspectionResult> InspectDebugFrameAsync(IVisualStudioSessionRpc connection,
        DebugFrameInspectionRequest request, CancellationToken cancellationToken) =>
        request.ExpectedStopId is not null || request.ExpectedGeneration.HasValue
            ? connection.DebugInspectStoppedFrameAsync(request, cancellationToken)
            : request.ThreadId.HasValue ? connection.DebugInspectThreadFrameAsync(request, cancellationToken)
            : connection.DebugInspectFrameAsync(request, cancellationToken);




    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "debug_status", Title = "Debug Status", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Returns debugger state, pause identity, outcome, supported eventCursor, and paused breakReason (breakpoint/stepCompleted/exception/manualPause/unknown/other). Modal detection runs outside the VS UI thread, including after debug_continue returns. dbgModalBlock includes dialogs; underlyingMode is the last native mode and underlyingModeIsStale marks cached readings. Use an authorized enabled button with dialog_respond, then check debug_status. operationId retrieves the original command's running/completed/failed outcome without replay; omission returns the session's latest retained operation. Completed outcomes last 10 minutes. Canceling this check does not cancel the command. Returns direct state with explicit modal/pending outcomes.")]
    public Task<ToolResponse<DebuggerStateInfo>> DebugStatus(
        [Description(DialogSessionDescription)] string? sessionId = null,
        [Description(DialogSolutionNameDescription)] string? solutionName = null,
        [Description(DialogSolutionPathDescription)] string? solutionPath = null,
        [Description("Exact state.operation.operationId/metadata.operationId from a modal-blocked command; retrieves its outcome without replay. Without routing, selects its original session; explicit routing must match. Omit for current state/latest retained session operation.")] string? operationId = null,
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
    [McpServerTool(Name = "debug_hot_reload_apply", Title = "Debug Hot Reload Apply", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Requests pending code changes via Hot Reload (Debug.ApplyCodeChanges) in the routed VS session. Requires an active debug session. Success means the command returned without throwing, no compile errors were reported and no dialog (such as a Hot Reload rejection) opened in that VS shortly after; it does not verify runtime behavior. A dialog that opens fails with dialog_blocked and its IDs. When VS dialogs cannot be listed, the result is true with metadata.rejectionCheck=unavailable: check dialog_list. If paused, step or continue to a fresh stop before checking updated values. Failures are MCP errors retaining compilation/initialization evidence.")]
    public async Task<ToolResponse<HotReloadApplyResult>> DebugHotReloadApply(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        // One session for the apply and for the dialog check, even if active routing changes meanwhile.
        VsSessionInfo? applied = null;
        HashSet<string>? before = null;
        var response = await DispatchDebugValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            async (connection, session, ct) =>
            {
                applied = session;
                before = await TryListDialogIdsAsync(session.ProcessId, ct);
                return await connection.DebugHotReloadApplyAsync(ct);
            },
            cancellationToken);
        if (!response.Success || applied is null)
            return response;

        // VS reports a rejected apply ("Hot Reload - Changes not supported") only through a modal dialog shown after
        // the command returns. Any dialog that was not open before the apply counts, whatever its (localized) title.
        var deadline = Stopwatch.StartNew();
        var checkFailed = before is null;
        while (!checkFailed && deadline.Elapsed < HotReloadDialogWindow)
        {
            IReadOnlyList<NetVsMcp.Contracts.Automation.DialogInfo> found;
            try { found = await _dialogs.ListAsync(applied.ProcessId, cancellationToken); }
            catch (Exception ex) when (ex is not OperationCanceledException) { checkFailed = true; break; }
            var opened = found.Where(d => !before!.Contains(d.DialogId)).ToArray();
            if (opened.Length > 0)
                return HotReloadDialogFailure(opened, applied.SessionId);
            await Task.Delay(HotReloadDialogPoll, cancellationToken);
        }

        if (!checkFailed)
            return response;
        var metadata = response.Metadata?.ToDictionary(pair => pair.Key, pair => pair.Value) ?? new Dictionary<string, string>();
        metadata["rejectionCheck"] = "unavailable";
        metadata["nextActions"] = "Visual Studio's dialogs could not be listed, so a Hot Reload rejection dialog may be open: check dialog_list.";
        return response with { Metadata = metadata };
    }

    private async Task<HashSet<string>?> TryListDialogIdsAsync(int processId, CancellationToken cancellationToken)
    {
        try
        {
            return (await _dialogs.ListAsync(processId, cancellationToken)).Select(d => d.DialogId).ToHashSet(StringComparer.Ordinal);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return null;
        }
    }

    private ToolResponse<HotReloadApplyResult> HotReloadDialogFailure(
        IReadOnlyList<NetVsMcp.Contracts.Automation.DialogInfo> opened, string sessionId)
    {
        var dialog = opened.FirstOrDefault(d => d.Title.StartsWith("Hot Reload", StringComparison.OrdinalIgnoreCase)) ?? opened[0];
        var reason = dialog.Message.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .Skip(1).FirstOrDefault() ?? dialog.Message;
        var failed = FailWithCode<HotReloadApplyResult>(
            $"Visual Studio opened a dialog after applying the code changes ({dialog.Title}): {reason.Trim()} " +
            "The changes were likely not applied. Its dialog is still open: answer it with dialog_respond (IDs in metadata.dialogs), then undo the edit or restart debugging.",
            ToolErrorCodes.DialogBlocked);
        var metadata = failed.Metadata!.ToDictionary(pair => pair.Key, pair => pair.Value);
        metadata["sessionId"] = sessionId;
        metadata["dialogs"] = System.Text.Json.JsonSerializer.Serialize(opened, HotReloadDialogJson);
        return failed with { Metadata = metadata };
    }

    internal static TimeSpan HotReloadDialogWindow { get; set; } = TimeSpan.FromSeconds(1.5);
    private static readonly TimeSpan HotReloadDialogPoll = TimeSpan.FromMilliseconds(250);
    private static readonly System.Text.Json.JsonSerializerOptions HotReloadDialogJson = new(System.Text.Json.JsonSerializerDefaults.Web);

    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "debug_get_mode", Title = "Debug Get Mode", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Returns the debugger mode, retaining dbgModalBlock details and dialogs when VS has a modal window. Respond with dialog_respond and check debug_status afterward. Use debug_status(operationId: ...) to retrieve the outcome of a specific modal-blocked command. Returns the mode string directly; modal blocks retain an object with dialogs and underlying mode.")]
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
    [Description("Builds the startup projects, then launches them under the Visual Studio debugger (F5) and waits up to ten seconds for a new debugger notification. If the build fails, returns error_code build_failed with the compiler errors and starts nothing. Returns outcome, generation, stopId, and executionSequence. running means launch was observed, not that a breakpoint was reached; use debug_wait_for_break. timedOut does not cancel the launch. Returns state with mode, breakReason, outcome, pause identity, event cursor and explicit modal/pending outcomes.")]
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
    [Description("Stops an active debug session in the routed VS session. In design mode there is nothing to stop: it succeeds and returns the design-mode state (outcome idle, or exited after an earlier session). After stopping, call debug_status again because Visual Studio can report the pre-stop mode in the immediate debug_stop response. Returns state with mode, breakReason, outcome, pause identity, event cursor and explicit modal/pending outcomes.")]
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
    [Description("Continues debugging in the routed VS session and waits for the next stop or the end of the program, up to timeoutSeconds. outcome: stopped (with location as file:line:column, function and breakReason), exited, or timedOut while the program still runs: use debug_wait_for_break to keep waiting; never continue again for that. Set timeoutSeconds to 0 when the program needs your next call, such as a click or a request, to reach the stop; it then returns running. A timed-out or canceled wait does not undo the command. frameIndex appears when the stop has no source and location is its nearest caller. Returns state with mode, pause identity and explicit modal/pending outcomes.")]
    public Task<ToolResponse<DebuggerStateInfo>> DebugContinue(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default,
        [Description("Seconds to wait for the next stop or the end of the program, 0-240. Zero returns as soon as the program runs.")]
        int timeoutSeconds = DefaultContinueTimeoutSeconds)
    {
        if (timeoutSeconds is < 0 or > MaximumContinueTimeoutSeconds)
            return Task.FromResult(FailWithCode<DebuggerStateInfo>(
                $"timeoutSeconds must be 0-{MaximumContinueTimeoutSeconds}. To wait longer, call debug_wait_for_break afterwards.", ToolErrorCodes.InvalidRequest));

        return DispatchDebugValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            async (connection, session, ct) =>
            {
                var eventCursor = _runtime.DialogOperations.CaptureEventCursor(session);
                var state = await connection.DebugContinueAsync(ct);
                _runtime.DialogOperations.RememberState(session, state);
                state = await WaitWhileRunningAsync(connection, session, state, eventCursor, timeoutSeconds * 1000L, ct);
                // Same fields whether the stop came at once or after a wait; debug_status supplies the event cursor.
                return await WithStopLocationAsync(connection, state with { EventCursor = null }, ct);
            },
            cancellationToken);
    }

    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "debug_break", Title = "Debug Break", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Pauses a running application under the Visual Studio debugger (Break All) so its call stack, locals, and watches can be inspected. Returns state with mode, breakReason, outcome, pause identity, event cursor and explicit modal/pending outcomes.")]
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
    [Description("Steps the paused debugger in the routed VS session. Waits up to ten seconds for a new pause or session end, rather than returning the old break state. outcome=stopped carries a new stopId; exited means debugging ended; timedOut preserves the observed mode and does not cancel execution. Refresh debug_status or use debug_wait_for_break before inspection after a timeout. A stop includes its location as file:line:column and its function; frameIndex appears when the stop has no source and location is its nearest caller. Returns state with mode, breakReason, outcome, pause identity and explicit modal/pending outcomes.")]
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
            async (connection, ct) => await WithStopLocationAsync(connection, await connection.DebugStepAsync(request, ct), ct),
            cancellationToken);
    }

    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "debug_get_callstack", Title = "Debug Get Callstack", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Lists paused call frames with function/location, 1-based index and isCurrent. maxFrames defaults to 2; hasMore appears when frames are omitted. After an await, awaitedBy lists the methods that await the resumed one, nearest first; they are not frames. Use an index with debug_get_locals/debug_evaluate to inspect without changing selection, or debug_select_frame to select it. threadId targets another thread. expectedStopId/expectedGeneration atomically reject a changed pause without fallback.")]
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
            cancellationToken);
    }

    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "debug_select_frame", Title = "Select Debugger Stack Frame", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Selects a 1-based frameIndex from the paused current thread's debug_get_callstack. Changes subsequent locals/evaluation/watch context without resuming or moving the instruction pointer. Refresh indexes after stepping, continuing or switching threads. Returns selected index/function/location, without repeated state.")]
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
            (connection, ct) => connection.DebugSelectFrameAsync(new DebugSelectFrameRequest { FrameIndex = frameIndex }, ct), cancellationToken);
    }


    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "debug_get_locals", Title = "Debug Get Locals", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Reads paused locals, preserving thread/frame selection. Omit threadId/stackFrame for the selected frame; stackFrame is 1-based within the target thread, and threadId alone selects frame 1. Explicit targeting requires break mode. Returns expression-keyed debugger strings, $preview objects and $error failures; duplicate/unnamed expressions retain arrays. Returns the locals map/array directly.")]
    public Task<ToolResponse<LocalsResult>> DebugGetLocals(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        [Description("Optional 1-based call-stack frame index. Omit to inspect the current frame.")]
        int? stackFrame = null,
        [Description("Thread ID from debug_get_threads; requires break mode. Defaults stackFrame to this thread's frame 1; preserves selection.")]
        int? threadId = null,
        CancellationToken cancellationToken = default,
        [Description("Optional opaque stopId from debug_status/debug_snapshot. Rejects stale context before inspection.")]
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
            cancellationToken);
    }

    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "debug_evaluate", Title = "Debug Evaluate", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Evaluates an expression while preserving thread/frame selection. Omit threadId/stackFrame for the selected frame; stackFrame is 1-based within the target thread, and threadId alone selects frame 1. Explicit thread targeting requires break mode. Returns expression-keyed debugger strings, $preview objects and $error failures; duplicate/unnamed expressions retain arrays. Distinct state/context observations remain explicit.")]
    public Task<ToolResponse<EvaluateExpressionResult>> DebugEvaluate(
        string expression,
        int timeoutMilliseconds = 5000,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        [Description(InspectionFrameDescription)]
        int? stackFrame = null,
        [Description("Thread ID from debug_get_threads; requires break mode. Defaults stackFrame to this thread's frame 1; preserves selection.")]
        int? threadId = null,
        CancellationToken cancellationToken = default,
        [Description("Optional opaque stopId from debug_status/debug_snapshot. Rejects stale context before inspection.")]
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
            cancellationToken, includeContext: includeContext);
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
        while (IsRunning(state) && stopwatch.ElapsedMilliseconds < settleTimeoutMilliseconds)
        {
            state = await _runtime.DialogOperations.WaitForDebugStateAsync(session, connection, state, eventCursor, cancellationToken);
        }

        return state;
    }

    internal const int DefaultContinueTimeoutSeconds = 30;
    private const int MaximumContinueTimeoutSeconds = 240; // below the dispatcher's own five-minute limit
    private static readonly TimeSpan StopLocationTimeout = TimeSpan.FromSeconds(1);

    private static bool IsRunning(DebuggerStateInfo state) => state.Mode == "dbgRunMode" || state.Outcome == "pending";

    /// <summary>Waits for the next stop, the end of the program or a dialog. Zero does not wait and keeps the outcome as observed.</summary>
    private async Task<DebuggerStateInfo> WaitWhileRunningAsync(IVisualStudioSessionRpc connection, VsSessionInfo session,
        DebuggerStateInfo state, DialogAwareSessionDispatcher.EventCursor eventCursor, long timeoutMilliseconds, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        while (IsRunning(state) && stopwatch.ElapsedMilliseconds < timeoutMilliseconds)
            state = await _runtime.DialogOperations.WaitForDebugStateAsync(session, connection, state, eventCursor, cancellationToken);
        return IsRunning(state) && timeoutMilliseconds > 0 ? state with { Outcome = "timedOut" } : state;
    }

    /// <summary>Adds where the debugger stopped. The command has already run, so a failed read only leaves the location out.</summary>
    private static async Task<DebuggerStateInfo> WithStopLocationAsync(IVisualStudioSessionRpc connection, DebuggerStateInfo state,
        CancellationToken cancellationToken)
    {
        if (state.Mode != "dbgBreakMode" || state.Outcome is "pending" or "timedOut" or "unknown") return state;
        var request = new DebugFrameInspectionRequest
        {
            ExpectedStopId = state.StopId, ExpectedGeneration = state.Generation,
            CallStack = new CallStackRequest { MaxFrames = 1, OmitAwaitingMethods = true }
        };
        var stopwatch = Stopwatch.StartNew();
        while (true)
        {
            try
            {
                return state with { StoppedAt = StopLocation(await InspectDebugFrameAsync(connection, request, cancellationToken)) };
            }
            catch (StreamJsonRpc.RemoteRpcException ex) when ((int?)ex.ErrorCode == VsRpcErrorCodes.InspectionUnavailable &&
                stopwatch.Elapsed < StopLocationTimeout)
            {
                await Task.Delay(50, cancellationToken); // A pause can be reported before its frames can be read.
            }
            catch (Exception) when (!cancellationToken.IsCancellationRequested)
            {
                return state;
            }
        }
    }

    /// <summary>The top frame when it has source; otherwise the frame Visual Studio selected, such as the caller of a framework method that threw.</summary>
    private static CallStackFrameInfo? StopLocation(DebugFrameInspectionResult inspection)
    {
        var top = inspection.CallStack?.Frames.FirstOrDefault();
        return StringGuard.IsNullOrEmpty(top?.File) && inspection.Context is { File: { Length: > 0 } file, Line: { } line } selected
            ? new CallStackFrameInfo(selected.FunctionName, file, line, 0, selected.FrameIndex)
            : top;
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
    [Description("Reads debugger state and requested inspection sections, optionally after one execution action. Timeouts do not undo the action. Use state.eventCursor with vs_events when available. callStack.hasMore signals omitted frames. Modules report symbol status once paused. For dbgModalBlock, use dialog_respond, then check debug_status with any operationId. Never replay the action to recover its result.")]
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
        [Description("Optional one-shot expressions to evaluate in the watch section, which they add to include. When omitted, 'watch' evaluates the session's configured watch list.")]
        string[]? watchExpressions = null,
        [Description("Maximum number of call-stack frames when include contains 'callStack' or is omitted. Defaults to 2. An empty include array does not fetch the call stack.")]
        int maxFrames = DefaultCallStackFrameLimit,
        [Description(InspectionFrameDescription)]
        int? stackFrame = null,
        [Description("Thread ID from debug_get_threads; requires break mode. Defaults stackFrame to this thread's frame 1; preserves selection.")]
        int? threadId = null,
        [Description("Options for include: ['modules']: optional processId, case-insensitive name/path substring, and includeSymbolLoadInformation. Omit to list all Concord modules without search diagnostics. Ignored unless modules is included.")]
        ModuleListRequest? moduleOptions = null,
        CancellationToken cancellationToken = default,
        [Description("Optional opaque stopId from debug_status/debug_snapshot. Rejects stale context before inspection.")]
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
        if (watchExpressions is { Length: > 0 } && watchExpressions.Any(expression => !string.IsNullOrWhiteSpace(expression)))
        {
            includeKeys.Add("watch"); // expressions to evaluate are a request for the watch section
        }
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
                    state = await WaitWhileRunningAsync(connection, session, state, eventCursor, settleTimeoutMilliseconds, ct);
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
            cancellationToken, includeContext: includeContext);
    }

    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "debug_wait_for_break", Title = "Debug Wait For Break", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Waits through session events for a debugger stop and requested frame readiness; never starts, resumes, steps, or cancels execution. Start/continue first unless paused. Omit include for callStack (maxFrames defaults to 2; hasMore marks omitted frames); [] returns state only. Sections: callStack, locals, watch, breakpoints, threads, parallelStacks, parallelWatch, modules. Locals are opt-in; use watchExpressions with watch for targeted values. Frame indexes are 1-based; threadId alone selects its frame 1. Inspection preserves selection. Readiness timeout preserves paused state, unavailable sections and inspectionStatus/inspectionMessage. Caller pause guards never refresh. dbgModalBlock returns dialogs without inspection: use dialog_respond, then debug_status. Modules report symbols once paused at process/session scope. Returns state and requested sections, expression-keyed values, process-grouped modules, inherited identical child states, solution-relative frame paths and explicit indexes. includeContext adds identity; no compact argument.")]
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
        [Description("Thread ID from debug_get_threads; requires break mode. Defaults stackFrame to this thread's frame 1; preserves selection.")]
        int? threadId = null,
        [Description("Options for include: ['modules']: optional processId, case-insensitive name/path substring, and includeSymbolLoadInformation. Omit to list all Concord modules without search diagnostics. Ignored unless modules is included.")]
        ModuleListRequest? moduleOptions = null,
        CancellationToken cancellationToken = default,
        [Description("Optional opaque stopId from debug_status/debug_snapshot. Rejects stale context before inspection.")]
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
            cancellationToken, includeContext: includeContext);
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

        // Pin a snapshot to the observed pause, including untargeted inspection.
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

        var modules = includeKeys.Contains("modules")
            ? await connection.ModuleListAsync(moduleOptions ?? new ModuleListRequest(), cancellationToken)
            : null;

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
    [McpServerTool(Name = "debug_eval_many", Title = "Debug Eval Many", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Evaluates targeted expressions in one pinned pause/frame instead of fetching all locals. Requires break mode. Omit threadId/stackFrame for the selected frame; stackFrame is 1-based, and threadId alone selects its frame 1. Preserves selection; explicit selectors/guards never fall back to unguarded inspection. Returns expression-keyed debugger strings, $preview objects and $error failures; duplicate/unnamed expressions retain arrays. Successful results omit debugger state.")]
    public Task<ToolResponse<DebugEvalManyResult>> DebugEvalMany(
        [Description("Required non-empty array of debugger expressions, evaluated in one pause and frame.")]
        string[] expressions,
        int timeoutMilliseconds = 5000,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        [Description(InspectionFrameDescription)]
        int? stackFrame = null,
        [Description("Thread ID from debug_get_threads; requires break mode. Defaults stackFrame to this thread's frame 1; preserves selection.")]
        int? threadId = null,
        CancellationToken cancellationToken = default,
        [Description("Optional opaque stopId from debug_status/debug_snapshot. Rejects stale context before inspection.")]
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
                var inspection = await InspectDebugFrameAsync(connection, new DebugFrameInspectionRequest
                {
                    ThreadId = threadId, StackFrame = stackFrame ?? (threadId.HasValue ? 1 : 0), ExpectedStopId = expectedStopId,
                    ExpectedGeneration = expectedGeneration, Expressions = normalizedExpressions, TimeoutMilliseconds = timeoutMilliseconds
                }, ct);
                return new DebugEvalManyResult(inspection.State, inspection.Results, inspection.Context);
            },
            cancellationToken);
    }

    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "debug_start_without_debugging", Title = "Debug Start Without Debugging", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Starts the current startup project without debugging. Returns observed launched process ID(s) when available; otherwise reports launched/processIdUnavailable explicitly.")]
    public Task<ToolResponse<DebuggerStateInfo>> DebugStartWithoutDebugging(string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) =>
        DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            static (connection, ct) => connection.DebugStartWithoutDebuggingAsync(ct),
            cancellationToken);

    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "debug_restart", Title = "Debug Restart", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Stops the active debug session and starts the startup project again. Refused for a session started by debug_attach or test_debug. Returns state with mode, breakReason, outcome, pause identity, event cursor and explicit modal/pending outcomes.")]
    public Task<ToolResponse<DebuggerStateInfo>> DebugRestart(string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) =>
        DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            static (connection, ct) => connection.DebugRestartAsync(ct),
            cancellationToken);

    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "debug_attach", Title = "Debug Attach", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Attaches the Visual Studio debugger to a local process by id or name, or to a process on a remote debugger transport (SSH/WSL/Docker/etc.) when transport is set. Returns attached process identity and observed debugger state; process IDs use id inside the process object.")]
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
    [Description("Lists debugger threads for the current debug program. Returns thread entries with id/name and isCurrent only when true.")]
    public Task<ToolResponse<DebugThreadListResult>> DebugGetThreads(string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) =>
        DispatchValueAsync(sessionId, solutionName, solutionPath, static (connection, ct) => connection.DebugGetThreadsAsync(ct), cancellationToken);

    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "debug_set_variable", Title = "Debug Set Variable", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Assigns a debugger variable through expression evaluation; assignment side effects persist. Preserves thread/frame selection. stackFrame is 1-based; omit both selectors for the selected frame, or supply threadId to default to its frame 1 (requires break mode). Returns verified value, or $unavailable if assignment completed but verification was unavailable.")]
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
        }, cancellationToken);
    }

    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "watch_add", Title = "Watch Add", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Saves and evaluates a watch expression without binding it to a frame; later watch_list calls use their own context. Preserves selection. stackFrame is 1-based; omit selectors for the selected frame, or supply threadId for its frame 1 (requires break mode). expectedStopId/expectedGeneration atomically guard the pause without fallback; includeContext adds identity. Returns evaluated value, $preview for objects, or $unavailable when saved but unevaluable. Save failure is an MCP error.")]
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
        }, cancellationToken, includeContext: includeContext);
    }

    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "watch_remove", Title = "Watch Remove", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Removes a debugger watch by expression text if supported by the VSIX debugger. Pass expression, not an id. Returns true on success; failures set MCP isError with a message.")]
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
    [Description("Evaluates saved watches without changing expressions or thread/frame selection. stackFrame is 1-based; omit selectors for the selected frame, or supply threadId for its frame 1 (requires break mode). expectedStopId/expectedGeneration atomically guard the pause without fallback; includeContext adds identity. Returns expression-keyed debugger strings, $preview objects and $error failures; duplicate/unnamed expressions retain arrays. Distinct state/context observations remain explicit.")]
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
            cancellationToken, includeContext: includeContext);
    }

    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "thread_switch", Title = "Thread Switch", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Switches the active debugger thread. Returns true on success; failures set MCP isError with a message.")]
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
    [Description("Freezes or thaws a debugger thread if supported by the debug engine. Returns true on success; failures set MCP isError with a message.")]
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
    [Description("Returns the call stack for a debugger thread if supported by the debug engine. Returns ordered frames with function/location and explicit 1-based index when available. hasMore appears when true; inspection/thread identity remains where applicable.")]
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
    [Description("Lists processes currently being debugged by Visual Studio. Returns the process array directly with id/name, optional transport/user information and isBeingDebugged only when true.")]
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
    [Description("Lists local processes visible to Visual Studio for debugger attach. Returns an array with id/name, optional user information, and isBeingDebugged when true.")]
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
    [Description("Detaches the Visual Studio debugger from a debugged process by id or name. Returns true on success; failures set MCP isError with a message.")]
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
    [Description("Terminates a debugged process by id or name if supported by the debug engine. Returns true on success; failures set MCP isError with a message.")]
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
    [Description("Executes statement (not expression) through the VSIX Immediate evaluator. Preserves thread/frame selection; statement side effects persist. stackFrame is 1-based; omit selectors for the selected frame, or supply threadId for its frame 1 (requires break mode). Requires VSIX debugger support. Returns Immediate output string.")]
    public Task<ToolResponse<ImmediateExecuteResult>> ImmediateExecute(
        [Description("Immediate-window text to execute. Use the argument name statement, not expression.")]
        string? statement = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        int? stackFrame = null,
        [Description("Thread ID from debug_get_threads; requires break mode. Defaults stackFrame to this thread's frame 1; preserves selection.")]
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
        }, cancellationToken);
    }

    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "exception_settings_get", Title = "Exception Settings Get", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Returns debugger exception settings if supported by the VSIX debugger. Returns settings keyed by exception name; duplicate names retain their full list and group identity.")]
    public Task<ToolResponse<ExceptionSettingsResult>> ExceptionSettingsGet(string? exceptionName = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default)
    {
        var request = new ExceptionSettingsRequest { ExceptionName = exceptionName };
        return DispatchValueAsync(sessionId, solutionName, solutionPath, (connection, ct) => connection.ExceptionSettingsGetAsync(request, ct), cancellationToken);
    }

    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "exception_settings_set", Title = "Exception Settings Set", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Sets debugger exception settings if supported by the VSIX debugger. Pass breakOnThrown for thrown-exception behavior. Returns true on success; failures set MCP isError with a message.")]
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
    [Description("Returns parallel stack information when the active Visual Studio debug engine exposes it. Returns threads grouped by ID/name, each containing frames; shared thread metadata appears once.")]
    public Task<ToolResponse<ParallelStacksResult>> ParallelStacks(string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) =>
        DispatchValueAsync(sessionId, solutionName, solutionPath, static (connection, ct) => connection.ParallelStacksAsync(ct), cancellationToken);

    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "parallel_watch", Title = "Parallel Watch", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Returns parallel watch expressions when the active Visual Studio debug engine exposes them. Returns expression-keyed debugger strings, $preview objects and $error failures; duplicate/unnamed expressions retain arrays. Distinct state/context observations remain explicit.")]
    public Task<ToolResponse<ParallelWatchResult>> ParallelWatch(string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) =>
        DispatchValueAsync(sessionId, solutionName, solutionPath, static (connection, ct) => connection.ParallelWatchAsync(ct), cancellationToken);

    [BrokerToolMetadata(BrokerToolCategory.Test, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "test_debug", Title = "Test Debug", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Debugs selected tests with an idle debugger. Attaches only to a verified owned runner testhost; failed setup cleans owned processes. VSTest may pause in DebuggerBreakpoint.WaitForDebugger/Break: confirm that stack before continuing once to the intended test breakpoint. No implicit fallback or replay after timeout. The CLI backend returns outcome=attached, the processId of the test host and the next step in metadata.nextActions; a failed attachment returns its launch diagnostics. Test Explorer returns an accepted runId: check debugger state to confirm attachment.")]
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
                cancellationToken);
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
