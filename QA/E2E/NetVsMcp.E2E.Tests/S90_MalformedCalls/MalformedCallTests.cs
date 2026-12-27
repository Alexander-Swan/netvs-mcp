namespace NetVsMcp.E2E.Tests.S90_MalformedCalls;

/// <summary>
/// Calls without their required arguments, or with a value of the wrong type. Each is rejected with an error that names
/// the parameter, before it changes anything in Visual Studio or on disk.
/// </summary>
public sealed class MalformedCallTests(RunFixture fixture) : QaSuite(fixture)
{
    private static readonly MalformedCall[] Calls =
    [
        Missing("breakpoint_enable", "enabled"),
        Missing("breakpoint_group_enable", "groupName", "enabled"),
        Missing("breakpoint_group_remove", "groupName"),
        Missing("breakpoint_set", "documentPath", "line"),
        Missing("build_configuration_set", "configuration"),
        Missing("build_project", "projectName"),
        Missing("call_hierarchy_get", "documentPath", "line", "column"),
        Missing("code_actions_apply", "documentPath", "line", "column"),
        Missing("code_actions_list", "documentPath", "line", "column"),
        Missing("code_actions_preview", "documentPath", "line", "column", "actionId"),
        Missing("code_actions_revert", "recoveryId"),
        Missing("code_document_symbols", "documentPath"),
        Missing("code_find_references", "documentPath", "line", "column"),
        Missing("code_go_to_definition", "documentPath", "line", "column"),
        Missing("code_go_to_implementation", "documentPath", "line", "column"),
        Missing("code_workspace_symbols", "query"),
        Missing("console_send", "text"),
        Missing("debug_eval_many", "expressions"),
        Missing("debug_evaluate", "expression"),
        Missing("debug_exception", "expectedStopId", "expectedGeneration"),
        Missing("debug_expand", "expression", "expectedStopId", "expectedGeneration"),
        Missing("debug_run_to", "documentPath", "line", "expectedStopId", "expectedGeneration", "expectedProcessId"),
        Missing("debug_select_frame", "frameIndex"),
        Missing("debug_set_variable", "name", "value"),
        Missing("debug_source_evidence", "expectedStopId", "expectedGeneration", "expectedProcessId"),
        Missing("dialog_respond", "dialogId", "buttonId"),
        Missing("document_diagnostics", "path"),
        Missing("document_outline", "documentPath"),
        Missing("editor_find", "query"),
        Missing("exception_settings_set", "exceptionName", "breakOnThrown"),
        Missing("execute_command", "commandName"),
        Missing("find_implementations", "documentPath", "line", "column"),
        Missing("find_in_files", "query"),
        Missing("nuget_install", "projectName", "packageId"),
        Missing("nuget_search", "query"),
        Missing("nuget_uninstall", "projectName", "packageId"),
        Missing("nuget_update", "projectName", "packageId"),
        Missing("output_write", "text"),
        Missing("project_add_file", "projectName", "filePath"),
        Missing("project_add_reference", "projectName", "reference"),
        Missing("project_dependencies", "projectName"),
        Missing("project_info", "projectName"),
        Missing("project_remove_file", "projectName", "filePath"),
        Missing("project_remove_reference", "projectName", "reference"),
        Missing("rename_symbol_apply", "documentPath", "line", "column", "newName"),
        Missing("rename_symbol_preview", "documentPath", "line", "column", "newName"),
        Missing("session_automation_control", "sessionId"),
        Missing("solution_add_project", "projectPath"),
        Missing("solution_open", "path"),
        Missing("solution_remove_project", "projectName"),
        Missing("startup_project_set", "projectName"),
        Missing("symbol_context", "documentPath", "line", "column"),
        Missing("task_list_add", "description"),
        Missing("task_list_remove", "index"),
        Missing("task_list_set_checked", "index", "checked"),
        Missing("test_coverage_file", "runId", "path"),
        Missing("test_coverage_results", "runId"),
        Missing("test_coverage_run", "projectName"),
        Missing("test_results_page", "runId"),
        Missing("thread_get_callstack", "threadId"),
        Missing("thread_set_frozen", "threadId", "frozen"),
        Missing("thread_switch", "threadId"),
        Missing("tracepoint_set", "documentPath", "line", "message"),
        Missing("watch_add", "expression"),
        Missing("watch_remove", "expression"),
        Missing("ui_capture_region", "x", "y", "width", "height"),
        Missing("ui_click", "selector"),
        Missing("ui_double_click", "selector"),
        Missing("ui_drag", "selector", "x", "y"),
        Missing("ui_invoke", "selector"),
        Missing("ui_right_click", "selector"),
        Missing("ui_send_keys", "text"),
        Missing("ui_set_value", "selector", "text"),
        Missing("web_blazor_trigger_event", "selector", "eventName"),
        Missing("web_dom_query", "selector"),
        Missing("web_element_click", "selector"),
        Missing("web_element_set_value", "selector", "text"),

        WrongType("breakpoint_diagnostics", "offset", "integer"),
        WrongType("breakpoint_enable", "enabled", "boolean"),
        WrongType("breakpoint_group_enable", "enabled", "boolean", ("groupName", "x")),
        WrongType("breakpoint_remove", "line", "integer"),
        WrongType("breakpoint_set", "line", "integer", ("documentPath", "x")),
        WrongType("build_and_get_errors", "includeWarnings", "boolean"),
        WrongType("build_project", "waitForBuildToFinish", "boolean", ("projectName", "x")),
        WrongType("build_solution", "waitForBuildToFinish", "boolean"),
        WrongType("call_hierarchy_get", "line", "integer", ("documentPath", "x"), ("column", 1)),
        WrongType("code_actions_apply", "line", "integer", ("documentPath", "x"), ("column", 1)),
        WrongType("code_actions_list", "line", "integer", ("documentPath", "x"), ("column", 1)),
        WrongType("code_actions_preview", "line", "integer", ("documentPath", "x"), ("column", 1), ("actionId", "x")),
        WrongType("code_find_references", "line", "integer", ("documentPath", "x"), ("column", 1)),
        WrongType("code_go_to_definition", "line", "integer", ("documentPath", "x"), ("column", 1)),
        WrongType("code_go_to_implementation", "line", "integer", ("documentPath", "x"), ("column", 1)),
        WrongType("code_workspace_symbols", "maxResults", "integer", ("query", "x")),
        WrongType("console_read", "timeoutMilliseconds", "integer"),
        WrongType("console_send", "timeoutMilliseconds", "integer", ("text", "x")),
        WrongType("debug_attach", "processId", "integer"),
        WrongType("debug_eval_many", "expressions", "array"),
        WrongType("debug_evaluate", "timeoutMilliseconds", "integer", ("expression", "x")),
        WrongType("debug_exception", "expectedGeneration", "integer", ("expectedStopId", "x")),
        WrongType("debug_expand", "expectedGeneration", "integer", ("expression", "x"), ("expectedStopId", "x")),
        WrongType("debug_get_callstack", "maxFrames", "integer"),
        WrongType("debug_get_locals", "stackFrame", "integer"),
        WrongType(
            "debug_run_to",
            "line",
            "integer",
            ("documentPath", "x"),
            ("expectedStopId", "x"),
            ("expectedGeneration", 1),
            ("expectedProcessId", 1)),
        WrongType("debug_select_frame", "frameIndex", "integer"),
        WrongType("debug_set_variable", "timeoutMilliseconds", "integer", ("name", "x"), ("value", "x")),
        WrongType("debug_snapshot", "include", "array"),
        WrongType(
            "debug_source_evidence",
            "expectedGeneration",
            "integer",
            ("expectedStopId", "x"),
            ("expectedProcessId", 1)),
        WrongType("debug_wait_for_break", "timeoutSeconds", "integer"),
        WrongType("diagnostics_binding_errors", "timeoutMilliseconds", "integer"),
        WrongType("diagnostics_for_document", "includeWarnings", "boolean"),
        WrongType("document_cleanup", "saveAfterCleanup", "boolean"),
        WrongType("document_close", "allowDirtyDiscard", "boolean"),
        WrongType("document_diagnostics", "includeWarnings", "boolean", ("path", "x")),
        WrongType("document_read", "startLine", "integer"),
        WrongType("document_write", "createIfMissing", "boolean"),
        WrongType("edit_approve", "saveAfterApply", "boolean"),
        WrongType("edit_preview", "createIfMissing", "boolean"),
        WrongType("editor_find", "matchCase", "boolean", ("query", "x")),
        WrongType("editor_goto_line", "line", "integer"),
        WrongType("editor_insert", "line", "integer"),
        WrongType("editor_replace", "startLine", "integer"),
        WrongType("errors_list", "includeWarnings", "boolean"),
        WrongType("exception_settings_set", "breakOnThrown", "boolean", ("exceptionName", "x")),
        WrongType("find_implementations", "line", "integer", ("documentPath", "x"), ("column", 1)),
        WrongType("find_in_files", "matchCase", "boolean", ("query", "x")),
        WrongType("format_and_organize", "saveAfterCleanup", "boolean"),
        WrongType("get_help", "requiresVisualStudioSession", "boolean"),
        WrongType("git_context", "maxFiles", "integer"),
        WrongType("immediate_execute", "stackFrame", "integer"),
        WrongType("module_list", "processId", "integer"),
        WrongType("nuget_search", "maxResults", "integer", ("query", "x")),
        WrongType("open_relevant_files", "paths", "array"),
        WrongType("output_read", "maxChars", "integer"),
        WrongType("output_write", "activate", "boolean", ("text", "x")),
        WrongType("process_detach", "processId", "integer"),
        WrongType("process_terminate", "processId", "integer"),
        WrongType("rebuild_solution", "waitForBuildToFinish", "boolean"),
        WrongType("rename_symbol_apply", "line", "integer", ("documentPath", "x"), ("column", 1), ("newName", "x")),
        WrongType("rename_symbol_preview", "line", "integer", ("documentPath", "x"), ("column", 1), ("newName", "x")),
        WrongType("selection_set", "startLine", "integer"),
        WrongType("session_automation_control", "paused", "boolean", ("sessionId", "x")),
        WrongType("symbol_context", "line", "integer", ("documentPath", "x"), ("column", 1)),
        WrongType("task_list_get", "includeCommentTasks", "boolean"),
        WrongType("task_list_remove", "index", "integer"),
        WrongType("task_list_set_checked", "index", "integer", ("checked", true)),
        WrongType("test_coverage_file", "offset", "integer", ("runId", "x"), ("path", "x")),
        WrongType("test_coverage_results", "offset", "integer", ("runId", "x")),
        WrongType("test_debug", "attachTimeoutSeconds", "integer"),
        WrongType("test_results_page", "offset", "integer", ("runId", "x")),
        WrongType("thread_get_callstack", "threadId", "integer"),
        WrongType("thread_set_frozen", "threadId", "integer", ("frozen", true)),
        WrongType("thread_switch", "threadId", "integer"),
        WrongType("tracepoint_data", "afterSequence", "integer"),
        WrongType("tracepoint_data_clear", "all", "boolean"),
        WrongType("tracepoint_set", "line", "integer", ("documentPath", "x"), ("message", "x")),
        WrongType("vs_close_instance", "timeoutSeconds", "integer"),
        WrongType("vs_events", "afterSequence", "integer"),
        WrongType("vs_get_logs", "maxFiles", "integer"),
        WrongType("vs_get_usage_summary", "includeFailures", "boolean"),
        WrongType("vs_launch_instance", "experimental", "boolean"),
        WrongType("watch_add", "stackFrame", "integer", ("expression", "x")),
        WrongType("watch_list", "stackFrame", "integer"),
        WrongType("window_list", "includeObjectKind", "boolean"),
        WrongType("ui_capture_region", "x", "integer", ("y", 1), ("width", 1), ("height", 1)),
        WrongType("ui_drag", "x", "integer", ("selector", "x"), ("y", 1)),
        WrongType("ui_find_elements", "timeoutMilliseconds", "integer"),
        WrongType("ui_get_tree", "timeoutMilliseconds", "integer"),
        WrongType("ui_wait_for_element", "timeoutMilliseconds", "integer"),
        WrongType("ui_wait_idle", "timeoutMilliseconds", "integer"),
        WrongType("web_blazor_wait_ready", "timeoutMilliseconds", "integer"),
    ];

    public static IEnumerable<TheoryDataRow<string>> Rows() => Calls.Select(call => new TheoryDataRow<string>(call.Id)
    {
        Skip = QaCaseAttribute.SkipReason("functional"),
        TestDisplayName = $"{call.Id} {call.Title}",
        Traits = { ["Id"] = [call.Id], ["Suite"] = ["S90"], ["Area"] = ["functional"], ["Tool"] = [call.Tool] },
    });

    [Theory]
    [MemberData(nameof(Rows))]
    public Task MalformedCallIsRejected(string id)
    {
        var call = Calls.Single(candidate => candidate.Id == id);

        return Run(call.Case, async test =>
        {
            // A call that lacks its session has to arrive without one.
            var reply = await test.Call(
                call.Tool,
                call.Arguments,
                call.Expect,
                call.Check,
                route: !call.Parameters.Contains("sessionId"));

            if (!test.IsPlan)
            {
                TestCase.Require(call.Judge(reply));
            }
        });
    }

    internal static IEnumerable<string> Ids => Calls.Select(call => call.Id);

    private static MalformedCall Missing(
        string tool,
        params string[] parameters) =>
        new($"S90-{tool}-missing", tool, parameters, $"{tool}: required arguments omitted")
        {
            Expect = $"invalid_request naming a missing required parameter (one of {string.Join(", ", parameters)}); "
                + "reporting the first missing parameter is valid",
            Check = ["err:invalid_request", $"$text =~ ({string.Join('|', parameters)})"],
        };

    private static MalformedCall WrongType(
        string tool,
        string parameter,
        string type,
        params (string Name, object Value)[] others) =>
        new($"S90-{tool}-type", tool, [parameter], $"{tool}: wrong JSON type for {parameter}")
        {
            Arguments = new(others.Select(other => KeyValuePair.Create(other.Name, (object?)other.Value)))
            {
                [parameter] = $"not-a-{type}",
            },
            Expect = $"invalid_request naming {parameter}",
            Check = ["err:invalid_request", $"$text ~ {parameter}"],
        };

    private sealed record MalformedCall(string Id, string Tool, string[] Parameters, string Title)
    {
        public Dictionary<string, object?> Arguments { get; init; } = [];
        public required string Expect { get; init; }
        public required string[] Check { get; init; }

        public QaCaseAttribute Case =>
            new(Id, Title, Priority.P2, Fixture.Console) { Tools = Tool, VerifiedBy = typeof(NothingChangedCheck) };

        /// <summary>The parameter has to be named as a word of its own, in a structured error.</summary>
        public IReadOnlyList<string> Judge(ToolReply reply)
        {
            var failures = new List<string>();

            if (reply.Succeeded)
            {
                failures.Add("the call was accepted");
            }

            if (reply.Json.Get("metadata").GetString("error_code") != "invalid_request")
            {
                failures.Add("no structured invalid_request error");
            }

            var text = JsonValue.Text(reply.Json ?? reply.Text);

            if (!Parameters.Any(parameter => Regex.IsMatch(text, $@"\b{Regex.Escape(parameter)}\b")))
            {
                failures.Add("the error names none of " + string.Join(", ", Parameters));
            }

            return failures;
        }
    }
}
