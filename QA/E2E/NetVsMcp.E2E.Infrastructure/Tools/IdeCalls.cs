namespace NetVsMcp.E2E.Infrastructure.Tools;

/// <summary>Calls <c>errors_list</c>.</summary>
internal sealed class ErrorsList(
    bool? includeWarnings = null,
    Number? maxItems = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "errors_list",
        ("includeWarnings", includeWarnings),
        ("maxItems", maxItems),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>execute_command</c>.</summary>
internal sealed class ExecuteCommand(
    string commandName,
    string? arguments = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "execute_command",
        ("commandName", commandName),
        ("arguments", arguments),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>get_help</c>.</summary>
internal sealed class GetHelp(
    bool? requiresVisualStudioSession = null,
    string? profile = null,
    string? query = null,
    bool? compact = null)
    : ToolCall(
        "get_help",
        ("requiresVisualStudioSession", requiresVisualStudioSession),
        ("profile", profile),
        ("query", query),
        ("compact", compact));

/// <summary>Calls <c>get_status</c>.</summary>
internal sealed class GetStatus(string? sessionId = null, string? solutionName = null, string? solutionPath = null)
    : ToolCall("get_status", ("sessionId", sessionId), ("solutionName", solutionName), ("solutionPath", solutionPath));

/// <summary>Calls <c>netvs_doctor</c>.</summary>
internal sealed class NetvsDoctor(string? sessionId = null)
    : ToolCall("netvs_doctor", ("sessionId", sessionId));

/// <summary>Calls <c>netvs_get_best_practices</c>.</summary>
internal sealed class NetvsGetBestPractices(string? guide = null, string? file = null)
    : ToolCall("netvs_get_best_practices", ("guide", guide), ("file", file));

/// <summary>Calls <c>output_clear</c>.</summary>
internal sealed class OutputClear(
    string? paneName = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "output_clear",
        ("paneName", paneName),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>output_list_panes</c>.</summary>
internal sealed class OutputListPanes(
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "output_list_panes",
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>output_read</c>.</summary>
internal sealed class OutputRead(
    string? paneName = null,
    Number? maxChars = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "output_read",
        ("paneName", paneName),
        ("maxChars", maxChars),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>output_write</c>.</summary>
internal sealed class OutputWrite(
    string text,
    string? paneName = null,
    bool? activate = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "output_write",
        ("text", text),
        ("paneName", paneName),
        ("activate", activate),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>session_automation_control</c>.</summary>
internal sealed class SessionAutomationControl(string? sessionId = null, bool? paused = null)
    : ToolCall("session_automation_control", ("sessionId", sessionId), ("paused", paused));

/// <summary>Calls <c>task_list_add</c>.</summary>
internal sealed class TaskListAdd(
    string description,
    string? priority = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "task_list_add",
        ("description", description),
        ("priority", priority),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>task_list_get</c>.</summary>
internal sealed class TaskListGet(
    bool? includeCommentTasks = null,
    bool? includeUserTasks = null,
    Number? maxItems = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "task_list_get",
        ("includeCommentTasks", includeCommentTasks),
        ("includeUserTasks", includeUserTasks),
        ("maxItems", maxItems),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>task_list_remove</c>.</summary>
internal sealed class TaskListRemove(
    Number index,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "task_list_remove",
        ("index", index),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>task_list_set_checked</c>.</summary>
internal sealed class TaskListSetChecked(
    Number index,
    bool @checked,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "task_list_set_checked",
        ("index", index),
        ("checked", @checked),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>toolwindow_hide</c>.</summary>
internal sealed class ToolwindowHide(
    string? caption = null,
    string? objectKind = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "toolwindow_hide",
        ("caption", caption),
        ("objectKind", objectKind),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>toolwindow_show</c>.</summary>
internal sealed class ToolwindowShow(
    string? caption = null,
    string? objectKind = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "toolwindow_show",
        ("caption", caption),
        ("objectKind", objectKind),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>vs_close_instance</c>.</summary>
internal sealed class VsCloseInstance(
    string? ownershipToken = null,
    Number? timeoutSeconds = null,
    string? sessionId = null)
    : ToolCall(
        "vs_close_instance",
        ("ownershipToken", ownershipToken),
        ("timeoutSeconds", timeoutSeconds),
        ("sessionId", sessionId));

/// <summary>Calls <c>vs_context_snapshot</c>.</summary>
internal sealed class VsContextSnapshot(
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "vs_context_snapshot",
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>vs_events</c>.</summary>
internal sealed class VsEvents(
    string? epoch = null,
    Number? afterSequence = null,
    Number? timeoutSeconds = null,
    Number? maxItems = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "vs_events",
        ("epoch", epoch),
        ("afterSequence", afterSequence),
        ("timeoutSeconds", timeoutSeconds),
        ("maxItems", maxItems),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>vs_get_logs</c>.</summary>
internal sealed class VsGetLogs(Number? maxFiles = null, Number? maxCharsPerFile = null, string? minLevel = null)
    : ToolCall("vs_get_logs", ("maxFiles", maxFiles), ("maxCharsPerFile", maxCharsPerFile), ("minLevel", minLevel));

/// <summary>Calls <c>vs_get_session</c>.</summary>
internal sealed class VsGetSession(string? sessionId = null, string? solutionName = null, string? solutionPath = null)
    : ToolCall(
        "vs_get_session",
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>vs_get_status</c>.</summary>
internal sealed class VsGetStatus()
    : ToolCall("vs_get_status");

/// <summary>Calls <c>vs_get_usage_summary</c>.</summary>
internal sealed class VsGetUsageSummary(
    string? fromDate = null,
    string? toDate = null,
    string? groupBy = null,
    string? toolName = null,
    string? category = null,
    string? appVersion = null,
    bool? includeFailures = null)
    : ToolCall(
        "vs_get_usage_summary",
        ("fromDate", fromDate),
        ("toDate", toDate),
        ("groupBy", groupBy),
        ("toolName", toolName),
        ("category", category),
        ("appVersion", appVersion),
        ("includeFailures", includeFailures));

/// <summary>Calls <c>vs_launch_instance</c>.</summary>
internal sealed class VsLaunchInstance(
    string? solutionPath = null,
    bool? experimental = null,
    string? edition = null,
    Number? timeoutSeconds = null)
    : ToolCall(
        "vs_launch_instance",
        ("solutionPath", solutionPath),
        ("experimental", experimental),
        ("edition", edition),
        ("timeoutSeconds", timeoutSeconds));

/// <summary>Calls <c>vs_list_sessions</c>.</summary>
internal sealed class VsListSessions()
    : ToolCall("vs_list_sessions");

/// <summary>Calls <c>vs_ping</c>.</summary>
internal sealed class VsPing(string? sessionId = null, string? solutionName = null, string? solutionPath = null)
    : ToolCall("vs_ping", ("sessionId", sessionId), ("solutionName", solutionName), ("solutionPath", solutionPath));

/// <summary>Calls <c>vs_select_session</c>.</summary>
internal sealed class VsSelectSession(
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "vs_select_session",
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>window_activate</c>.</summary>
internal sealed class WindowActivate(
    string? caption = null,
    string? objectKind = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "window_activate",
        ("caption", caption),
        ("objectKind", objectKind),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>window_list</c>.</summary>
internal sealed class WindowList(
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null,
    bool? includeObjectKind = null)
    : ToolCall(
        "window_list",
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath),
        ("includeObjectKind", includeObjectKind));
