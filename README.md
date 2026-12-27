# NetVsMcp

NetVsMcp connects MCP clients to live Visual Studio sessions on your Windows machine. It provides editor buffers, Roslyn navigation, build diagnostics, test execution, and debugger control through an extension-hosted loopback endpoint.

🎉 **New in 2.5: the standalone broker is gone for good!** All your Visual Studio instances with the extension are still discovered and managed together, using the same MCP endpoints and session routing.

Install the Visual Studio extension once. There is no separate broker app, MSI, or tray process to run. One VS instance hosts the endpoint and routes calls over named pipes to your other instances, with automatic takeover when the router exits. Register your MCP client once, then route calls by session ID, solution path, or solution name.

IDE operations run locally. NetVsMcp does not send source code or debugger values to a hosted service; your MCP client's own data handling still applies. Optional usage analytics remain local and are disabled by default. Package searches, restores, and update checks can contact their respective services.

## Install and connect

1. Install NetVsMcp from the [Visual Studio Marketplace](https://marketplace.visualstudio.com/items?itemName=AlexSwan.NetVS-mcp), or install a VSIX from the [releases](https://github.com/Alexander-Swan/netvs-mcp/releases).
2. Open Visual Studio. One extension instance becomes the router; another takes over if that instance exits.
3. The window opens on **Clients** on first installation. Reopen it through the **NetVsMcp status icon** beside the session count or **Tools > NetVsMcp**. Register your MCP client from **Clients**, or configure HTTP manually:

```json
{
  "mcpServers": {
    "netvs": {
      "type": "http",
      "url": "http://127.0.0.1:5050/mcp"
    },
    "netvs-web-automation": {
      "type": "http",
      "url": "http://127.0.0.1:5050/mcp-wu"
    }
  }
}
```

The `netvs-web-automation` entry is optional: `/mcp-wu` provides debuggee UI and browser automation. Omit that entry if you do not need those tools. Both endpoints are available while at least one VS instance has the extension loaded. Upgrades stop the matching-channel legacy broker and remove its per-user startup entry; existing settings and endpoint URLs are retained. See the [architecture migration](docs/extension-hosted-router.md).

The status-bar menu offers **Settings** and **Make this instance master**. Settings apply without restarting VS; port and directory changes briefly reconnect the router. Statistics are visible in Debug builds only.

See [setup](docs/SETUP.md) for installation, client registration, and troubleshooting, and the [security model](docs/SECURITY.md) for the local trust boundary.

## Capabilities

- **Live editing and navigation:** read unsaved buffers, inspect symbols, find references, and apply edits. Safe-edit previews support developer approval; code actions support snapshot-bound preview, application, and verified recovery.
- **Builds and diagnostics:** build solutions or projects, read output panes and errors, cancel builds, and query compiler diagnostics for an exact document version.
- **Debugger control:** launch, attach, step, inspect chosen threads and frames, manage breakpoints and watches, capture exception evidence, and run to a guarded source location. Pause identities protect against stale inspection requests.
- **Tests and coverage:** use the CLI backend by default or explicitly select optional VS 18 Test Explorer support. Retrieve retained results and bounded line coverage; Test Explorer and coverage require their backend prerequisites.
- **Multiple sessions:** discover open instances, route explicitly, follow session events, and pause new automation mutations. Launch requests return an ownership token for later graceful close.
- **Local records:** inspect tool-call audit metadata and optional aggregate usage analytics without recording full source or debugger values in those stores.

Use `get_help` for current tool descriptions. Add `?profile=debug` (or `manage`, `read`, `edit`, `build`, `test`) to the MCP URL to reduce discovery. Profiles also restrict invocation; session routing, guides, and modal-dialog recovery remain available. `get_help(compact: true, profile: "debug")` provides a smaller help response. `netvs_doctor` checks router health and, with routing, the selected session.

## Tool coverage

| Area | Tools |
| --- | --- |
| Session management | `vs_list_sessions`, `vs_get_session`, `vs_select_session`, `vs_get_status`, `vs_ping`, `vs_events`, `session_automation_control`, `vs_get_logs`, `vs_get_usage_summary`, `netvs_doctor`, `get_status`, `get_help`, `netvs_get_best_practices`; obsolete: `vs_launch_instance`, `vs_close_instance` (start and close Visual Studio directly) |
| Documents & editor | `document_active`, `document_read`, `document_open`, `document_write`, `document_save`, `document_close`, `document_list`, `document_cleanup`, `document_outline` |
| Editor mutations | `editor_insert`, `editor_replace`, `editor_goto_line`, `selection_get`, `selection_set` |
| Safe edits, with builds run separately | `edit_preview`, `edit_approve`, `edit_reject`, `edit_list_pending` |
| Code navigation | `code_document_symbols`, `code_workspace_symbols`, `code_go_to_definition`, `code_go_to_implementation`, `code_find_references`, `find_implementations`, `rename_symbol_preview`, `rename_symbol_apply`, `call_hierarchy_get` |
| Code fixes & refactorings | `code_actions_list`, `code_actions_preview`, `code_actions_apply`, `code_actions_revert` |
| Search | `editor_find`, `find_in_files`, `open_relevant_files` |
| Build | `build_solution`, `build_project`, `build_and_get_errors`, `build_status`, `build_cancel`, `build_configuration_get`, `build_configuration_set`, `rebuild_solution`, `clean_solution`, `package_restore` |
| Diagnostics | `document_diagnostics`, `errors_list`, `output_read`, `output_write`, `output_clear`, `output_list_panes`, `diagnostics_for_document`, `diagnostics_binding_errors` |
| Task List | `task_list_get`, `task_list_add`, `task_list_remove`, `task_list_set_checked` |
| Debugger | `debug_start`, `debug_start_without_debugging`, `debug_stop`, `debug_restart`, `debug_continue`, `debug_break`, `debug_step`, `debug_run_to`, `debug_attach`, `debug_status`, `debug_exception`, `debug_source_evidence`, `debug_get_mode`, `debug_get_callstack`, `debug_select_frame`, `debug_get_locals`, `debug_evaluate`, `debug_expand`, `debug_eval_many`, `debug_set_variable`, `debug_snapshot`, `debug_wait_for_break`, `debug_hot_reload_apply`, `module_list` |
| Breakpoints | `breakpoint_set`, `breakpoint_list`, `breakpoint_diagnostics`, `breakpoint_remove`, `breakpoint_enable`, `breakpoint_group_list`, `breakpoint_group_enable`, `breakpoint_group_remove` |
| Threads & processes | `debug_get_threads`, `thread_switch`, `thread_get_callstack`, `thread_set_frozen`, `parallel_stacks`, `parallel_watch`, `process_list_debugged`, `process_list_local`, `process_detach`, `process_terminate` |
| Watches & immediate | `watch_add`, `watch_list`, `watch_remove`, `immediate_execute` |
| Exceptions | `exception_settings_get`, `exception_settings_set` |
| Solution & projects | `solution_info`, `solution_overview`, `solution_open`, `solution_close`, `solution_add_project`, `solution_remove_project`, `project_list`, `project_info`, `project_dependencies`, `project_add_file`, `project_remove_file`, `project_add_reference`, `project_remove_reference`, `startup_project_get`, `startup_project_set` |
| NuGet | `nuget_list`, `nuget_search`, `nuget_install`, `nuget_update`, `nuget_uninstall` |
| Tests | `test_discover`, `test_run` (single case), `test_debug`, `test_run_and_get_results`, `test_results_page`, `test_coverage_run`, `test_coverage_results`, `test_coverage_file` |
| Git context | `git_context` |
| Snapshots | `vs_context_snapshot`, `symbol_context`, `debug_snapshot` |
| Console | `console_get_info`, `console_read`, `console_send` |
| Visual Studio modal dialogs | `dialog_list`, `dialog_respond` (also integrated with `debug_status`, `debug_exception`, `debug_get_mode`, `debug_snapshot`, and `debug_wait_for_break`) |
| Visual Studio UI | `window_activate`, `window_list`, `toolwindow_show`, `toolwindow_hide`, `execute_command`, `format_and_organize` |
| Debuggee UI automation (`/mcp-wu`) | `ui_capture_window`, `ui_capture_region`, `ui_snapshot`, `ui_get_tree`, `ui_find_elements`, `ui_get_element`, `ui_click`, `ui_double_click`, `ui_right_click`, `ui_drag`, `ui_set_value`, `ui_invoke`, `ui_send_keys`, `ui_wait_for_element`, `ui_wait_idle` |
| Browser automation (`/mcp-wu`) | `web_connect`, `web_disconnect`, `web_status`, `web_navigate`, `web_screenshot`, `web_dom_get`, `web_dom_query`, `web_console`, `web_js_execute`, `web_blazor_inspect`, `web_blazor_wait_ready`, `web_blazor_get_components`, `web_blazor_get_state`, `web_blazor_trigger_event`, `web_blazor_inspect_circuit`, `web_blazor_inspect_wasm`, `web_network`, `web_element_click`, `web_element_set_value` |

Document/editor tools use `path`; navigation, diagnostics, and breakpoint tools generally use `documentPath`. Relative document paths resolve against the routed solution's directory. Call `vs_list_sessions` first when the target is uncertain, then pass the selected `sessionId` or `solutionPath`. Ambiguous routing fails instead of guessing.

## Best-practices guides

The endpoint exposes focused guides through `netvs_get_best_practices` and resources such as `guide://netvsmcp/manage-visual-studio.md`. List the guides, read the relevant entrypoint, then read only the references needed for the task. User and project instructions can refine these defaults. For learning or skill creation, read references deliberately and keep generated skills as small routers with focused references.

- [Session routing, projects, and tests](BestPractices/manage-visual-studio.md)
- [Code navigation and diagnostics](BestPractices/navigate-visual-studio.md)
- [Editing and source transformations](BestPractices/edit-visual-studio.md)
- [Builds and output](BestPractices/build-visual-studio.md)
- [Debugger inspection and control](BestPractices/debug-visual-studio.md)
- [UI, browser, and console automation](BestPractices/automate-visual-studio.md)

Debugger command timeouts do not cancel execution. If a modal dialog interrupts a command, retain its operation ID, use `dialog_list` / `dialog_respond` as appropriate, and inspect `debug_status` instead of repeating the command. See the [event and operation contract](docs/event-operation-contract.md) for identity, ordering, cancellation, and reconciliation behavior.

## Architecture

```text
MCP client
  -> loopback HTTP -> elected router in Visual Studio instance A
    -> named pipe -> Visual Studio instance A
    -> named pipe -> Visual Studio instance B
```

The elected extension hosts MCP and shared settings/statistics; each VSIX executes IDE operations in its own Visual Studio instance. Dialog inspection runs off the IDE UI thread. A per-user, per-channel mutex selects one router and persistence writer. Surviving instances reconnect and register after takeover; in-flight commands are never automatically replayed.

See the [extension-hosted router](docs/extension-hosted-router.md) for implementation order and lifecycle details. Legacy broker and installer source remains as historical reference; it is excluded from the current build and deployment path.

## Build

Contributor builds require Visual Studio extension development tooling and a .NET SDK compatible with the solution's target frameworks.

```powershell
dotnet restore .\NetVsMcp.slnx
dotnet build .\NetVsMcp.slnx
dotnet test .\tests\NetVsMcp.Broker.Tests\NetVsMcp.Broker.Tests.csproj --no-build
dotnet test .\tests\NetVsMcp.Hosting.Tests\NetVsMcp.Hosting.Tests.csproj --no-build
dotnet test .\tests\NetVsMcp.Vsix.Tests\NetVsMcp.Vsix.Tests.csproj --no-build
```

Port **5051 is for contributors only**, used by Debug builds. Normal users use the Release default, **5050**. The configurations have separate pipes, ownership, and analytics. See [contributor setup](docs/SETUP.md#build-from-source). Build and load the VSIX to run the current architecture; no separate broker launch is required.

## Live tests

[`QA/E2E/NetVsMcp.E2E.Tests`](QA/E2E/NetVsMcp.E2E.Tests/README.md) starts a real Visual Studio with the extension, calls its tools and checks what they did. Its README explains how to run, filter and add tests. The project is not part of `NetVsMcp.slnx`.

Their fixture projects, the rules for a run and a description of every test are in [`QA/`](QA/README.md).
