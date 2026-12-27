# S90 Schema negatives (generated) — functional cases

Missing required arguments and wrong JSON types, derived from tool schemas.

170 cases. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [S90-breakpoint_diagnostics-type](#s90-breakpoint_diagnostics-type--breakpoint_diagnostics-wrong-json-type-for-offset) | breakpoint_diagnostics: wrong JSON type for offset | P2 | negative | FX-CONSOLE |
| [S90-breakpoint_enable-missing](#s90-breakpoint_enable-missing--breakpoint_enable-required-arguments-omitted) | breakpoint_enable: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-breakpoint_enable-type](#s90-breakpoint_enable-type--breakpoint_enable-wrong-json-type-for-enabled) | breakpoint_enable: wrong JSON type for enabled | P2 | negative | FX-CONSOLE |
| [S90-breakpoint_group_enable-missing](#s90-breakpoint_group_enable-missing--breakpoint_group_enable-required-arguments-omitted) | breakpoint_group_enable: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-breakpoint_group_enable-type](#s90-breakpoint_group_enable-type--breakpoint_group_enable-wrong-json-type-for-enabled) | breakpoint_group_enable: wrong JSON type for enabled | P2 | negative | FX-CONSOLE |
| [S90-breakpoint_group_remove-missing](#s90-breakpoint_group_remove-missing--breakpoint_group_remove-required-arguments-omitted) | breakpoint_group_remove: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-breakpoint_remove-type](#s90-breakpoint_remove-type--breakpoint_remove-wrong-json-type-for-line) | breakpoint_remove: wrong JSON type for line | P2 | negative | FX-CONSOLE |
| [S90-breakpoint_set-missing](#s90-breakpoint_set-missing--breakpoint_set-required-arguments-omitted) | breakpoint_set: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-breakpoint_set-type](#s90-breakpoint_set-type--breakpoint_set-wrong-json-type-for-line) | breakpoint_set: wrong JSON type for line | P2 | negative | FX-CONSOLE |
| [S90-build_and_get_errors-type](#s90-build_and_get_errors-type--build_and_get_errors-wrong-json-type-for-includewarnings) | build_and_get_errors: wrong JSON type for includeWarnings | P2 | negative | FX-CONSOLE |
| [S90-build_configuration_set-missing](#s90-build_configuration_set-missing--build_configuration_set-required-arguments-omitted) | build_configuration_set: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-build_project-missing](#s90-build_project-missing--build_project-required-arguments-omitted) | build_project: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-build_project-type](#s90-build_project-type--build_project-wrong-json-type-for-waitforbuildtofinish) | build_project: wrong JSON type for waitForBuildToFinish | P2 | negative | FX-CONSOLE |
| [S90-build_solution-type](#s90-build_solution-type--build_solution-wrong-json-type-for-waitforbuildtofinish) | build_solution: wrong JSON type for waitForBuildToFinish | P2 | negative | FX-CONSOLE |
| [S90-call_hierarchy_get-missing](#s90-call_hierarchy_get-missing--call_hierarchy_get-required-arguments-omitted) | call_hierarchy_get: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-call_hierarchy_get-type](#s90-call_hierarchy_get-type--call_hierarchy_get-wrong-json-type-for-line) | call_hierarchy_get: wrong JSON type for line | P2 | negative | FX-CONSOLE |
| [S90-code_actions_apply-missing](#s90-code_actions_apply-missing--code_actions_apply-required-arguments-omitted) | code_actions_apply: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-code_actions_apply-type](#s90-code_actions_apply-type--code_actions_apply-wrong-json-type-for-line) | code_actions_apply: wrong JSON type for line | P2 | negative | FX-CONSOLE |
| [S90-code_actions_list-missing](#s90-code_actions_list-missing--code_actions_list-required-arguments-omitted) | code_actions_list: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-code_actions_list-type](#s90-code_actions_list-type--code_actions_list-wrong-json-type-for-line) | code_actions_list: wrong JSON type for line | P2 | negative | FX-CONSOLE |
| [S90-code_actions_preview-missing](#s90-code_actions_preview-missing--code_actions_preview-required-arguments-omitted) | code_actions_preview: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-code_actions_preview-type](#s90-code_actions_preview-type--code_actions_preview-wrong-json-type-for-line) | code_actions_preview: wrong JSON type for line | P2 | negative | FX-CONSOLE |
| [S90-code_actions_revert-missing](#s90-code_actions_revert-missing--code_actions_revert-required-arguments-omitted) | code_actions_revert: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-code_document_symbols-missing](#s90-code_document_symbols-missing--code_document_symbols-required-arguments-omitted) | code_document_symbols: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-code_find_references-missing](#s90-code_find_references-missing--code_find_references-required-arguments-omitted) | code_find_references: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-code_find_references-type](#s90-code_find_references-type--code_find_references-wrong-json-type-for-line) | code_find_references: wrong JSON type for line | P2 | negative | FX-CONSOLE |
| [S90-code_go_to_definition-missing](#s90-code_go_to_definition-missing--code_go_to_definition-required-arguments-omitted) | code_go_to_definition: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-code_go_to_definition-type](#s90-code_go_to_definition-type--code_go_to_definition-wrong-json-type-for-line) | code_go_to_definition: wrong JSON type for line | P2 | negative | FX-CONSOLE |
| [S90-code_go_to_implementation-missing](#s90-code_go_to_implementation-missing--code_go_to_implementation-required-arguments-omitted) | code_go_to_implementation: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-code_go_to_implementation-type](#s90-code_go_to_implementation-type--code_go_to_implementation-wrong-json-type-for-line) | code_go_to_implementation: wrong JSON type for line | P2 | negative | FX-CONSOLE |
| [S90-code_workspace_symbols-missing](#s90-code_workspace_symbols-missing--code_workspace_symbols-required-arguments-omitted) | code_workspace_symbols: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-code_workspace_symbols-type](#s90-code_workspace_symbols-type--code_workspace_symbols-wrong-json-type-for-maxresults) | code_workspace_symbols: wrong JSON type for maxResults | P2 | negative | FX-CONSOLE |
| [S90-console_read-type](#s90-console_read-type--console_read-wrong-json-type-for-timeoutmilliseconds) | console_read: wrong JSON type for timeoutMilliseconds | P2 | negative | FX-CONSOLE |
| [S90-console_send-missing](#s90-console_send-missing--console_send-required-arguments-omitted) | console_send: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-console_send-type](#s90-console_send-type--console_send-wrong-json-type-for-timeoutmilliseconds) | console_send: wrong JSON type for timeoutMilliseconds | P2 | negative | FX-CONSOLE |
| [S90-debug_attach-type](#s90-debug_attach-type--debug_attach-wrong-json-type-for-processid) | debug_attach: wrong JSON type for processId | P2 | negative | FX-CONSOLE |
| [S90-debug_eval_many-missing](#s90-debug_eval_many-missing--debug_eval_many-required-arguments-omitted) | debug_eval_many: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-debug_eval_many-type](#s90-debug_eval_many-type--debug_eval_many-wrong-json-type-for-expressions) | debug_eval_many: wrong JSON type for expressions | P2 | negative | FX-CONSOLE |
| [S90-debug_evaluate-missing](#s90-debug_evaluate-missing--debug_evaluate-required-arguments-omitted) | debug_evaluate: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-debug_evaluate-type](#s90-debug_evaluate-type--debug_evaluate-wrong-json-type-for-timeoutmilliseconds) | debug_evaluate: wrong JSON type for timeoutMilliseconds | P2 | negative | FX-CONSOLE |
| [S90-debug_exception-missing](#s90-debug_exception-missing--debug_exception-required-arguments-omitted) | debug_exception: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-debug_exception-type](#s90-debug_exception-type--debug_exception-wrong-json-type-for-expectedgeneration) | debug_exception: wrong JSON type for expectedGeneration | P2 | negative | FX-CONSOLE |
| [S90-debug_expand-missing](#s90-debug_expand-missing--debug_expand-required-arguments-omitted) | debug_expand: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-debug_expand-type](#s90-debug_expand-type--debug_expand-wrong-json-type-for-expectedgeneration) | debug_expand: wrong JSON type for expectedGeneration | P2 | negative | FX-CONSOLE |
| [S90-debug_get_callstack-type](#s90-debug_get_callstack-type--debug_get_callstack-wrong-json-type-for-maxframes) | debug_get_callstack: wrong JSON type for maxFrames | P2 | negative | FX-CONSOLE |
| [S90-debug_get_locals-type](#s90-debug_get_locals-type--debug_get_locals-wrong-json-type-for-stackframe) | debug_get_locals: wrong JSON type for stackFrame | P2 | negative | FX-CONSOLE |
| [S90-debug_run_to-missing](#s90-debug_run_to-missing--debug_run_to-required-arguments-omitted) | debug_run_to: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-debug_run_to-type](#s90-debug_run_to-type--debug_run_to-wrong-json-type-for-line) | debug_run_to: wrong JSON type for line | P2 | negative | FX-CONSOLE |
| [S90-debug_select_frame-missing](#s90-debug_select_frame-missing--debug_select_frame-required-arguments-omitted) | debug_select_frame: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-debug_select_frame-type](#s90-debug_select_frame-type--debug_select_frame-wrong-json-type-for-frameindex) | debug_select_frame: wrong JSON type for frameIndex | P2 | negative | FX-CONSOLE |
| [S90-debug_set_variable-missing](#s90-debug_set_variable-missing--debug_set_variable-required-arguments-omitted) | debug_set_variable: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-debug_set_variable-type](#s90-debug_set_variable-type--debug_set_variable-wrong-json-type-for-timeoutmilliseconds) | debug_set_variable: wrong JSON type for timeoutMilliseconds | P2 | negative | FX-CONSOLE |
| [S90-debug_snapshot-type](#s90-debug_snapshot-type--debug_snapshot-wrong-json-type-for-include) | debug_snapshot: wrong JSON type for include | P2 | negative | FX-CONSOLE |
| [S90-debug_source_evidence-missing](#s90-debug_source_evidence-missing--debug_source_evidence-required-arguments-omitted) | debug_source_evidence: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-debug_source_evidence-type](#s90-debug_source_evidence-type--debug_source_evidence-wrong-json-type-for-expectedgeneration) | debug_source_evidence: wrong JSON type for expectedGeneration | P2 | negative | FX-CONSOLE |
| [S90-debug_wait_for_break-type](#s90-debug_wait_for_break-type--debug_wait_for_break-wrong-json-type-for-timeoutseconds) | debug_wait_for_break: wrong JSON type for timeoutSeconds | P2 | negative | FX-CONSOLE |
| [S90-diagnostics_binding_errors-type](#s90-diagnostics_binding_errors-type--diagnostics_binding_errors-wrong-json-type-for-timeoutmilliseconds) | diagnostics_binding_errors: wrong JSON type for timeoutMilliseconds | P2 | negative | FX-CONSOLE |
| [S90-diagnostics_for_document-type](#s90-diagnostics_for_document-type--diagnostics_for_document-wrong-json-type-for-includewarnings) | diagnostics_for_document: wrong JSON type for includeWarnings | P2 | negative | FX-CONSOLE |
| [S90-dialog_respond-missing](#s90-dialog_respond-missing--dialog_respond-required-arguments-omitted) | dialog_respond: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-document_cleanup-type](#s90-document_cleanup-type--document_cleanup-wrong-json-type-for-saveaftercleanup) | document_cleanup: wrong JSON type for saveAfterCleanup | P2 | negative | FX-CONSOLE |
| [S90-document_close-type](#s90-document_close-type--document_close-wrong-json-type-for-allowdirtydiscard) | document_close: wrong JSON type for allowDirtyDiscard | P2 | negative | FX-CONSOLE |
| [S90-document_diagnostics-missing](#s90-document_diagnostics-missing--document_diagnostics-required-arguments-omitted) | document_diagnostics: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-document_diagnostics-type](#s90-document_diagnostics-type--document_diagnostics-wrong-json-type-for-includewarnings) | document_diagnostics: wrong JSON type for includeWarnings | P2 | negative | FX-CONSOLE |
| [S90-document_outline-missing](#s90-document_outline-missing--document_outline-required-arguments-omitted) | document_outline: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-document_read-type](#s90-document_read-type--document_read-wrong-json-type-for-startline) | document_read: wrong JSON type for startLine | P2 | negative | FX-CONSOLE |
| [S90-document_write-type](#s90-document_write-type--document_write-wrong-json-type-for-createifmissing) | document_write: wrong JSON type for createIfMissing | P2 | negative | FX-CONSOLE |
| [S90-edit_approve-type](#s90-edit_approve-type--edit_approve-wrong-json-type-for-saveafterapply) | edit_approve: wrong JSON type for saveAfterApply | P2 | negative | FX-CONSOLE |
| [S90-edit_preview-type](#s90-edit_preview-type--edit_preview-wrong-json-type-for-createifmissing) | edit_preview: wrong JSON type for createIfMissing | P2 | negative | FX-CONSOLE |
| [S90-editor_find-missing](#s90-editor_find-missing--editor_find-required-arguments-omitted) | editor_find: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-editor_find-type](#s90-editor_find-type--editor_find-wrong-json-type-for-matchcase) | editor_find: wrong JSON type for matchCase | P2 | negative | FX-CONSOLE |
| [S90-editor_goto_line-type](#s90-editor_goto_line-type--editor_goto_line-wrong-json-type-for-line) | editor_goto_line: wrong JSON type for line | P2 | negative | FX-CONSOLE |
| [S90-editor_insert-type](#s90-editor_insert-type--editor_insert-wrong-json-type-for-line) | editor_insert: wrong JSON type for line | P2 | negative | FX-CONSOLE |
| [S90-editor_replace-type](#s90-editor_replace-type--editor_replace-wrong-json-type-for-startline) | editor_replace: wrong JSON type for startLine | P2 | negative | FX-CONSOLE |
| [S90-errors_list-type](#s90-errors_list-type--errors_list-wrong-json-type-for-includewarnings) | errors_list: wrong JSON type for includeWarnings | P2 | negative | FX-CONSOLE |
| [S90-exception_settings_set-missing](#s90-exception_settings_set-missing--exception_settings_set-required-arguments-omitted) | exception_settings_set: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-exception_settings_set-type](#s90-exception_settings_set-type--exception_settings_set-wrong-json-type-for-breakonthrown) | exception_settings_set: wrong JSON type for breakOnThrown | P2 | negative | FX-CONSOLE |
| [S90-execute_command-missing](#s90-execute_command-missing--execute_command-required-arguments-omitted) | execute_command: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-find_implementations-missing](#s90-find_implementations-missing--find_implementations-required-arguments-omitted) | find_implementations: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-find_implementations-type](#s90-find_implementations-type--find_implementations-wrong-json-type-for-line) | find_implementations: wrong JSON type for line | P2 | negative | FX-CONSOLE |
| [S90-find_in_files-missing](#s90-find_in_files-missing--find_in_files-required-arguments-omitted) | find_in_files: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-find_in_files-type](#s90-find_in_files-type--find_in_files-wrong-json-type-for-matchcase) | find_in_files: wrong JSON type for matchCase | P2 | negative | FX-CONSOLE |
| [S90-format_and_organize-type](#s90-format_and_organize-type--format_and_organize-wrong-json-type-for-saveaftercleanup) | format_and_organize: wrong JSON type for saveAfterCleanup | P2 | negative | FX-CONSOLE |
| [S90-get_help-type](#s90-get_help-type--get_help-wrong-json-type-for-requiresvisualstudiosession) | get_help: wrong JSON type for requiresVisualStudioSession | P2 | negative | FX-CONSOLE |
| [S90-git_context-type](#s90-git_context-type--git_context-wrong-json-type-for-maxfiles) | git_context: wrong JSON type for maxFiles | P2 | negative | FX-CONSOLE |
| [S90-immediate_execute-type](#s90-immediate_execute-type--immediate_execute-wrong-json-type-for-stackframe) | immediate_execute: wrong JSON type for stackFrame | P2 | negative | FX-CONSOLE |
| [S90-module_list-type](#s90-module_list-type--module_list-wrong-json-type-for-processid) | module_list: wrong JSON type for processId | P2 | negative | FX-CONSOLE |
| [S90-nuget_install-missing](#s90-nuget_install-missing--nuget_install-required-arguments-omitted) | nuget_install: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-nuget_search-missing](#s90-nuget_search-missing--nuget_search-required-arguments-omitted) | nuget_search: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-nuget_search-type](#s90-nuget_search-type--nuget_search-wrong-json-type-for-maxresults) | nuget_search: wrong JSON type for maxResults | P2 | negative | FX-CONSOLE |
| [S90-nuget_uninstall-missing](#s90-nuget_uninstall-missing--nuget_uninstall-required-arguments-omitted) | nuget_uninstall: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-nuget_update-missing](#s90-nuget_update-missing--nuget_update-required-arguments-omitted) | nuget_update: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-open_relevant_files-type](#s90-open_relevant_files-type--open_relevant_files-wrong-json-type-for-paths) | open_relevant_files: wrong JSON type for paths | P2 | negative | FX-CONSOLE |
| [S90-output_read-type](#s90-output_read-type--output_read-wrong-json-type-for-maxchars) | output_read: wrong JSON type for maxChars | P2 | negative | FX-CONSOLE |
| [S90-output_write-missing](#s90-output_write-missing--output_write-required-arguments-omitted) | output_write: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-output_write-type](#s90-output_write-type--output_write-wrong-json-type-for-activate) | output_write: wrong JSON type for activate | P2 | negative | FX-CONSOLE |
| [S90-process_detach-type](#s90-process_detach-type--process_detach-wrong-json-type-for-processid) | process_detach: wrong JSON type for processId | P2 | negative | FX-CONSOLE |
| [S90-process_terminate-type](#s90-process_terminate-type--process_terminate-wrong-json-type-for-processid) | process_terminate: wrong JSON type for processId | P2 | negative | FX-CONSOLE |
| [S90-project_add_file-missing](#s90-project_add_file-missing--project_add_file-required-arguments-omitted) | project_add_file: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-project_add_reference-missing](#s90-project_add_reference-missing--project_add_reference-required-arguments-omitted) | project_add_reference: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-project_dependencies-missing](#s90-project_dependencies-missing--project_dependencies-required-arguments-omitted) | project_dependencies: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-project_info-missing](#s90-project_info-missing--project_info-required-arguments-omitted) | project_info: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-project_remove_file-missing](#s90-project_remove_file-missing--project_remove_file-required-arguments-omitted) | project_remove_file: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-project_remove_reference-missing](#s90-project_remove_reference-missing--project_remove_reference-required-arguments-omitted) | project_remove_reference: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-rebuild_solution-type](#s90-rebuild_solution-type--rebuild_solution-wrong-json-type-for-waitforbuildtofinish) | rebuild_solution: wrong JSON type for waitForBuildToFinish | P2 | negative | FX-CONSOLE |
| [S90-rename_symbol_apply-missing](#s90-rename_symbol_apply-missing--rename_symbol_apply-required-arguments-omitted) | rename_symbol_apply: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-rename_symbol_apply-type](#s90-rename_symbol_apply-type--rename_symbol_apply-wrong-json-type-for-line) | rename_symbol_apply: wrong JSON type for line | P2 | negative | FX-CONSOLE |
| [S90-rename_symbol_preview-missing](#s90-rename_symbol_preview-missing--rename_symbol_preview-required-arguments-omitted) | rename_symbol_preview: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-rename_symbol_preview-type](#s90-rename_symbol_preview-type--rename_symbol_preview-wrong-json-type-for-line) | rename_symbol_preview: wrong JSON type for line | P2 | negative | FX-CONSOLE |
| [S90-selection_set-type](#s90-selection_set-type--selection_set-wrong-json-type-for-startline) | selection_set: wrong JSON type for startLine | P2 | negative | FX-CONSOLE |
| [S90-session_automation_control-missing](#s90-session_automation_control-missing--session_automation_control-required-arguments-omitted) | session_automation_control: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-session_automation_control-type](#s90-session_automation_control-type--session_automation_control-wrong-json-type-for-paused) | session_automation_control: wrong JSON type for paused | P2 | negative | FX-CONSOLE |
| [S90-solution_add_project-missing](#s90-solution_add_project-missing--solution_add_project-required-arguments-omitted) | solution_add_project: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-solution_open-missing](#s90-solution_open-missing--solution_open-required-arguments-omitted) | solution_open: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-solution_remove_project-missing](#s90-solution_remove_project-missing--solution_remove_project-required-arguments-omitted) | solution_remove_project: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-startup_project_set-missing](#s90-startup_project_set-missing--startup_project_set-required-arguments-omitted) | startup_project_set: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-symbol_context-missing](#s90-symbol_context-missing--symbol_context-required-arguments-omitted) | symbol_context: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-symbol_context-type](#s90-symbol_context-type--symbol_context-wrong-json-type-for-line) | symbol_context: wrong JSON type for line | P2 | negative | FX-CONSOLE |
| [S90-task_list_add-missing](#s90-task_list_add-missing--task_list_add-required-arguments-omitted) | task_list_add: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-task_list_get-type](#s90-task_list_get-type--task_list_get-wrong-json-type-for-includecommenttasks) | task_list_get: wrong JSON type for includeCommentTasks | P2 | negative | FX-CONSOLE |
| [S90-task_list_remove-missing](#s90-task_list_remove-missing--task_list_remove-required-arguments-omitted) | task_list_remove: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-task_list_remove-type](#s90-task_list_remove-type--task_list_remove-wrong-json-type-for-index) | task_list_remove: wrong JSON type for index | P2 | negative | FX-CONSOLE |
| [S90-task_list_set_checked-missing](#s90-task_list_set_checked-missing--task_list_set_checked-required-arguments-omitted) | task_list_set_checked: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-task_list_set_checked-type](#s90-task_list_set_checked-type--task_list_set_checked-wrong-json-type-for-index) | task_list_set_checked: wrong JSON type for index | P2 | negative | FX-CONSOLE |
| [S90-test_coverage_file-missing](#s90-test_coverage_file-missing--test_coverage_file-required-arguments-omitted) | test_coverage_file: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-test_coverage_file-type](#s90-test_coverage_file-type--test_coverage_file-wrong-json-type-for-offset) | test_coverage_file: wrong JSON type for offset | P2 | negative | FX-CONSOLE |
| [S90-test_coverage_results-missing](#s90-test_coverage_results-missing--test_coverage_results-required-arguments-omitted) | test_coverage_results: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-test_coverage_results-type](#s90-test_coverage_results-type--test_coverage_results-wrong-json-type-for-offset) | test_coverage_results: wrong JSON type for offset | P2 | negative | FX-CONSOLE |
| [S90-test_coverage_run-missing](#s90-test_coverage_run-missing--test_coverage_run-required-arguments-omitted) | test_coverage_run: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-test_debug-type](#s90-test_debug-type--test_debug-wrong-json-type-for-attachtimeoutseconds) | test_debug: wrong JSON type for attachTimeoutSeconds | P2 | negative | FX-CONSOLE |
| [S90-test_results_page-missing](#s90-test_results_page-missing--test_results_page-required-arguments-omitted) | test_results_page: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-test_results_page-type](#s90-test_results_page-type--test_results_page-wrong-json-type-for-offset) | test_results_page: wrong JSON type for offset | P2 | negative | FX-CONSOLE |
| [S90-thread_get_callstack-missing](#s90-thread_get_callstack-missing--thread_get_callstack-required-arguments-omitted) | thread_get_callstack: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-thread_get_callstack-type](#s90-thread_get_callstack-type--thread_get_callstack-wrong-json-type-for-threadid) | thread_get_callstack: wrong JSON type for threadId | P2 | negative | FX-CONSOLE |
| [S90-thread_set_frozen-missing](#s90-thread_set_frozen-missing--thread_set_frozen-required-arguments-omitted) | thread_set_frozen: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-thread_set_frozen-type](#s90-thread_set_frozen-type--thread_set_frozen-wrong-json-type-for-threadid) | thread_set_frozen: wrong JSON type for threadId | P2 | negative | FX-CONSOLE |
| [S90-thread_switch-missing](#s90-thread_switch-missing--thread_switch-required-arguments-omitted) | thread_switch: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-thread_switch-type](#s90-thread_switch-type--thread_switch-wrong-json-type-for-threadid) | thread_switch: wrong JSON type for threadId | P2 | negative | FX-CONSOLE |
| [S90-tracepoint_data-type](#s90-tracepoint_data-type--tracepoint_data-wrong-json-type-for-aftersequence) | tracepoint_data: wrong JSON type for afterSequence | P2 | negative | FX-CONSOLE |
| [S90-tracepoint_data_clear-type](#s90-tracepoint_data_clear-type--tracepoint_data_clear-wrong-json-type-for-all) | tracepoint_data_clear: wrong JSON type for all | P2 | negative | FX-CONSOLE |
| [S90-tracepoint_set-missing](#s90-tracepoint_set-missing--tracepoint_set-required-arguments-omitted) | tracepoint_set: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-tracepoint_set-type](#s90-tracepoint_set-type--tracepoint_set-wrong-json-type-for-line) | tracepoint_set: wrong JSON type for line | P2 | negative | FX-CONSOLE |
| [S90-ui_capture_region-missing](#s90-ui_capture_region-missing--ui_capture_region-required-arguments-omitted) | ui_capture_region: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-ui_capture_region-type](#s90-ui_capture_region-type--ui_capture_region-wrong-json-type-for-x) | ui_capture_region: wrong JSON type for x | P2 | negative | FX-CONSOLE |
| [S90-ui_click-missing](#s90-ui_click-missing--ui_click-required-arguments-omitted) | ui_click: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-ui_double_click-missing](#s90-ui_double_click-missing--ui_double_click-required-arguments-omitted) | ui_double_click: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-ui_drag-missing](#s90-ui_drag-missing--ui_drag-required-arguments-omitted) | ui_drag: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-ui_drag-type](#s90-ui_drag-type--ui_drag-wrong-json-type-for-x) | ui_drag: wrong JSON type for x | P2 | negative | FX-CONSOLE |
| [S90-ui_find_elements-type](#s90-ui_find_elements-type--ui_find_elements-wrong-json-type-for-timeoutmilliseconds) | ui_find_elements: wrong JSON type for timeoutMilliseconds | P2 | negative | FX-CONSOLE |
| [S90-ui_get_tree-type](#s90-ui_get_tree-type--ui_get_tree-wrong-json-type-for-timeoutmilliseconds) | ui_get_tree: wrong JSON type for timeoutMilliseconds | P2 | negative | FX-CONSOLE |
| [S90-ui_invoke-missing](#s90-ui_invoke-missing--ui_invoke-required-arguments-omitted) | ui_invoke: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-ui_right_click-missing](#s90-ui_right_click-missing--ui_right_click-required-arguments-omitted) | ui_right_click: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-ui_send_keys-missing](#s90-ui_send_keys-missing--ui_send_keys-required-arguments-omitted) | ui_send_keys: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-ui_set_value-missing](#s90-ui_set_value-missing--ui_set_value-required-arguments-omitted) | ui_set_value: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-ui_wait_for_element-type](#s90-ui_wait_for_element-type--ui_wait_for_element-wrong-json-type-for-timeoutmilliseconds) | ui_wait_for_element: wrong JSON type for timeoutMilliseconds | P2 | negative | FX-CONSOLE |
| [S90-ui_wait_idle-type](#s90-ui_wait_idle-type--ui_wait_idle-wrong-json-type-for-timeoutmilliseconds) | ui_wait_idle: wrong JSON type for timeoutMilliseconds | P2 | negative | FX-CONSOLE |
| [S90-vs_close_instance-type](#s90-vs_close_instance-type--vs_close_instance-wrong-json-type-for-timeoutseconds) | vs_close_instance: wrong JSON type for timeoutSeconds | P2 | negative | FX-CONSOLE |
| [S90-vs_events-type](#s90-vs_events-type--vs_events-wrong-json-type-for-aftersequence) | vs_events: wrong JSON type for afterSequence | P2 | negative | FX-CONSOLE |
| [S90-vs_get_logs-type](#s90-vs_get_logs-type--vs_get_logs-wrong-json-type-for-maxfiles) | vs_get_logs: wrong JSON type for maxFiles | P2 | negative | FX-CONSOLE |
| [S90-vs_get_usage_summary-type](#s90-vs_get_usage_summary-type--vs_get_usage_summary-wrong-json-type-for-includefailures) | vs_get_usage_summary: wrong JSON type for includeFailures | P2 | negative | FX-CONSOLE |
| [S90-vs_launch_instance-type](#s90-vs_launch_instance-type--vs_launch_instance-wrong-json-type-for-experimental) | vs_launch_instance: wrong JSON type for experimental | P2 | negative | FX-CONSOLE |
| [S90-watch_add-missing](#s90-watch_add-missing--watch_add-required-arguments-omitted) | watch_add: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-watch_add-type](#s90-watch_add-type--watch_add-wrong-json-type-for-stackframe) | watch_add: wrong JSON type for stackFrame | P2 | negative | FX-CONSOLE |
| [S90-watch_list-type](#s90-watch_list-type--watch_list-wrong-json-type-for-stackframe) | watch_list: wrong JSON type for stackFrame | P2 | negative | FX-CONSOLE |
| [S90-watch_remove-missing](#s90-watch_remove-missing--watch_remove-required-arguments-omitted) | watch_remove: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-web_blazor_trigger_event-missing](#s90-web_blazor_trigger_event-missing--web_blazor_trigger_event-required-arguments-omitted) | web_blazor_trigger_event: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-web_blazor_wait_ready-type](#s90-web_blazor_wait_ready-type--web_blazor_wait_ready-wrong-json-type-for-timeoutmilliseconds) | web_blazor_wait_ready: wrong JSON type for timeoutMilliseconds | P2 | negative | FX-CONSOLE |
| [S90-web_dom_query-missing](#s90-web_dom_query-missing--web_dom_query-required-arguments-omitted) | web_dom_query: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-web_element_click-missing](#s90-web_element_click-missing--web_element_click-required-arguments-omitted) | web_element_click: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-web_element_set_value-missing](#s90-web_element_set_value-missing--web_element_set_value-required-arguments-omitted) | web_element_set_value: required arguments omitted | P2 | negative | FX-CONSOLE |
| [S90-window_list-type](#s90-window_list-type--window_list-wrong-json-type-for-includeobjectkind) | window_list: wrong JSON type for includeObjectKind | P2 | negative | FX-CONSOLE |

### S90-breakpoint_diagnostics-type — breakpoint_diagnostics: wrong JSON type for offset

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `breakpoint_diagnostics` | `{"offset": "not-a-integer"}` | invalid_request naming offset |

**Expected result**: Rejected with invalid_request naming offset; no state change.

**Independent oracle**: State reads unchanged.

### S90-breakpoint_enable-missing — breakpoint_enable: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `breakpoint_enable` | — | invalid_request naming a missing required parameter (one of enabled); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-breakpoint_enable-type — breakpoint_enable: wrong JSON type for enabled

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `breakpoint_enable` | `{"enabled": "not-a-boolean"}` | invalid_request naming enabled |

**Expected result**: Rejected with invalid_request naming enabled; no state change.

**Independent oracle**: State reads unchanged.

### S90-breakpoint_group_enable-missing — breakpoint_group_enable: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `breakpoint_group_enable` | — | invalid_request naming a missing required parameter (one of groupName, enabled); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-breakpoint_group_enable-type — breakpoint_group_enable: wrong JSON type for enabled

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `breakpoint_group_enable` | `{"groupName": "x", "enabled": "not-a-boolean"}` | invalid_request naming enabled |

**Expected result**: Rejected with invalid_request naming enabled; no state change.

**Independent oracle**: State reads unchanged.

### S90-breakpoint_group_remove-missing — breakpoint_group_remove: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `breakpoint_group_remove` | — | invalid_request naming a missing required parameter (one of groupName); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-breakpoint_remove-type — breakpoint_remove: wrong JSON type for line

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `breakpoint_remove` | `{"line": "not-a-integer"}` | invalid_request naming line |

**Expected result**: Rejected with invalid_request naming line; no state change.

**Independent oracle**: State reads unchanged.

### S90-breakpoint_set-missing — breakpoint_set: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `breakpoint_set` | — | invalid_request naming a missing required parameter (one of documentPath, line); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-breakpoint_set-type — breakpoint_set: wrong JSON type for line

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `breakpoint_set` | `{"documentPath": "x", "line": "not-a-integer"}` | invalid_request naming line |

**Expected result**: Rejected with invalid_request naming line; no state change.

**Independent oracle**: State reads unchanged.

### S90-build_and_get_errors-type — build_and_get_errors: wrong JSON type for includeWarnings

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `build_and_get_errors` | `{"includeWarnings": "not-a-boolean"}` | invalid_request naming includeWarnings |

**Expected result**: Rejected with invalid_request naming includeWarnings; no state change.

**Independent oracle**: State reads unchanged.

### S90-build_configuration_set-missing — build_configuration_set: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `build_configuration_set` | — | invalid_request naming a missing required parameter (one of configuration); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-build_project-missing — build_project: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `build_project` | — | invalid_request naming a missing required parameter (one of projectName); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-build_project-type — build_project: wrong JSON type for waitForBuildToFinish

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `build_project` | `{"projectName": "x", "waitForBuildToFinish": "not-a-boolean"}` | invalid_request naming waitForBuildToFinish |

**Expected result**: Rejected with invalid_request naming waitForBuildToFinish; no state change.

**Independent oracle**: State reads unchanged.

### S90-build_solution-type — build_solution: wrong JSON type for waitForBuildToFinish

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `build_solution` | `{"waitForBuildToFinish": "not-a-boolean"}` | invalid_request naming waitForBuildToFinish |

**Expected result**: Rejected with invalid_request naming waitForBuildToFinish; no state change.

**Independent oracle**: State reads unchanged.

### S90-call_hierarchy_get-missing — call_hierarchy_get: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `call_hierarchy_get` | — | invalid_request naming a missing required parameter (one of documentPath, line, column); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-call_hierarchy_get-type — call_hierarchy_get: wrong JSON type for line

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `call_hierarchy_get` | `{"documentPath": "x", "column": 1, "line": "not-a-integer"}` | invalid_request naming line |

**Expected result**: Rejected with invalid_request naming line; no state change.

**Independent oracle**: State reads unchanged.

### S90-code_actions_apply-missing — code_actions_apply: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `code_actions_apply` | — | invalid_request naming a missing required parameter (one of documentPath, line, column); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-code_actions_apply-type — code_actions_apply: wrong JSON type for line

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `code_actions_apply` | `{"documentPath": "x", "column": 1, "line": "not-a-integer"}` | invalid_request naming line |

**Expected result**: Rejected with invalid_request naming line; no state change.

**Independent oracle**: State reads unchanged.

### S90-code_actions_list-missing — code_actions_list: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `code_actions_list` | — | invalid_request naming a missing required parameter (one of documentPath, line, column); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-code_actions_list-type — code_actions_list: wrong JSON type for line

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `code_actions_list` | `{"documentPath": "x", "column": 1, "line": "not-a-integer"}` | invalid_request naming line |

**Expected result**: Rejected with invalid_request naming line; no state change.

**Independent oracle**: State reads unchanged.

### S90-code_actions_preview-missing — code_actions_preview: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `code_actions_preview` | — | invalid_request naming a missing required parameter (one of documentPath, line, column, actionId); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-code_actions_preview-type — code_actions_preview: wrong JSON type for line

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `code_actions_preview` | `{"documentPath": "x", "column": 1, "actionId": "x", "line": "not-a-integer"}` | invalid_request naming line |

**Expected result**: Rejected with invalid_request naming line; no state change.

**Independent oracle**: State reads unchanged.

### S90-code_actions_revert-missing — code_actions_revert: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `code_actions_revert` | — | invalid_request naming a missing required parameter (one of recoveryId); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-code_document_symbols-missing — code_document_symbols: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `code_document_symbols` | — | invalid_request naming a missing required parameter (one of documentPath); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-code_find_references-missing — code_find_references: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `code_find_references` | — | invalid_request naming a missing required parameter (one of documentPath, line, column); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-code_find_references-type — code_find_references: wrong JSON type for line

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `code_find_references` | `{"documentPath": "x", "column": 1, "line": "not-a-integer"}` | invalid_request naming line |

**Expected result**: Rejected with invalid_request naming line; no state change.

**Independent oracle**: State reads unchanged.

### S90-code_go_to_definition-missing — code_go_to_definition: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `code_go_to_definition` | — | invalid_request naming a missing required parameter (one of documentPath, line, column); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-code_go_to_definition-type — code_go_to_definition: wrong JSON type for line

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `code_go_to_definition` | `{"documentPath": "x", "column": 1, "line": "not-a-integer"}` | invalid_request naming line |

**Expected result**: Rejected with invalid_request naming line; no state change.

**Independent oracle**: State reads unchanged.

### S90-code_go_to_implementation-missing — code_go_to_implementation: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `code_go_to_implementation` | — | invalid_request naming a missing required parameter (one of documentPath, line, column); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-code_go_to_implementation-type — code_go_to_implementation: wrong JSON type for line

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `code_go_to_implementation` | `{"documentPath": "x", "column": 1, "line": "not-a-integer"}` | invalid_request naming line |

**Expected result**: Rejected with invalid_request naming line; no state change.

**Independent oracle**: State reads unchanged.

### S90-code_workspace_symbols-missing — code_workspace_symbols: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `code_workspace_symbols` | — | invalid_request naming a missing required parameter (one of query); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-code_workspace_symbols-type — code_workspace_symbols: wrong JSON type for maxResults

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `code_workspace_symbols` | `{"query": "x", "maxResults": "not-a-integer"}` | invalid_request naming maxResults |

**Expected result**: Rejected with invalid_request naming maxResults; no state change.

**Independent oracle**: State reads unchanged.

### S90-console_read-type — console_read: wrong JSON type for timeoutMilliseconds

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `console_read` | `{"timeoutMilliseconds": "not-a-integer"}` | invalid_request naming timeoutMilliseconds |

**Expected result**: Rejected with invalid_request naming timeoutMilliseconds; no state change.

**Independent oracle**: State reads unchanged.

### S90-console_send-missing — console_send: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `console_send` | — | invalid_request naming a missing required parameter (one of text); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-console_send-type — console_send: wrong JSON type for timeoutMilliseconds

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `console_send` | `{"text": "x", "timeoutMilliseconds": "not-a-integer"}` | invalid_request naming timeoutMilliseconds |

**Expected result**: Rejected with invalid_request naming timeoutMilliseconds; no state change.

**Independent oracle**: State reads unchanged.

### S90-debug_attach-type — debug_attach: wrong JSON type for processId

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `debug_attach` | `{"processId": "not-a-integer"}` | invalid_request naming processId |

**Expected result**: Rejected with invalid_request naming processId; no state change.

**Independent oracle**: State reads unchanged.

### S90-debug_eval_many-missing — debug_eval_many: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `debug_eval_many` | — | invalid_request naming a missing required parameter (one of expressions); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-debug_eval_many-type — debug_eval_many: wrong JSON type for expressions

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `debug_eval_many` | `{"expressions": "not-a-array"}` | invalid_request naming expressions |

**Expected result**: Rejected with invalid_request naming expressions; no state change.

**Independent oracle**: State reads unchanged.

### S90-debug_evaluate-missing — debug_evaluate: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `debug_evaluate` | — | invalid_request naming a missing required parameter (one of expression); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-debug_evaluate-type — debug_evaluate: wrong JSON type for timeoutMilliseconds

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `debug_evaluate` | `{"expression": "x", "timeoutMilliseconds": "not-a-integer"}` | invalid_request naming timeoutMilliseconds |

**Expected result**: Rejected with invalid_request naming timeoutMilliseconds; no state change.

**Independent oracle**: State reads unchanged.

### S90-debug_exception-missing — debug_exception: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `debug_exception` | — | invalid_request naming a missing required parameter (one of expectedStopId, expectedGeneration); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-debug_exception-type — debug_exception: wrong JSON type for expectedGeneration

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `debug_exception` | `{"expectedStopId": "x", "expectedGeneration": "not-a-integer"}` | invalid_request naming expectedGeneration |

**Expected result**: Rejected with invalid_request naming expectedGeneration; no state change.

**Independent oracle**: State reads unchanged.

### S90-debug_expand-missing — debug_expand: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `debug_expand` | — | invalid_request naming a missing required parameter (one of expression, expectedStopId, expectedGeneration); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-debug_expand-type — debug_expand: wrong JSON type for expectedGeneration

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `debug_expand` | `{"expression": "x", "expectedStopId": "x", "expectedGeneration": "not-a-integer"}` | invalid_request naming expectedGeneration |

**Expected result**: Rejected with invalid_request naming expectedGeneration; no state change.

**Independent oracle**: State reads unchanged.

### S90-debug_get_callstack-type — debug_get_callstack: wrong JSON type for maxFrames

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `debug_get_callstack` | `{"maxFrames": "not-a-integer"}` | invalid_request naming maxFrames |

**Expected result**: Rejected with invalid_request naming maxFrames; no state change.

**Independent oracle**: State reads unchanged.

### S90-debug_get_locals-type — debug_get_locals: wrong JSON type for stackFrame

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `debug_get_locals` | `{"stackFrame": "not-a-integer"}` | invalid_request naming stackFrame |

**Expected result**: Rejected with invalid_request naming stackFrame; no state change.

**Independent oracle**: State reads unchanged.

### S90-debug_run_to-missing — debug_run_to: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `debug_run_to` | — | invalid_request naming a missing required parameter (one of documentPath, line, expectedStopId, expectedGeneration, expectedProcessId); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-debug_run_to-type — debug_run_to: wrong JSON type for line

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `debug_run_to` | `{"documentPath": "x", "expectedStopId": "x", "expectedGeneration": 1, "expectedProcessId": 1, "line": "not-a-integer"}` | invalid_request naming line |

**Expected result**: Rejected with invalid_request naming line; no state change.

**Independent oracle**: State reads unchanged.

### S90-debug_select_frame-missing — debug_select_frame: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `debug_select_frame` | — | invalid_request naming a missing required parameter (one of frameIndex); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-debug_select_frame-type — debug_select_frame: wrong JSON type for frameIndex

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `debug_select_frame` | `{"frameIndex": "not-a-integer"}` | invalid_request naming frameIndex |

**Expected result**: Rejected with invalid_request naming frameIndex; no state change.

**Independent oracle**: State reads unchanged.

### S90-debug_set_variable-missing — debug_set_variable: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `debug_set_variable` | — | invalid_request naming a missing required parameter (one of name, value); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-debug_set_variable-type — debug_set_variable: wrong JSON type for timeoutMilliseconds

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `debug_set_variable` | `{"name": "x", "value": "x", "timeoutMilliseconds": "not-a-integer"}` | invalid_request naming timeoutMilliseconds |

**Expected result**: Rejected with invalid_request naming timeoutMilliseconds; no state change.

**Independent oracle**: State reads unchanged.

### S90-debug_snapshot-type — debug_snapshot: wrong JSON type for include

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `debug_snapshot` | `{"include": "not-a-array"}` | invalid_request naming include |

**Expected result**: Rejected with invalid_request naming include; no state change.

**Independent oracle**: State reads unchanged.

### S90-debug_source_evidence-missing — debug_source_evidence: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `debug_source_evidence` | — | invalid_request naming a missing required parameter (one of expectedStopId, expectedGeneration, expectedProcessId); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-debug_source_evidence-type — debug_source_evidence: wrong JSON type for expectedGeneration

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `debug_source_evidence` | `{"expectedStopId": "x", "expectedProcessId": 1, "expectedGeneration": "not-a-integer"}` | invalid_request naming expectedGeneration |

**Expected result**: Rejected with invalid_request naming expectedGeneration; no state change.

**Independent oracle**: State reads unchanged.

### S90-debug_wait_for_break-type — debug_wait_for_break: wrong JSON type for timeoutSeconds

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `debug_wait_for_break` | `{"timeoutSeconds": "not-a-integer"}` | invalid_request naming timeoutSeconds |

**Expected result**: Rejected with invalid_request naming timeoutSeconds; no state change.

**Independent oracle**: State reads unchanged.

### S90-diagnostics_binding_errors-type — diagnostics_binding_errors: wrong JSON type for timeoutMilliseconds

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `diagnostics_binding_errors` | `{"timeoutMilliseconds": "not-a-integer"}` | invalid_request naming timeoutMilliseconds |

**Expected result**: Rejected with invalid_request naming timeoutMilliseconds; no state change.

**Independent oracle**: State reads unchanged.

### S90-diagnostics_for_document-type — diagnostics_for_document: wrong JSON type for includeWarnings

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `diagnostics_for_document` | `{"includeWarnings": "not-a-boolean"}` | invalid_request naming includeWarnings |

**Expected result**: Rejected with invalid_request naming includeWarnings; no state change.

**Independent oracle**: State reads unchanged.

### S90-dialog_respond-missing — dialog_respond: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `dialog_respond` | — | invalid_request naming a missing required parameter (one of dialogId, buttonId); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-document_cleanup-type — document_cleanup: wrong JSON type for saveAfterCleanup

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `document_cleanup` | `{"saveAfterCleanup": "not-a-boolean"}` | invalid_request naming saveAfterCleanup |

**Expected result**: Rejected with invalid_request naming saveAfterCleanup; no state change.

**Independent oracle**: State reads unchanged.

### S90-document_close-type — document_close: wrong JSON type for allowDirtyDiscard

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `document_close` | `{"allowDirtyDiscard": "not-a-boolean"}` | invalid_request naming allowDirtyDiscard |

**Expected result**: Rejected with invalid_request naming allowDirtyDiscard; no state change.

**Independent oracle**: State reads unchanged.

### S90-document_diagnostics-missing — document_diagnostics: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `document_diagnostics` | — | invalid_request naming a missing required parameter (one of path); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-document_diagnostics-type — document_diagnostics: wrong JSON type for includeWarnings

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `document_diagnostics` | `{"path": "x", "includeWarnings": "not-a-boolean"}` | invalid_request naming includeWarnings |

**Expected result**: Rejected with invalid_request naming includeWarnings; no state change.

**Independent oracle**: State reads unchanged.

### S90-document_outline-missing — document_outline: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `document_outline` | — | invalid_request naming a missing required parameter (one of documentPath); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-document_read-type — document_read: wrong JSON type for startLine

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `document_read` | `{"startLine": "not-a-integer"}` | invalid_request naming startLine |

**Expected result**: Rejected with invalid_request naming startLine; no state change.

**Independent oracle**: State reads unchanged.

### S90-document_write-type — document_write: wrong JSON type for createIfMissing

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `document_write` | `{"createIfMissing": "not-a-boolean"}` | invalid_request naming createIfMissing |

**Expected result**: Rejected with invalid_request naming createIfMissing; no state change.

**Independent oracle**: State reads unchanged.

### S90-edit_approve-type — edit_approve: wrong JSON type for saveAfterApply

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `edit_approve` | `{"saveAfterApply": "not-a-boolean"}` | invalid_request naming saveAfterApply |

**Expected result**: Rejected with invalid_request naming saveAfterApply; no state change.

**Independent oracle**: State reads unchanged.

### S90-edit_preview-type — edit_preview: wrong JSON type for createIfMissing

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `edit_preview` | `{"createIfMissing": "not-a-boolean"}` | invalid_request naming createIfMissing |

**Expected result**: Rejected with invalid_request naming createIfMissing; no state change.

**Independent oracle**: State reads unchanged.

### S90-editor_find-missing — editor_find: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `editor_find` | — | invalid_request naming a missing required parameter (one of query); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-editor_find-type — editor_find: wrong JSON type for matchCase

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `editor_find` | `{"query": "x", "matchCase": "not-a-boolean"}` | invalid_request naming matchCase |

**Expected result**: Rejected with invalid_request naming matchCase; no state change.

**Independent oracle**: State reads unchanged.

### S90-editor_goto_line-type — editor_goto_line: wrong JSON type for line

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `editor_goto_line` | `{"line": "not-a-integer"}` | invalid_request naming line |

**Expected result**: Rejected with invalid_request naming line; no state change.

**Independent oracle**: State reads unchanged.

### S90-editor_insert-type — editor_insert: wrong JSON type for line

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `editor_insert` | `{"line": "not-a-integer"}` | invalid_request naming line |

**Expected result**: Rejected with invalid_request naming line; no state change.

**Independent oracle**: State reads unchanged.

### S90-editor_replace-type — editor_replace: wrong JSON type for startLine

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `editor_replace` | `{"startLine": "not-a-integer"}` | invalid_request naming startLine |

**Expected result**: Rejected with invalid_request naming startLine; no state change.

**Independent oracle**: State reads unchanged.

### S90-errors_list-type — errors_list: wrong JSON type for includeWarnings

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `errors_list` | `{"includeWarnings": "not-a-boolean"}` | invalid_request naming includeWarnings |

**Expected result**: Rejected with invalid_request naming includeWarnings; no state change.

**Independent oracle**: State reads unchanged.

### S90-exception_settings_set-missing — exception_settings_set: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `exception_settings_set` | — | invalid_request naming a missing required parameter (one of exceptionName, breakOnThrown); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-exception_settings_set-type — exception_settings_set: wrong JSON type for breakOnThrown

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `exception_settings_set` | `{"exceptionName": "x", "breakOnThrown": "not-a-boolean"}` | invalid_request naming breakOnThrown |

**Expected result**: Rejected with invalid_request naming breakOnThrown; no state change.

**Independent oracle**: State reads unchanged.

### S90-execute_command-missing — execute_command: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `execute_command` | — | invalid_request naming a missing required parameter (one of commandName); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-find_implementations-missing — find_implementations: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `find_implementations` | — | invalid_request naming a missing required parameter (one of documentPath, line, column); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-find_implementations-type — find_implementations: wrong JSON type for line

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `find_implementations` | `{"documentPath": "x", "column": 1, "line": "not-a-integer"}` | invalid_request naming line |

**Expected result**: Rejected with invalid_request naming line; no state change.

**Independent oracle**: State reads unchanged.

### S90-find_in_files-missing — find_in_files: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `find_in_files` | — | invalid_request naming a missing required parameter (one of query); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-find_in_files-type — find_in_files: wrong JSON type for matchCase

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `find_in_files` | `{"query": "x", "matchCase": "not-a-boolean"}` | invalid_request naming matchCase |

**Expected result**: Rejected with invalid_request naming matchCase; no state change.

**Independent oracle**: State reads unchanged.

### S90-format_and_organize-type — format_and_organize: wrong JSON type for saveAfterCleanup

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `format_and_organize` | `{"saveAfterCleanup": "not-a-boolean"}` | invalid_request naming saveAfterCleanup |

**Expected result**: Rejected with invalid_request naming saveAfterCleanup; no state change.

**Independent oracle**: State reads unchanged.

### S90-get_help-type — get_help: wrong JSON type for requiresVisualStudioSession

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `get_help` | `{"requiresVisualStudioSession": "not-a-boolean"}` | invalid_request naming requiresVisualStudioSession |

**Expected result**: Rejected with invalid_request naming requiresVisualStudioSession; no state change.

**Independent oracle**: State reads unchanged.

### S90-git_context-type — git_context: wrong JSON type for maxFiles

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `git_context` | `{"maxFiles": "not-a-integer"}` | invalid_request naming maxFiles |

**Expected result**: Rejected with invalid_request naming maxFiles; no state change.

**Independent oracle**: State reads unchanged.

### S90-immediate_execute-type — immediate_execute: wrong JSON type for stackFrame

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `immediate_execute` | `{"stackFrame": "not-a-integer"}` | invalid_request naming stackFrame |

**Expected result**: Rejected with invalid_request naming stackFrame; no state change.

**Independent oracle**: State reads unchanged.

### S90-module_list-type — module_list: wrong JSON type for processId

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `module_list` | `{"processId": "not-a-integer"}` | invalid_request naming processId |

**Expected result**: Rejected with invalid_request naming processId; no state change.

**Independent oracle**: State reads unchanged.

### S90-nuget_install-missing — nuget_install: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `nuget_install` | — | invalid_request naming a missing required parameter (one of projectName, packageId); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-nuget_search-missing — nuget_search: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `nuget_search` | — | invalid_request naming a missing required parameter (one of query); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-nuget_search-type — nuget_search: wrong JSON type for maxResults

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `nuget_search` | `{"query": "x", "maxResults": "not-a-integer"}` | invalid_request naming maxResults |

**Expected result**: Rejected with invalid_request naming maxResults; no state change.

**Independent oracle**: State reads unchanged.

### S90-nuget_uninstall-missing — nuget_uninstall: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `nuget_uninstall` | — | invalid_request naming a missing required parameter (one of projectName, packageId); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-nuget_update-missing — nuget_update: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `nuget_update` | — | invalid_request naming a missing required parameter (one of projectName, packageId); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-open_relevant_files-type — open_relevant_files: wrong JSON type for paths

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `open_relevant_files` | `{"paths": "not-a-array"}` | invalid_request naming paths |

**Expected result**: Rejected with invalid_request naming paths; no state change.

**Independent oracle**: State reads unchanged.

### S90-output_read-type — output_read: wrong JSON type for maxChars

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `output_read` | `{"maxChars": "not-a-integer"}` | invalid_request naming maxChars |

**Expected result**: Rejected with invalid_request naming maxChars; no state change.

**Independent oracle**: State reads unchanged.

### S90-output_write-missing — output_write: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `output_write` | — | invalid_request naming a missing required parameter (one of text); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-output_write-type — output_write: wrong JSON type for activate

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `output_write` | `{"text": "x", "activate": "not-a-boolean"}` | invalid_request naming activate |

**Expected result**: Rejected with invalid_request naming activate; no state change.

**Independent oracle**: State reads unchanged.

### S90-process_detach-type — process_detach: wrong JSON type for processId

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `process_detach` | `{"processId": "not-a-integer"}` | invalid_request naming processId |

**Expected result**: Rejected with invalid_request naming processId; no state change.

**Independent oracle**: State reads unchanged.

### S90-process_terminate-type — process_terminate: wrong JSON type for processId

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `process_terminate` | `{"processId": "not-a-integer"}` | invalid_request naming processId |

**Expected result**: Rejected with invalid_request naming processId; no state change.

**Independent oracle**: State reads unchanged.

### S90-project_add_file-missing — project_add_file: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `project_add_file` | — | invalid_request naming a missing required parameter (one of projectName, filePath); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-project_add_reference-missing — project_add_reference: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `project_add_reference` | — | invalid_request naming a missing required parameter (one of projectName, reference); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-project_dependencies-missing — project_dependencies: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `project_dependencies` | — | invalid_request naming a missing required parameter (one of projectName); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-project_info-missing — project_info: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `project_info` | — | invalid_request naming a missing required parameter (one of projectName); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-project_remove_file-missing — project_remove_file: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `project_remove_file` | — | invalid_request naming a missing required parameter (one of projectName, filePath); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-project_remove_reference-missing — project_remove_reference: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `project_remove_reference` | — | invalid_request naming a missing required parameter (one of projectName, reference); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-rebuild_solution-type — rebuild_solution: wrong JSON type for waitForBuildToFinish

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `rebuild_solution` | `{"waitForBuildToFinish": "not-a-boolean"}` | invalid_request naming waitForBuildToFinish |

**Expected result**: Rejected with invalid_request naming waitForBuildToFinish; no state change.

**Independent oracle**: State reads unchanged.

### S90-rename_symbol_apply-missing — rename_symbol_apply: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `rename_symbol_apply` | — | invalid_request naming a missing required parameter (one of documentPath, line, column, newName); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-rename_symbol_apply-type — rename_symbol_apply: wrong JSON type for line

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `rename_symbol_apply` | `{"documentPath": "x", "column": 1, "newName": "x", "line": "not-a-integer"}` | invalid_request naming line |

**Expected result**: Rejected with invalid_request naming line; no state change.

**Independent oracle**: State reads unchanged.

### S90-rename_symbol_preview-missing — rename_symbol_preview: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `rename_symbol_preview` | — | invalid_request naming a missing required parameter (one of documentPath, line, column, newName); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-rename_symbol_preview-type — rename_symbol_preview: wrong JSON type for line

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `rename_symbol_preview` | `{"documentPath": "x", "column": 1, "newName": "x", "line": "not-a-integer"}` | invalid_request naming line |

**Expected result**: Rejected with invalid_request naming line; no state change.

**Independent oracle**: State reads unchanged.

### S90-selection_set-type — selection_set: wrong JSON type for startLine

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `selection_set` | `{"startLine": "not-a-integer"}` | invalid_request naming startLine |

**Expected result**: Rejected with invalid_request naming startLine; no state change.

**Independent oracle**: State reads unchanged.

### S90-session_automation_control-missing — session_automation_control: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `session_automation_control` | — | invalid_request naming a missing required parameter (one of sessionId); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-session_automation_control-type — session_automation_control: wrong JSON type for paused

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `session_automation_control` | `{"sessionId": "x", "paused": "not-a-boolean"}` | invalid_request naming paused |

**Expected result**: Rejected with invalid_request naming paused; no state change.

**Independent oracle**: State reads unchanged.

### S90-solution_add_project-missing — solution_add_project: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `solution_add_project` | — | invalid_request naming a missing required parameter (one of projectPath); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-solution_open-missing — solution_open: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `solution_open` | — | invalid_request naming a missing required parameter (one of path); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-solution_remove_project-missing — solution_remove_project: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `solution_remove_project` | — | invalid_request naming a missing required parameter (one of projectName); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-startup_project_set-missing — startup_project_set: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `startup_project_set` | — | invalid_request naming a missing required parameter (one of projectName); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-symbol_context-missing — symbol_context: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `symbol_context` | — | invalid_request naming a missing required parameter (one of documentPath, line, column); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-symbol_context-type — symbol_context: wrong JSON type for line

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `symbol_context` | `{"documentPath": "x", "column": 1, "line": "not-a-integer"}` | invalid_request naming line |

**Expected result**: Rejected with invalid_request naming line; no state change.

**Independent oracle**: State reads unchanged.

### S90-task_list_add-missing — task_list_add: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `task_list_add` | — | invalid_request naming a missing required parameter (one of description); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-task_list_get-type — task_list_get: wrong JSON type for includeCommentTasks

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `task_list_get` | `{"includeCommentTasks": "not-a-boolean"}` | invalid_request naming includeCommentTasks |

**Expected result**: Rejected with invalid_request naming includeCommentTasks; no state change.

**Independent oracle**: State reads unchanged.

### S90-task_list_remove-missing — task_list_remove: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `task_list_remove` | — | invalid_request naming a missing required parameter (one of index); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-task_list_remove-type — task_list_remove: wrong JSON type for index

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `task_list_remove` | `{"index": "not-a-integer"}` | invalid_request naming index |

**Expected result**: Rejected with invalid_request naming index; no state change.

**Independent oracle**: State reads unchanged.

### S90-task_list_set_checked-missing — task_list_set_checked: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `task_list_set_checked` | — | invalid_request naming a missing required parameter (one of index, checked); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-task_list_set_checked-type — task_list_set_checked: wrong JSON type for index

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `task_list_set_checked` | `{"checked": true, "index": "not-a-integer"}` | invalid_request naming index |

**Expected result**: Rejected with invalid_request naming index; no state change.

**Independent oracle**: State reads unchanged.

### S90-test_coverage_file-missing — test_coverage_file: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `test_coverage_file` | — | invalid_request naming a missing required parameter (one of runId, path); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-test_coverage_file-type — test_coverage_file: wrong JSON type for offset

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `test_coverage_file` | `{"runId": "x", "path": "x", "offset": "not-a-integer"}` | invalid_request naming offset |

**Expected result**: Rejected with invalid_request naming offset; no state change.

**Independent oracle**: State reads unchanged.

### S90-test_coverage_results-missing — test_coverage_results: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `test_coverage_results` | — | invalid_request naming a missing required parameter (one of runId); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-test_coverage_results-type — test_coverage_results: wrong JSON type for offset

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `test_coverage_results` | `{"runId": "x", "offset": "not-a-integer"}` | invalid_request naming offset |

**Expected result**: Rejected with invalid_request naming offset; no state change.

**Independent oracle**: State reads unchanged.

### S90-test_coverage_run-missing — test_coverage_run: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `test_coverage_run` | — | invalid_request naming a missing required parameter (one of projectName); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-test_debug-type — test_debug: wrong JSON type for attachTimeoutSeconds

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `test_debug` | `{"attachTimeoutSeconds": "not-a-integer"}` | invalid_request naming attachTimeoutSeconds |

**Expected result**: Rejected with invalid_request naming attachTimeoutSeconds; no state change.

**Independent oracle**: State reads unchanged.

### S90-test_results_page-missing — test_results_page: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `test_results_page` | — | invalid_request naming a missing required parameter (one of runId); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-test_results_page-type — test_results_page: wrong JSON type for offset

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `test_results_page` | `{"runId": "x", "offset": "not-a-integer"}` | invalid_request naming offset |

**Expected result**: Rejected with invalid_request naming offset; no state change.

**Independent oracle**: State reads unchanged.

### S90-thread_get_callstack-missing — thread_get_callstack: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `thread_get_callstack` | — | invalid_request naming a missing required parameter (one of threadId); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-thread_get_callstack-type — thread_get_callstack: wrong JSON type for threadId

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `thread_get_callstack` | `{"threadId": "not-a-integer"}` | invalid_request naming threadId |

**Expected result**: Rejected with invalid_request naming threadId; no state change.

**Independent oracle**: State reads unchanged.

### S90-thread_set_frozen-missing — thread_set_frozen: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `thread_set_frozen` | — | invalid_request naming a missing required parameter (one of threadId, frozen); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-thread_set_frozen-type — thread_set_frozen: wrong JSON type for threadId

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `thread_set_frozen` | `{"frozen": true, "threadId": "not-a-integer"}` | invalid_request naming threadId |

**Expected result**: Rejected with invalid_request naming threadId; no state change.

**Independent oracle**: State reads unchanged.

### S90-thread_switch-missing — thread_switch: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `thread_switch` | — | invalid_request naming a missing required parameter (one of threadId); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-thread_switch-type — thread_switch: wrong JSON type for threadId

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `thread_switch` | `{"threadId": "not-a-integer"}` | invalid_request naming threadId |

**Expected result**: Rejected with invalid_request naming threadId; no state change.

**Independent oracle**: State reads unchanged.

### S90-tracepoint_data-type — tracepoint_data: wrong JSON type for afterSequence

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_data` | `{"afterSequence": "not-a-integer"}` | invalid_request naming afterSequence |

**Expected result**: Rejected with invalid_request naming afterSequence; no state change.

**Independent oracle**: State reads unchanged.

### S90-tracepoint_data_clear-type — tracepoint_data_clear: wrong JSON type for all

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_data_clear` | `{"all": "not-a-boolean"}` | invalid_request naming all |

**Expected result**: Rejected with invalid_request naming all; no state change.

**Independent oracle**: State reads unchanged.

### S90-tracepoint_set-missing — tracepoint_set: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | — | invalid_request naming a missing required parameter (one of documentPath, line, message); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-tracepoint_set-type — tracepoint_set: wrong JSON type for line

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "x", "message": "x", "line": "not-a-integer"}` | invalid_request naming line |

**Expected result**: Rejected with invalid_request naming line; no state change.

**Independent oracle**: State reads unchanged.

### S90-ui_capture_region-missing — ui_capture_region: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp-wu |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `ui_capture_region` | — | invalid_request naming a missing required parameter (one of x, y, width, height); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-ui_capture_region-type — ui_capture_region: wrong JSON type for x

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp-wu |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `ui_capture_region` | `{"y": 1, "width": 1, "height": 1, "x": "not-a-integer"}` | invalid_request naming x |

**Expected result**: Rejected with invalid_request naming x; no state change.

**Independent oracle**: State reads unchanged.

### S90-ui_click-missing — ui_click: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp-wu |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `ui_click` | — | invalid_request naming a missing required parameter (one of selector); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-ui_double_click-missing — ui_double_click: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp-wu |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `ui_double_click` | — | invalid_request naming a missing required parameter (one of selector); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-ui_drag-missing — ui_drag: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp-wu |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `ui_drag` | — | invalid_request naming a missing required parameter (one of selector, x, y); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-ui_drag-type — ui_drag: wrong JSON type for x

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp-wu |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `ui_drag` | `{"selector": "x", "y": 1, "x": "not-a-integer"}` | invalid_request naming x |

**Expected result**: Rejected with invalid_request naming x; no state change.

**Independent oracle**: State reads unchanged.

### S90-ui_find_elements-type — ui_find_elements: wrong JSON type for timeoutMilliseconds

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp-wu |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `ui_find_elements` | `{"timeoutMilliseconds": "not-a-integer"}` | invalid_request naming timeoutMilliseconds |

**Expected result**: Rejected with invalid_request naming timeoutMilliseconds; no state change.

**Independent oracle**: State reads unchanged.

### S90-ui_get_tree-type — ui_get_tree: wrong JSON type for timeoutMilliseconds

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp-wu |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `ui_get_tree` | `{"timeoutMilliseconds": "not-a-integer"}` | invalid_request naming timeoutMilliseconds |

**Expected result**: Rejected with invalid_request naming timeoutMilliseconds; no state change.

**Independent oracle**: State reads unchanged.

### S90-ui_invoke-missing — ui_invoke: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp-wu |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `ui_invoke` | — | invalid_request naming a missing required parameter (one of selector); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-ui_right_click-missing — ui_right_click: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp-wu |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `ui_right_click` | — | invalid_request naming a missing required parameter (one of selector); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-ui_send_keys-missing — ui_send_keys: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp-wu |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `ui_send_keys` | — | invalid_request naming a missing required parameter (one of text); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-ui_set_value-missing — ui_set_value: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp-wu |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `ui_set_value` | — | invalid_request naming a missing required parameter (one of selector, text); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-ui_wait_for_element-type — ui_wait_for_element: wrong JSON type for timeoutMilliseconds

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp-wu |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `ui_wait_for_element` | `{"timeoutMilliseconds": "not-a-integer"}` | invalid_request naming timeoutMilliseconds |

**Expected result**: Rejected with invalid_request naming timeoutMilliseconds; no state change.

**Independent oracle**: State reads unchanged.

### S90-ui_wait_idle-type — ui_wait_idle: wrong JSON type for timeoutMilliseconds

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp-wu |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `ui_wait_idle` | `{"timeoutMilliseconds": "not-a-integer"}` | invalid_request naming timeoutMilliseconds |

**Expected result**: Rejected with invalid_request naming timeoutMilliseconds; no state change.

**Independent oracle**: State reads unchanged.

### S90-vs_close_instance-type — vs_close_instance: wrong JSON type for timeoutSeconds

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `vs_close_instance` | `{"timeoutSeconds": "not-a-integer"}` | invalid_request naming timeoutSeconds |

**Expected result**: Rejected with invalid_request naming timeoutSeconds; no state change.

**Independent oracle**: State reads unchanged.

### S90-vs_events-type — vs_events: wrong JSON type for afterSequence

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `vs_events` | `{"afterSequence": "not-a-integer"}` | invalid_request naming afterSequence |

**Expected result**: Rejected with invalid_request naming afterSequence; no state change.

**Independent oracle**: State reads unchanged.

### S90-vs_get_logs-type — vs_get_logs: wrong JSON type for maxFiles

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `vs_get_logs` | `{"maxFiles": "not-a-integer"}` | invalid_request naming maxFiles |

**Expected result**: Rejected with invalid_request naming maxFiles; no state change.

**Independent oracle**: State reads unchanged.

### S90-vs_get_usage_summary-type — vs_get_usage_summary: wrong JSON type for includeFailures

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `vs_get_usage_summary` | `{"includeFailures": "not-a-boolean"}` | invalid_request naming includeFailures |

**Expected result**: Rejected with invalid_request naming includeFailures; no state change.

**Independent oracle**: State reads unchanged.

### S90-vs_launch_instance-type — vs_launch_instance: wrong JSON type for experimental

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `vs_launch_instance` | `{"experimental": "not-a-boolean"}` | invalid_request naming experimental |

**Expected result**: Rejected with invalid_request naming experimental; no state change.

**Independent oracle**: State reads unchanged.

### S90-watch_add-missing — watch_add: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `watch_add` | — | invalid_request naming a missing required parameter (one of expression); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-watch_add-type — watch_add: wrong JSON type for stackFrame

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `watch_add` | `{"expression": "x", "stackFrame": "not-a-integer"}` | invalid_request naming stackFrame |

**Expected result**: Rejected with invalid_request naming stackFrame; no state change.

**Independent oracle**: State reads unchanged.

### S90-watch_list-type — watch_list: wrong JSON type for stackFrame

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `watch_list` | `{"stackFrame": "not-a-integer"}` | invalid_request naming stackFrame |

**Expected result**: Rejected with invalid_request naming stackFrame; no state change.

**Independent oracle**: State reads unchanged.

### S90-watch_remove-missing — watch_remove: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `watch_remove` | — | invalid_request naming a missing required parameter (one of expression); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-web_blazor_trigger_event-missing — web_blazor_trigger_event: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp-wu |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `web_blazor_trigger_event` | — | invalid_request naming a missing required parameter (one of selector, eventName); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-web_blazor_wait_ready-type — web_blazor_wait_ready: wrong JSON type for timeoutMilliseconds

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp-wu |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `web_blazor_wait_ready` | `{"timeoutMilliseconds": "not-a-integer"}` | invalid_request naming timeoutMilliseconds |

**Expected result**: Rejected with invalid_request naming timeoutMilliseconds; no state change.

**Independent oracle**: State reads unchanged.

### S90-web_dom_query-missing — web_dom_query: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp-wu |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `web_dom_query` | — | invalid_request naming a missing required parameter (one of selector); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-web_element_click-missing — web_element_click: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp-wu |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `web_element_click` | — | invalid_request naming a missing required parameter (one of selector); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-web_element_set_value-missing — web_element_set_value: required arguments omitted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp-wu |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `web_element_set_value` | — | invalid_request naming a missing required parameter (one of selector, text); reporting the first missing parameter is valid |

**Expected result**: Rejected before reaching VS with invalid_request and the missing parameter; no state change.

**Independent oracle**: State reads of the affected feature are unchanged.

### S90-window_list-type — window_list: wrong JSON type for includeObjectKind

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | — |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `window_list` | `{"includeObjectKind": "not-a-boolean"}` | invalid_request naming includeObjectKind |

**Expected result**: Rejected with invalid_request naming includeObjectKind; no state change.

**Independent oracle**: State reads unchanged.
