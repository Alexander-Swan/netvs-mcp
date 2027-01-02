using System;
using System.Collections.Generic;
using System.Text.Json;
using EnvDTE;
using Microsoft.VisualStudio.Shell;
using NetVsMcp.Vsix.Capabilities.Debugging.Breakpoints;
using NetVsMcp.Vsix.Capabilities.Debugging.Services;
using DebugStepKind = NetVsMcp.Vsix.Capabilities.Debugging.Services.DebugStepKind;
using ErrorListItemInfo = NetVsMcp.Vsix.Capabilities.Build.ErrorListItemInfo;

namespace NetVsMcp.Vsix.Capabilities.Debugging.Models;

internal sealed class DebuggerStateInfo
{
    public DebuggerStateInfo(string mode, string? breakReason = null, string? outcome = null,
        long? generation = null, string? stopId = null, long? executionSequence = null, IReadOnlyList<int>? launchedProcessIds = null,
        NetVsMcp.Contracts.Build.BuildDiagnosticsCapture? buildErrors = null, string? hotReload = null)
    {
        Mode = mode;
        BreakReason = breakReason;
        Outcome = outcome;
        Generation = generation;
        StopId = stopId;
        ExecutionSequence = executionSequence;
        LaunchedProcessIds = launchedProcessIds;
        BuildErrors = buildErrors;
        HotReload = hotReload;
    }

    public string Mode { get; }
    public string? BreakReason { get; }
    public string? Outcome { get; }
    public long? Generation { get; }
    public string? StopId { get; }
    public long? ExecutionSequence { get; }
    public IReadOnlyList<int>? LaunchedProcessIds { get; }
    public NetVsMcp.Contracts.Build.BuildDiagnosticsCapture? BuildErrors { get; }
    public string? HotReload { get; }
}

internal static class DebuggerBreakReason
{
    // Read only for the current pause; LastBreakReason must not leak into running/design states.
    public static string? Read(dbgDebugMode mode, Func<dbgEventReason> readReason)
    {
        if (mode != dbgDebugMode.dbgBreakMode)
            return null;

        try
        {
            return readReason() switch
            {
                dbgEventReason.dbgEventReasonBreakpoint => "breakpoint",
                dbgEventReason.dbgEventReasonStep => "stepCompleted",
                dbgEventReason.dbgEventReasonExceptionThrown => "exception",
                dbgEventReason.dbgEventReasonExceptionNotHandled => "exception",
                dbgEventReason.dbgEventReasonUserBreak => "manualPause",
                dbgEventReason.dbgEventReasonNone => "unknown",
                _ => "other"
            };
        }
        catch (System.Runtime.InteropServices.COMException)
        {
            // Some engines cannot provide a reason. Status inspection should still succeed.
            return "unknown";
        }
        catch (NotImplementedException)
        {
            return "unknown";
        }
    }
}

internal sealed class HotReloadApplyResult
{
    public HotReloadApplyResult(bool success, string message, IReadOnlyCollection<ErrorListItemInfo> errors)
    {
        Success = success;
        Message = message;
        Errors = errors;
    }

    public bool Success { get; }
    public string Message { get; }
    public IReadOnlyCollection<ErrorListItemInfo> Errors { get; }
}

internal sealed class DebugStepRequest
{
    public DebugStepKind StepKind { get; set; } = DebugStepKind.Over;
}

internal sealed class DebuggedProcessInfo
{
    public DebuggedProcessInfo(int processId, string name, string transport, string userName)
    {
        ProcessId = processId;
        Name = name;
        Transport = transport;
        UserName = userName;
    }

    public int ProcessId { get; }
    public string Name { get; }
    public string Transport { get; }
    public string UserName { get; }

    public static DebuggedProcessInfo FromProcess(Process process, string? transportName = null)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        var userName = string.Empty;
        if (process is EnvDTE90.Process3 process3)
        {
            userName = process3.UserName ?? string.Empty;
        }

        return new DebuggedProcessInfo(
            process.ProcessID,
            process.Name ?? string.Empty,
            transportName ?? string.Empty,
            userName);
    }
}

internal sealed class DebuggedProcessListResult
{
    public DebuggedProcessListResult(IReadOnlyCollection<DebuggedProcessInfo> processes)
    {
        Processes = processes;
    }

    public IReadOnlyCollection<DebuggedProcessInfo> Processes { get; }
}

internal sealed class LocalProcessInfo
{
    public LocalProcessInfo(int processId, string name, string userName, bool isBeingDebugged)
    {
        ProcessId = processId;
        Name = name;
        UserName = userName;
        IsBeingDebugged = isBeingDebugged;
    }

    public int ProcessId { get; }
    public string Name { get; }
    public string UserName { get; }
    public bool IsBeingDebugged { get; }

    public static LocalProcessInfo FromProcess(Process process, bool isBeingDebugged)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        return new LocalProcessInfo(
            process.ProcessID,
            process.Name ?? string.Empty,
            string.Empty,
            isBeingDebugged);
    }
}

internal sealed class LocalProcessListResult
{
    public LocalProcessListResult(IReadOnlyCollection<LocalProcessInfo> processes)
    {
        Processes = processes;
    }

    public IReadOnlyCollection<LocalProcessInfo> Processes { get; }
}

internal sealed class DebugAttachRequest
{
    public int? ProcessId { get; set; }
    public string? ProcessName { get; set; }
    public string? Transport { get; set; }
    public string? TransportQualifier { get; set; }
    public string? Engine { get; set; }
}

internal sealed class DebugAttachResult
{
    public DebugAttachResult(bool success, string? message, DebuggedProcessInfo? process, DebuggerStateInfo? state = null)
    {
        Success = success;
        Message = message;
        Process = process;
        State = state;
    }

    public bool Success { get; }
    public string? Message { get; }
    public DebuggedProcessInfo? Process { get; }
    public DebuggerStateInfo? State { get; }
}

internal sealed class ProcessDetachRequest
{
    public int? ProcessId { get; set; }
    public string? ProcessName { get; set; }
}

internal sealed class ProcessDetachResult
{
    public ProcessDetachResult(bool success, string? message, DebuggedProcessInfo? process, DebuggerStateInfo state)
    {
        Success = success;
        Message = message;
        Process = process;
        State = state;
    }

    public bool Success { get; }
    public string? Message { get; }
    public DebuggedProcessInfo? Process { get; }
    public DebuggerStateInfo State { get; }
}

internal sealed class ProcessTerminateRequest
{
    public int? ProcessId { get; set; }
    public string? ProcessName { get; set; }
}

internal sealed class ProcessTerminateResult
{
    public ProcessTerminateResult(bool success, string? message, DebuggedProcessInfo? process, DebuggerStateInfo state)
    {
        Success = success;
        Message = message;
        Process = process;
        State = state;
    }

    public bool Success { get; }
    public string? Message { get; }
    public DebuggedProcessInfo? Process { get; }
    public DebuggerStateInfo State { get; }
}

internal sealed class BreakpointSetRequest
{
    public string? TracepointFilePath { get; set; }
    public string DocumentPath { get; set; } = string.Empty;
    public int Line { get; set; }
    public int Column { get; set; } = 1;
    public string? Condition { get; set; }
    public string? Action { get; set; }
    public string? ActionMessage { get; set; }
    public bool ContinueAfterAction { get; set; }
    public int? HitCount { get; set; }
    public string? HitCountType { get; set; }
    public string? DependsOnBreakpointName { get; set; }
    public string? GroupName { get; set; }
}

internal sealed class BreakpointRemoveRequest
{
    public string? Name { get; set; }
    public string? DocumentPath { get; set; }
    public int Line { get; set; }
}

internal sealed class BreakpointRemoveResult
{
    public BreakpointRemoveResult(int removed)
    {
        Removed = removed;
    }

    public int Removed { get; }
}

internal sealed class BreakpointEnableRequest
{
    public string? Name { get; set; }
    public string? DocumentPath { get; set; }
    public int Line { get; set; }
    public bool Enabled { get; set; } = true;
}

internal sealed class BreakpointEnableResult
{
    public BreakpointEnableResult(int updated, IReadOnlyCollection<BreakpointInfo> breakpoints)
    {
        Updated = updated;
        Breakpoints = breakpoints;
    }

    public int Updated { get; }
    public IReadOnlyCollection<BreakpointInfo> Breakpoints { get; }
}

internal sealed class BreakpointListResult
{
    public BreakpointListResult(IReadOnlyCollection<BreakpointInfo> breakpoints)
    {
        Breakpoints = breakpoints;
    }

    public IReadOnlyCollection<BreakpointInfo> Breakpoints { get; }
}

internal sealed class BreakpointInfo
{
    public BreakpointInfo(
        string? name,
        string? file,
        int line,
        int column,
        string? functionName,
        string? condition,
        bool enabled,
        string? action = null,
        string? actionMessage = null,
        bool continueAfterAction = false,
        int? hitCount = null,
        string? hitCountType = null,
        string? dependsOnBreakpointName = null,
        string? groupName = null,
        bool? dependencyEnforced = null,
        string? dependencyError = null)
    {
        Name = name;
        File = file;
        Line = line;
        Column = column;
        FunctionName = functionName;
        Condition = condition;
        Enabled = enabled;
        Action = action;
        ActionMessage = actionMessage;
        ContinueAfterAction = continueAfterAction;
        HitCount = hitCount;
        HitCountType = hitCountType;
        DependsOnBreakpointName = dependsOnBreakpointName;
        GroupName = groupName;
        DependencyEnforced = dependencyEnforced;
        DependencyError = dependencyError;
    }

    public string? Name { get; }
    public string? File { get; }
    public int Line { get; }
    public int Column { get; }
    public string? FunctionName { get; }
    public string? Condition { get; }
    public bool Enabled { get; }
    public string? Action { get; }
    public string? ActionMessage { get; }
    public bool ContinueAfterAction { get; }
    public int? HitCount { get; }
    public string? HitCountType { get; }
    public string? DependsOnBreakpointName { get; }
    public string? GroupName { get; }
    public bool? DependencyEnforced { get; }
    // Why the native relationship could not be read; null when it was read.
    public string? DependencyError { get; }

    public static BreakpointInfo FromBreakpoint(Breakpoint breakpoint, BreakpointDependencyReader? dependencies = null)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        var metadata = BreakpointMetadata.FromBreakpoint(breakpoint);
        var dependency = DebuggerCapabilityService.ReadBreakpointDependency(breakpoint, metadata.DependsOnBreakpointName, dependencies);
        return new BreakpointInfo(
            breakpoint.Name,
            breakpoint.File,
            breakpoint.FileLine,
            breakpoint.FileColumn,
            breakpoint.FunctionName,
            breakpoint.Condition,
            breakpoint.Enabled,
            metadata.Action,
            metadata.ActionMessage,
            metadata.ContinueAfterAction,
            metadata.HitCount,
            metadata.HitCountType,
            dependency.Name,
            metadata.GroupName,
            dependency.Enforced,
            dependency.Error);
    }
}

internal sealed class BreakpointMetadata
{
    internal static string? ReadOwnershipTag(Breakpoint breakpoint)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        return TryGetProperty(breakpoint, "Tag")?.ToString();
    }
    private const string TagPrefix = "NetVsMcp:";

    public string? TracepointId { get; set; }
    public string? Action { get; set; }
    public string? ActionMessage { get; set; }
    public bool ContinueAfterAction { get; set; }
    public int? HitCount { get; set; }
    public string? HitCountType { get; set; }
    public string? DependsOnBreakpointName { get; set; }
    public string? GroupName { get; set; }
    public string? TracepointFilePath { get; set; }

    public static BreakpointMetadata FromRequest(BreakpointSetRequest request) =>
        new()
        {
            Action = EmptyToNull(request.Action),
            ActionMessage = EmptyToNull(request.ActionMessage),
            ContinueAfterAction = request.ContinueAfterAction,
            HitCount = request.HitCount,
            HitCountType = EmptyToNull(request.HitCountType),
            DependsOnBreakpointName = EmptyToNull(request.DependsOnBreakpointName),
            GroupName = EmptyToNull(request.GroupName),
            TracepointFilePath = request.TracepointFilePath
        };

    public static BreakpointMetadata FromBreakpoint(Breakpoint breakpoint)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        var metadata = TryReadTag(breakpoint);
        // VS's own hit-count setting wins over the stored request. A breakpoint without a hit-count
        // filter reports neither field instead of the raw enum ("1") and its default target.
        var hitCountType = HitCountTypeName(ReadHitCountType(breakpoint));
        if (hitCountType == "none")
        {
            metadata.HitCount = null;
            metadata.HitCountType = null;
        }
        else
        {
            metadata.HitCount = ReadHitCountTarget(breakpoint) ?? metadata.HitCount;
            metadata.HitCountType = hitCountType ?? metadata.HitCountType;
        }
        var message = breakpoint is EnvDTE80.Breakpoint2 native ? native.Message : TryGetProperty(breakpoint, "Message")?.ToString();
        if (message is not null && message.StartsWith("[NetVsMcp.Trace:", StringComparison.Ordinal) &&
            message.Length >= "[NetVsMcp.Trace:".Length + 33 + "[/NetVsMcp.Trace]".Length &&
            message.EndsWith("[/NetVsMcp.Trace]", StringComparison.Ordinal))
        {
            var id = message.Substring("[NetVsMcp.Trace:".Length, 32);
            var body = "[NetVsMcp.Trace:".Length + 33;
            if (message[body - 1] == ']' && Guid.TryParseExact(id, "N", out _))
            {
                metadata.TracepointId = id;
                if (breakpoint is EnvDTE80.Breakpoint2 settings)
                    metadata.ContinueAfterAction = !settings.BreakWhenHit;
                metadata.ActionMessage = message.Substring(body, message.Length - body - "[/NetVsMcp.Trace]".Length);
                if (metadata.ActionMessage.StartsWith("[NetVsMcp.Context:$PID:$TID]", StringComparison.Ordinal))
                    metadata.ActionMessage = metadata.ActionMessage.Substring("[NetVsMcp.Context:$PID:$TID]".Length);
            }
        }
        if (message is not null && !message.StartsWith("[NetVsMcp.Trace:", StringComparison.Ordinal)) metadata.ActionMessage = message;
        else metadata.ActionMessage ??= message;
        if (breakpoint is EnvDTE80.Breakpoint2 current) metadata.ContinueAfterAction = !current.BreakWhenHit;
        return metadata;
    }

    public void ApplyTo(Breakpoint breakpoint)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        // EnvDTE80.Breakpoint2.Message + BreakWhenHit map directly to VS's native
        // "Print a Message" tracepoint (Message text, BreakWhenHit=false means "and continue").
        if (!string.IsNullOrWhiteSpace(ActionMessage) && breakpoint is EnvDTE80.Breakpoint2 breakpoint2)
        {
            breakpoint2.Message = ActionMessage!;
            breakpoint2.BreakWhenHit = !ContinueAfterAction;
        }

        TrySetProperty(breakpoint, "Tag", TagPrefix + JsonSerializer.Serialize(this));
    }

    private static BreakpointMetadata TryReadTag(Breakpoint breakpoint)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        var tag = TryGetProperty(breakpoint, "Tag")?.ToString();
        if (tag is not { Length: > 0 } nonEmptyTag ||
            !nonEmptyTag.StartsWith(TagPrefix, System.StringComparison.Ordinal))
        {
            return new BreakpointMetadata();
        }

        try
        {
            return JsonSerializer.Deserialize<BreakpointMetadata>(nonEmptyTag.Substring(TagPrefix.Length))
                ?? new BreakpointMetadata();
        }
        catch
        {
            return new BreakpointMetadata();
        }
    }

    private static string? EmptyToNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value;

    // The names breakpoint_set accepts for hitCountType; null when VS reports nothing readable.
    internal static string? HitCountTypeName(object? value)
    {
        if (value is null) return null;
        try
        {
            return (dbgHitCountType)Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture) switch
            {
                dbgHitCountType.dbgHitCountTypeNone => "none",
                dbgHitCountType.dbgHitCountTypeEqual => "equals",
                dbgHitCountType.dbgHitCountTypeGreaterOrEqual => "greaterThanOrEqual",
                dbgHitCountType.dbgHitCountTypeMultiple => "multiple",
                _ => null,
            };
        }
        catch (Exception ex) when (ex is FormatException or InvalidCastException or OverflowException) { return null; }
    }

    private static int? ReadHitCountTarget(Breakpoint breakpoint)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        try { return breakpoint.HitCountTarget; }
        catch { return null; }
    }

    private static object? ReadHitCountType(Breakpoint breakpoint)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        try { return breakpoint.HitCountType; }
        catch { return null; }
    }

    private static object? TryGetProperty(Breakpoint breakpoint, string propertyName)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        try
        {
            // Prefer the native interface for ownership/output metadata; reflection over a
            // base interface or COM proxy need not expose Breakpoint2 members.
            if (propertyName == "Tag" && breakpoint is EnvDTE80.Breakpoint2 native) return native.Tag;
            return breakpoint.GetType().InvokeMember(
                propertyName,
                System.Reflection.BindingFlags.GetProperty,
                null,
                breakpoint,
                null);
        }
        catch
        {
            return null;
        }
    }

    private static void TrySetProperty(Breakpoint breakpoint, string propertyName, object? value)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        try
        {
            if (propertyName == "Tag" && breakpoint is EnvDTE80.Breakpoint2 native)
            {
                native.Tag = value?.ToString();
                return;
            }
            breakpoint.GetType().InvokeMember(
                propertyName,
                System.Reflection.BindingFlags.SetProperty,
                null,
                breakpoint,
                [value]);
        }
        catch
        {
        }
    }
}

internal sealed class CallStackResult
{
    public CallStackResult(DebuggerStateInfo state, IReadOnlyCollection<CallStackFrameInfo> frames, bool hasMore = false, NetVsMcp.Contracts.Debugging.DebugInspectionContext? context = null,
        IReadOnlyCollection<CallStackFrameInfo>? awaitedBy = null)
    {
        State = state;
        Frames = frames;
        HasMore = hasMore;
        Context = context;
        AwaitedBy = awaitedBy;
    }

    public DebuggerStateInfo State { get; }
    public IReadOnlyCollection<CallStackFrameInfo> Frames { get; }
    public bool HasMore { get; }
    public NetVsMcp.Contracts.Debugging.DebugInspectionContext? Context { get; }
    public IReadOnlyCollection<CallStackFrameInfo>? AwaitedBy { get; }
}

internal sealed class CallStackRequest
{
    public int? MaxFrames { get; set; }
}

internal sealed class CallStackFrameInfo
{
    public CallStackFrameInfo(string? functionName, string? file, int line, int column, int? frameIndex = null, bool? isCurrent = null)
    {
        FunctionName = functionName;
        File = file;
        Line = line;
        Column = column;
        FrameIndex = frameIndex;
        IsCurrent = isCurrent;
    }

    public string? FunctionName { get; }
    public string? File { get; }
    public int Line { get; }
    public int Column { get; }

    public int? FrameIndex { get; }
    public bool? IsCurrent { get; }

    public CallStackFrameInfo WithColumn(int column) => new(FunctionName, File, Line, column, FrameIndex, IsCurrent);

    public static CallStackFrameInfo FromStackFrame(StackFrame frame, int? frameIndex = null, bool? isCurrent = null)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        string? file = null;
        var line = 0;
        if (frame is EnvDTE90a.StackFrame2 modern)
        {
            try { file = modern.FileName; }
            catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or NotSupportedException or NotImplementedException) { }
            try { var sourceLine = modern.LineNumber; if (sourceLine <= int.MaxValue) line = (int)sourceLine; }
            catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or NotSupportedException or NotImplementedException) { }
        }
        return new CallStackFrameInfo(
            frame.FunctionName,
            string.IsNullOrWhiteSpace(file) ? null : file,
            line,
            0,
            frameIndex,
            isCurrent);
    }
}

internal sealed class DebugSelectFrameRequest
{
    public int FrameIndex { get; set; }
}

internal sealed class DebugSelectFrameResult(DebuggerStateInfo state, int frameIndex, CallStackFrameInfo frame)
{
    public DebuggerStateInfo State { get; } = state;
    public int FrameIndex { get; } = frameIndex;
    public CallStackFrameInfo Frame { get; } = frame;
}

internal sealed class LocalsResult
{
    public LocalsResult(DebuggerStateInfo state, IReadOnlyCollection<DebugExpressionInfo> locals, NetVsMcp.Contracts.Debugging.DebugInspectionContext? context = null)
    {
        State = state;
        Locals = locals;
        Context = context;
    }

    public DebuggerStateInfo State { get; }
    public IReadOnlyCollection<DebugExpressionInfo> Locals { get; }
    public NetVsMcp.Contracts.Debugging.DebugInspectionContext? Context { get; }
}

internal sealed class DebugFrameInspectionResult(DebuggerStateInfo state, LocalsResult? locals,
    IReadOnlyCollection<EvaluateExpressionResult> results, WatchListResult? watch, CallStackResult? callStack = null,
    NetVsMcp.Contracts.Debugging.DebugExpansionResult? expansion = null, NetVsMcp.Contracts.Debugging.DebugInspectionContext? context = null)
{
    public NetVsMcp.Contracts.Debugging.DebugExpansionResult? Expansion { get; } = expansion;
    public CallStackResult? CallStack { get; } = callStack;
    public DebuggerStateInfo State { get; } = state;
    public LocalsResult? Locals { get; } = locals;
    public IReadOnlyCollection<EvaluateExpressionResult> Results { get; } = results;
    public WatchListResult? Watch { get; } = watch;
    public NetVsMcp.Contracts.Debugging.DebugInspectionContext? Context { get; } = context;
}

internal sealed class EvaluateExpressionRequest
{
    public string Expression { get; set; } = string.Empty;
    public int TimeoutMilliseconds { get; set; } = 5000;
}

internal sealed class EvaluateExpressionResult
{
    public EvaluateExpressionResult(DebuggerStateInfo state, DebugExpressionInfo expression, NetVsMcp.Contracts.Debugging.DebugInspectionContext? context = null)
    {
        State = state;
        Expression = expression;
        Context = context;
    }

    public DebuggerStateInfo State { get; }
    public DebugExpressionInfo Expression { get; }
    public NetVsMcp.Contracts.Debugging.DebugInspectionContext? Context { get; }
}

internal sealed class DebugExpressionInfo
{
    public DebugExpressionInfo(string? name, string? value, string? type, bool isValidValue)
    {
        Name = name;
        Value = value;
        Type = type;
        IsValidValue = isValidValue;
    }

    public string? Name { get; }
    public string? Value { get; }
    public string? Type { get; }
    public bool IsValidValue { get; }

    public static DebugExpressionInfo FromExpression(Expression? expression, string? requestedExpression = null)
    {
        // Framework/native frames can have no evaluation context. DTE returns null
        // instead of an invalid Expression in that case.
        if (expression is null)
            return new DebugExpressionInfo(requestedExpression,
                "Expression evaluation is unavailable in this stack frame. Select a user-code frame from debug_get_callstack or thread_get_callstack and retry with its stackFrame index.",
                null, false);
        ThreadHelper.ThrowIfNotOnUIThread();

        return new DebugExpressionInfo(
            expression.Name,
            expression.Value,
            expression.Type,
            expression.IsValidValue);
    }
}

internal sealed class WatchAddRequest
{
    public string Expression { get; set; } = string.Empty;
}

internal sealed class WatchRemoveRequest
{
    public string Expression { get; set; } = string.Empty;
}

internal sealed class WatchListRequest
{
    public string[]? Expressions { get; set; }
}

internal sealed class WatchOperationResult
{
    public WatchOperationResult(bool supported, bool success, string? message, DebugExpressionInfo? watch, NetVsMcp.Contracts.Debugging.DebugInspectionContext? context = null)
    {
        Supported = supported;
        Success = success;
        Message = message;
        Watch = watch;
        Context = context;
    }

    public bool Supported { get; }
    public bool Success { get; }
    public string? Message { get; }
    public DebugExpressionInfo? Watch { get; }
    public NetVsMcp.Contracts.Debugging.DebugInspectionContext? Context { get; }
}

internal sealed class WatchListResult
{
    public WatchListResult(bool supported, string? message, IReadOnlyCollection<DebugExpressionInfo> watches, NetVsMcp.Contracts.Debugging.DebugInspectionContext? context = null)
    {
        Supported = supported;
        Message = message;
        Watches = watches;
        Context = context;
    }

    public bool Supported { get; }
    public string? Message { get; }
    public IReadOnlyCollection<DebugExpressionInfo> Watches { get; }
    public NetVsMcp.Contracts.Debugging.DebugInspectionContext? Context { get; }
}

internal sealed class DebugThreadInfo
{
    public DebugThreadInfo(int id, string? name, bool isCurrent)
    {
        Id = id;
        Name = name;
        IsCurrent = isCurrent;
    }

    public int Id { get; }
    public string? Name { get; }
    public bool IsCurrent { get; }

    public static DebugThreadInfo FromThread(EnvDTE.Thread thread, EnvDTE.Thread? currentThread)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        return new DebugThreadInfo(
            thread.ID,
            thread.Name,
            currentThread is not null && thread.ID == currentThread.ID);
    }
}

internal sealed class DebugThreadListResult
{
    public DebugThreadListResult(bool supported, string? message, IReadOnlyCollection<DebugThreadInfo> threads)
    {
        Supported = supported;
        Message = message;
        Threads = threads;
    }

    public bool Supported { get; }
    public string? Message { get; }
    public IReadOnlyCollection<DebugThreadInfo> Threads { get; }
}

internal sealed class ThreadSwitchRequest
{
    public int ThreadId { get; set; }
}

internal sealed class DebugSetVariableRequest
{
    public string Name { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public int TimeoutMilliseconds { get; set; } = 5000;
}

internal sealed class DebugSetVariableResult
{
    public DebugSetVariableResult(bool success, string? message, EvaluateExpressionResult? evaluation)
    {
        Success = success;
        Message = message;
        Evaluation = evaluation;
    }

    public bool Success { get; }
    public string? Message { get; }
    public EvaluateExpressionResult? Evaluation { get; }
}

internal sealed class ThreadSetFrozenRequest
{
    public int ThreadId { get; set; }
    public bool Frozen { get; set; }
}

internal sealed class ThreadSwitchResult
{
    public ThreadSwitchResult(bool supported, bool success, string? message, DebugThreadInfo? thread)
    {
        Supported = supported;
        Success = success;
        Message = message;
        Thread = thread;
    }

    public bool Supported { get; }
    public bool Success { get; }
    public string? Message { get; }
    public DebugThreadInfo? Thread { get; }
}

internal sealed class ThreadSetFrozenResult
{
    public ThreadSetFrozenResult(bool supported, bool success, string? message, DebugThreadInfo? thread, bool frozen)
    {
        Supported = supported;
        Success = success;
        Message = message;
        Thread = thread;
        Frozen = frozen;
    }

    public bool Supported { get; }
    public bool Success { get; }
    public string? Message { get; }
    public DebugThreadInfo? Thread { get; }
    public bool Frozen { get; }
}

internal sealed class ThreadCallStackRequest
{
    public int ThreadId { get; set; }
}

internal sealed class ThreadCallStackResult
{
    public ThreadCallStackResult(bool supported, string? message, DebugThreadInfo? thread, IReadOnlyCollection<CallStackFrameInfo> frames,
        IReadOnlyCollection<CallStackFrameInfo>? awaitedBy = null)
    {
        AwaitedBy = awaitedBy;
        Supported = supported;
        Message = message;
        Thread = thread;
        Frames = frames;
    }

    public bool Supported { get; }
    public string? Message { get; }
    public DebugThreadInfo? Thread { get; }
    public IReadOnlyCollection<CallStackFrameInfo> Frames { get; }
    public IReadOnlyCollection<CallStackFrameInfo>? AwaitedBy { get; }
}

internal sealed class ImmediateExecuteRequest
{
    public string Statement { get; set; } = string.Empty;
}

internal sealed class ImmediateExecuteResult
{
    public ImmediateExecuteResult(bool supported, bool success, string? message, string? output)
    {
        Supported = supported;
        Success = success;
        Message = message;
        Output = output;
    }

    public bool Supported { get; }
    public bool Success { get; }
    public string? Message { get; }
    public string? Output { get; }
}

internal sealed class ExceptionSettingsRequest
{
    public string? ExceptionName { get; set; }
    public bool? BreakOnThrown { get; set; }
}

internal sealed class ExceptionSettingInfo
{
    public ExceptionSettingInfo(string? groupName, string? name, bool breakWhenThrown, bool breakWhenUserUnhandled, bool userDefined)
    {
        GroupName = groupName;
        Name = name;
        BreakWhenThrown = breakWhenThrown;
        BreakWhenUserUnhandled = breakWhenUserUnhandled;
        UserDefined = userDefined;
    }

    public string? GroupName { get; }
    public string? Name { get; }
    public bool BreakWhenThrown { get; }
    public bool BreakWhenUserUnhandled { get; }
    public bool UserDefined { get; }
}

internal sealed class ExceptionSettingsResult
{
    public ExceptionSettingsResult(bool supported, bool success, string? message, IReadOnlyCollection<ExceptionSettingInfo>? settings = null)
    {
        Supported = supported;
        Success = success;
        Message = message;
        Settings = settings ?? Array.Empty<ExceptionSettingInfo>();
    }

    public bool Supported { get; }
    public bool Success { get; }
    public string? Message { get; }
    public IReadOnlyCollection<ExceptionSettingInfo> Settings { get; }
}

internal sealed class ParallelStackFrameInfo
{
    public ParallelStackFrameInfo(int threadId, string? threadName, string? functionName, string? file, int line, int column)
    {
        ThreadId = threadId;
        ThreadName = threadName;
        FunctionName = functionName;
        File = file;
        Line = line;
        Column = column;
    }

    public int ThreadId { get; }
    public string? ThreadName { get; }
    public string? FunctionName { get; }
    public string? File { get; }
    public int Line { get; }
    public int Column { get; }
}

internal sealed class ParallelStacksResult
{
    public ParallelStacksResult(bool supported, string? message, IReadOnlyCollection<ParallelStackFrameInfo> frames)
    {
        Supported = supported;
        Message = message;
        Frames = frames;
    }

    public bool Supported { get; }
    public string? Message { get; }
    public IReadOnlyCollection<ParallelStackFrameInfo> Frames { get; }
}

internal sealed class ParallelWatchResult
{
    public ParallelWatchResult(bool supported, string? message, IReadOnlyCollection<DebugExpressionInfo> expressions)
    {
        Supported = supported;
        Message = message;
        Expressions = expressions;
    }

    public bool Supported { get; }
    public string? Message { get; }
    public IReadOnlyCollection<DebugExpressionInfo> Expressions { get; }
}

