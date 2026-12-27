namespace NetVsMcp.E2E.Infrastructure.Tools;

/// <summary>Calls <c>breakpoint_diagnostics</c>.</summary>
internal sealed class BreakpointDiagnostics(
    Number? offset = null,
    Number? maxItems = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "breakpoint_diagnostics",
        ("offset", offset),
        ("maxItems", maxItems),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>breakpoint_enable</c>.</summary>
internal sealed class BreakpointEnable(
    bool enabled,
    string? name = null,
    string? documentPath = null,
    Number? line = null,
    bool? continueExecution = null,
    Number? settleTimeoutMilliseconds = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "breakpoint_enable",
        ("enabled", enabled),
        ("name", name),
        ("documentPath", documentPath),
        ("line", line),
        ("continueExecution", continueExecution),
        ("settleTimeoutMilliseconds", settleTimeoutMilliseconds),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>breakpoint_group_enable</c>.</summary>
internal sealed class BreakpointGroupEnable(
    string groupName,
    bool enabled,
    bool? continueExecution = null,
    Number? settleTimeoutMilliseconds = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "breakpoint_group_enable",
        ("groupName", groupName),
        ("enabled", enabled),
        ("continueExecution", continueExecution),
        ("settleTimeoutMilliseconds", settleTimeoutMilliseconds),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>breakpoint_group_list</c>.</summary>
internal sealed class BreakpointGroupList(
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null,
    string? groupName = null)
    : ToolCall(
        "breakpoint_group_list",
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath),
        ("groupName", groupName));

/// <summary>Calls <c>breakpoint_group_remove</c>.</summary>
internal sealed class BreakpointGroupRemove(
    string groupName,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "breakpoint_group_remove",
        ("groupName", groupName),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>breakpoint_list</c>.</summary>
internal sealed class BreakpointList(string? sessionId = null, string? solutionName = null, string? solutionPath = null)
    : ToolCall(
        "breakpoint_list",
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>breakpoint_remove</c>.</summary>
internal sealed class BreakpointRemove(
    string? name = null,
    string? documentPath = null,
    Number? line = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "breakpoint_remove",
        ("name", name),
        ("documentPath", documentPath),
        ("line", line),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>breakpoint_set</c>.</summary>
internal sealed class BreakpointSet(
    string documentPath,
    Number line,
    Number? column = null,
    string? condition = null,
    string? action = null,
    string? actionMessage = null,
    bool? continueAfterAction = null,
    Number? hitCount = null,
    string? hitCountType = null,
    string? dependsOnBreakpointName = null,
    string? groupName = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "breakpoint_set",
        ("documentPath", documentPath),
        ("line", line),
        ("column", column),
        ("condition", condition),
        ("action", action),
        ("actionMessage", actionMessage),
        ("continueAfterAction", continueAfterAction),
        ("hitCount", hitCount),
        ("hitCountType", hitCountType),
        ("dependsOnBreakpointName", dependsOnBreakpointName),
        ("groupName", groupName),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>tracepoint_data</c>.</summary>
internal sealed class TracepointData(
    string? name = null,
    Number? afterSequence = null,
    Number? maxRecords = null,
    string? session = null,
    string? groupName = null,
    string? documentPath = null,
    Number? line = null)
    : ToolCall(
        "tracepoint_data",
        ("name", name),
        ("afterSequence", afterSequence),
        ("maxRecords", maxRecords),
        ("session", session),
        ("groupName", groupName),
        ("documentPath", documentPath),
        ("line", line));

/// <summary>Calls <c>tracepoint_data_clear</c>.</summary>
internal sealed class TracepointDataClear(
    string? name = null,
    bool? all = null,
    string? session = null,
    string? groupName = null,
    string? documentPath = null,
    Number? line = null)
    : ToolCall(
        "tracepoint_data_clear",
        ("name", name),
        ("all", all),
        ("session", session),
        ("groupName", groupName),
        ("documentPath", documentPath),
        ("line", line));

/// <summary>Calls <c>tracepoint_remove</c>.</summary>
internal sealed class TracepointRemove(
    string? name = null,
    string? groupName = null,
    string? filePath = null,
    string? session = null)
    : ToolCall(
        "tracepoint_remove",
        ("name", name),
        ("groupName", groupName),
        ("filePath", filePath),
        ("session", session));

/// <summary>Calls <c>tracepoint_set</c>.</summary>
internal sealed class TracepointSet(
    string documentPath,
    Number line,
    string message,
    string? filePath = null,
    string? groupName = null,
    string? condition = null,
    Number? column = null,
    Number? hitCount = null,
    string? hitCountType = null,
    string? session = null)
    : ToolCall(
        "tracepoint_set",
        ("documentPath", documentPath),
        ("line", line),
        ("message", message),
        ("filePath", filePath),
        ("groupName", groupName),
        ("condition", condition),
        ("column", column),
        ("hitCount", hitCount),
        ("hitCountType", hitCountType),
        ("session", session));
