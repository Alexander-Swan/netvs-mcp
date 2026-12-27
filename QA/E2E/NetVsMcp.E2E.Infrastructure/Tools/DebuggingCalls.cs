namespace NetVsMcp.E2E.Infrastructure.Tools;

/// <summary>Calls <c>debug_attach</c>.</summary>
internal sealed class DebugAttach(
    Number? processId = null,
    string? processName = null,
    string? transport = null,
    string? transportQualifier = null,
    string? engine = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "debug_attach",
        ("processId", processId),
        ("processName", processName),
        ("transport", transport),
        ("transportQualifier", transportQualifier),
        ("engine", engine),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>debug_break</c>.</summary>
internal sealed class DebugBreak(string? sessionId = null, string? solutionName = null, string? solutionPath = null)
    : ToolCall("debug_break", ("sessionId", sessionId), ("solutionName", solutionName), ("solutionPath", solutionPath));

/// <summary>Calls <c>debug_continue</c>.</summary>
internal sealed class DebugContinue(
    Number? timeoutSeconds = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "debug_continue",
        ("timeoutSeconds", timeoutSeconds),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>debug_eval_many</c>.</summary>
internal sealed class DebugEvalMany(
    string[] expressions,
    Number? timeoutMilliseconds = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null,
    Number? stackFrame = null,
    Number? threadId = null,
    string? expectedStopId = null,
    Number? expectedGeneration = null)
    : ToolCall(
        "debug_eval_many",
        ("expressions", expressions),
        ("timeoutMilliseconds", timeoutMilliseconds),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath),
        ("stackFrame", stackFrame),
        ("threadId", threadId),
        ("expectedStopId", expectedStopId),
        ("expectedGeneration", expectedGeneration));

/// <summary>Calls <c>debug_evaluate</c>.</summary>
internal sealed class DebugEvaluate(
    string expression,
    Number? timeoutMilliseconds = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null,
    Number? stackFrame = null,
    Number? threadId = null,
    string? expectedStopId = null,
    Number? expectedGeneration = null,
    bool? includeContext = null)
    : ToolCall(
        "debug_evaluate",
        ("expression", expression),
        ("timeoutMilliseconds", timeoutMilliseconds),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath),
        ("stackFrame", stackFrame),
        ("threadId", threadId),
        ("expectedStopId", expectedStopId),
        ("expectedGeneration", expectedGeneration),
        ("includeContext", includeContext));

/// <summary>Calls <c>debug_exception</c>.</summary>
internal sealed class DebugException(
    string expectedStopId,
    Number expectedGeneration,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "debug_exception",
        ("expectedStopId", expectedStopId),
        ("expectedGeneration", expectedGeneration),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>debug_expand</c>.</summary>
internal sealed class DebugExpand(
    string expression,
    string expectedStopId,
    Number expectedGeneration,
    object? memberPath = null,
    Number? childOffset = null,
    Number? maxChildren = null,
    Number? maxDepth = null,
    Number? maxNodes = null,
    Number? maxValueCharacters = null,
    Number? budgetMilliseconds = null,
    bool? allowFunctionEvaluation = null,
    Number? stackFrame = null,
    Number? threadId = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null,
    bool? includeContext = null)
    : ToolCall(
        "debug_expand",
        ("expression", expression),
        ("expectedStopId", expectedStopId),
        ("expectedGeneration", expectedGeneration),
        ("memberPath", memberPath),
        ("childOffset", childOffset),
        ("maxChildren", maxChildren),
        ("maxDepth", maxDepth),
        ("maxNodes", maxNodes),
        ("maxValueCharacters", maxValueCharacters),
        ("budgetMilliseconds", budgetMilliseconds),
        ("allowFunctionEvaluation", allowFunctionEvaluation),
        ("stackFrame", stackFrame),
        ("threadId", threadId),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath),
        ("includeContext", includeContext));

/// <summary>Calls <c>debug_get_callstack</c>.</summary>
internal sealed class DebugGetCallstack(
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null,
    Number? maxFrames = null,
    string? expectedStopId = null,
    Number? expectedGeneration = null,
    Number? threadId = null)
    : ToolCall(
        "debug_get_callstack",
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath),
        ("maxFrames", maxFrames),
        ("expectedStopId", expectedStopId),
        ("expectedGeneration", expectedGeneration),
        ("threadId", threadId));

/// <summary>Calls <c>debug_get_locals</c>.</summary>
internal sealed class DebugGetLocals(
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null,
    Number? stackFrame = null,
    Number? threadId = null,
    string? expectedStopId = null,
    Number? expectedGeneration = null)
    : ToolCall(
        "debug_get_locals",
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath),
        ("stackFrame", stackFrame),
        ("threadId", threadId),
        ("expectedStopId", expectedStopId),
        ("expectedGeneration", expectedGeneration));

/// <summary>Calls <c>debug_get_mode</c>.</summary>
internal sealed class DebugGetMode(string? sessionId = null, string? solutionName = null, string? solutionPath = null)
    : ToolCall(
        "debug_get_mode",
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>debug_get_threads</c>.</summary>
internal sealed class DebugGetThreads(
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "debug_get_threads",
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>debug_hot_reload_apply</c>.</summary>
internal sealed class DebugHotReloadApply(
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "debug_hot_reload_apply",
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>debug_restart</c>.</summary>
internal sealed class DebugRestart(string? sessionId = null, string? solutionName = null, string? solutionPath = null)
    : ToolCall(
        "debug_restart",
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>debug_run_to</c>.</summary>
internal sealed class DebugRunTo(
    string documentPath,
    Number line,
    string expectedStopId,
    Number expectedGeneration,
    Number expectedProcessId,
    Number? column = null,
    Number? timeoutSeconds = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "debug_run_to",
        ("documentPath", documentPath),
        ("line", line),
        ("expectedStopId", expectedStopId),
        ("expectedGeneration", expectedGeneration),
        ("expectedProcessId", expectedProcessId),
        ("column", column),
        ("timeoutSeconds", timeoutSeconds),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>debug_select_frame</c>.</summary>
internal sealed class DebugSelectFrame(
    Number frameIndex,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "debug_select_frame",
        ("frameIndex", frameIndex),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>debug_set_variable</c>.</summary>
internal sealed class DebugSetVariable(
    string name,
    string value,
    Number? timeoutMilliseconds = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null,
    Number? stackFrame = null,
    Number? threadId = null)
    : ToolCall(
        "debug_set_variable",
        ("name", name),
        ("value", value),
        ("timeoutMilliseconds", timeoutMilliseconds),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath),
        ("stackFrame", stackFrame),
        ("threadId", threadId));

/// <summary>Calls <c>debug_snapshot</c>.</summary>
internal sealed class DebugSnapshot(
    string? action = null,
    string[]? include = null,
    Number? settleTimeoutMilliseconds = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null,
    string[]? watchExpressions = null,
    Number? maxFrames = null,
    Number? stackFrame = null,
    Number? threadId = null,
    object? moduleOptions = null,
    string? expectedStopId = null,
    Number? expectedGeneration = null,
    bool? includeContext = null)
    : ToolCall(
        "debug_snapshot",
        ("action", action),
        ("include", include),
        ("settleTimeoutMilliseconds", settleTimeoutMilliseconds),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath),
        ("watchExpressions", watchExpressions),
        ("maxFrames", maxFrames),
        ("stackFrame", stackFrame),
        ("threadId", threadId),
        ("moduleOptions", moduleOptions),
        ("expectedStopId", expectedStopId),
        ("expectedGeneration", expectedGeneration),
        ("includeContext", includeContext));

/// <summary>Calls <c>debug_source_evidence</c>.</summary>
internal sealed class DebugSourceEvidence(
    string expectedStopId,
    Number expectedGeneration,
    Number expectedProcessId,
    Number? threadId = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null,
    bool? includeChecksums = null)
    : ToolCall(
        "debug_source_evidence",
        ("expectedStopId", expectedStopId),
        ("expectedGeneration", expectedGeneration),
        ("expectedProcessId", expectedProcessId),
        ("threadId", threadId),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath),
        ("includeChecksums", includeChecksums));

/// <summary>Calls <c>debug_start</c>.</summary>
internal sealed class DebugStart(string? sessionId = null, string? solutionName = null, string? solutionPath = null)
    : ToolCall("debug_start", ("sessionId", sessionId), ("solutionName", solutionName), ("solutionPath", solutionPath));

/// <summary>Calls <c>debug_start_without_debugging</c>.</summary>
internal sealed class DebugStartWithoutDebugging(
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "debug_start_without_debugging",
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>debug_status</c>.</summary>
internal sealed class DebugStatus(
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null,
    string? operationId = null)
    : ToolCall(
        "debug_status",
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath),
        ("operationId", operationId));

/// <summary>Calls <c>debug_step</c>.</summary>
internal sealed class DebugStep(
    string? stepKind = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "debug_step",
        ("stepKind", stepKind),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>debug_stop</c>.</summary>
internal sealed class DebugStop(string? sessionId = null, string? solutionName = null, string? solutionPath = null)
    : ToolCall("debug_stop", ("sessionId", sessionId), ("solutionName", solutionName), ("solutionPath", solutionPath));

/// <summary>Calls <c>debug_wait_for_break</c>.</summary>
internal sealed class DebugWaitForBreak(
    Number? timeoutSeconds = null,
    string[]? include = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null,
    string[]? watchExpressions = null,
    Number? maxFrames = null,
    Number? stackFrame = null,
    Number? threadId = null,
    object? moduleOptions = null,
    string? expectedStopId = null,
    Number? expectedGeneration = null,
    bool? includeContext = null)
    : ToolCall(
        "debug_wait_for_break",
        ("timeoutSeconds", timeoutSeconds),
        ("include", include),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath),
        ("watchExpressions", watchExpressions),
        ("maxFrames", maxFrames),
        ("stackFrame", stackFrame),
        ("threadId", threadId),
        ("moduleOptions", moduleOptions),
        ("expectedStopId", expectedStopId),
        ("expectedGeneration", expectedGeneration),
        ("includeContext", includeContext));

/// <summary>Calls <c>exception_settings_get</c>.</summary>
internal sealed class ExceptionSettingsGet(
    string? exceptionName = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "exception_settings_get",
        ("exceptionName", exceptionName),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>exception_settings_set</c>.</summary>
internal sealed class ExceptionSettingsSet(
    string exceptionName,
    bool breakOnThrown,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "exception_settings_set",
        ("exceptionName", exceptionName),
        ("breakOnThrown", breakOnThrown),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>immediate_execute</c>.</summary>
internal sealed class ImmediateExecute(
    string? statement = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null,
    Number? stackFrame = null,
    Number? threadId = null)
    : ToolCall(
        "immediate_execute",
        ("statement", statement),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath),
        ("stackFrame", stackFrame),
        ("threadId", threadId));

/// <summary>Calls <c>module_list</c>.</summary>
internal sealed class ModuleList(
    Number? processId = null,
    string? name = null,
    bool? includeSymbolLoadInformation = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null,
    Number? offset = null,
    Number? maxItems = null)
    : ToolCall(
        "module_list",
        ("processId", processId),
        ("name", name),
        ("includeSymbolLoadInformation", includeSymbolLoadInformation),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath),
        ("offset", offset),
        ("maxItems", maxItems));

/// <summary>Calls <c>parallel_stacks</c>.</summary>
internal sealed class ParallelStacks(string? sessionId = null, string? solutionName = null, string? solutionPath = null)
    : ToolCall(
        "parallel_stacks",
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>parallel_watch</c>.</summary>
internal sealed class ParallelWatch(string? sessionId = null, string? solutionName = null, string? solutionPath = null)
    : ToolCall(
        "parallel_watch",
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>process_detach</c>.</summary>
internal sealed class ProcessDetach(
    Number? processId = null,
    string? processName = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "process_detach",
        ("processId", processId),
        ("processName", processName),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>process_list_debugged</c>.</summary>
internal sealed class ProcessListDebugged(
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "process_list_debugged",
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>process_list_local</c>.</summary>
internal sealed class ProcessListLocal(
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "process_list_local",
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>process_terminate</c>.</summary>
internal sealed class ProcessTerminate(
    Number? processId = null,
    string? processName = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "process_terminate",
        ("processId", processId),
        ("processName", processName),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>thread_get_callstack</c>.</summary>
internal sealed class ThreadGetCallstack(
    Number threadId,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "thread_get_callstack",
        ("threadId", threadId),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>thread_set_frozen</c>.</summary>
internal sealed class ThreadSetFrozen(
    Number threadId,
    bool frozen,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "thread_set_frozen",
        ("threadId", threadId),
        ("frozen", frozen),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>thread_switch</c>.</summary>
internal sealed class ThreadSwitch(
    Number threadId,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "thread_switch",
        ("threadId", threadId),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>watch_add</c>.</summary>
internal sealed class WatchAdd(
    string expression,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null,
    Number? stackFrame = null,
    Number? threadId = null,
    string? expectedStopId = null,
    Number? expectedGeneration = null,
    bool? includeContext = null)
    : ToolCall(
        "watch_add",
        ("expression", expression),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath),
        ("stackFrame", stackFrame),
        ("threadId", threadId),
        ("expectedStopId", expectedStopId),
        ("expectedGeneration", expectedGeneration),
        ("includeContext", includeContext));

/// <summary>Calls <c>watch_list</c>.</summary>
internal sealed class WatchList(
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null,
    Number? stackFrame = null,
    Number? threadId = null,
    string? expectedStopId = null,
    Number? expectedGeneration = null,
    bool? includeContext = null)
    : ToolCall(
        "watch_list",
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath),
        ("stackFrame", stackFrame),
        ("threadId", threadId),
        ("expectedStopId", expectedStopId),
        ("expectedGeneration", expectedGeneration),
        ("includeContext", includeContext));

/// <summary>Calls <c>watch_remove</c>.</summary>
internal sealed class WatchRemove(
    string expression,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "watch_remove",
        ("expression", expression),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));
