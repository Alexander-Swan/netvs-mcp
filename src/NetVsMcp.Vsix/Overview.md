# NetVsMcp - MCP Tools for Visual Studio

NetVsMcp is a local MCP bridge for Visual Studio. It gives AI agents and MCP clients access to the live IDE: editor buffers, Roslyn navigation, build diagnostics, debugger control, test execution, and UI/browser automation.

🎉 **New in 2.5: the standalone broker is gone for good!** All your Visual Studio instances with the extension are still discovered and managed together, using the same MCP endpoints and session routing. Install the extension once per Visual Studio installation; routing and automatic takeover are handled inside Visual Studio.

This extension exposes a standard MCP endpoint on loopback (`http://127.0.0.1:5050/mcp`). One Visual Studio instance hosts the router; your other instances connect over named pipes. IDE requests run locally. Optional aggregate usage analytics stay on your machine and are disabled by default. Your MCP client's data handling still applies.

NetVsMcp does not use repo-local configuration files and does not require separate MCP client configuration for each Visual Studio instance. Register the endpoint once, then target open Visual Studio sessions by session ID, solution path, or solution name.

Click the **NetVsMcp status icon** beside the session count for a themed menu with **Settings**, **Make this instance master**, and access to the management window. The count shows `R5` on the router and `5` on other instances when five sessions are connected. **Tools > NetVsMcp** opens the same window for sessions and client registration. Statistics are available in Debug builds only. No separate broker app, MSI, or tray process is required.

## Setup

The elected router hosts MCP and routes requests; each extension executes IDE operations inside its own Visual Studio instance.

1. Install the [NetVsMcp Visual Studio extension](https://marketplace.visualstudio.com/items?itemName=AlexSwan.NetVS-mcp).
2. Open Visual Studio. The extension starts or connects to the elected router.
3. On first installation, the management window opens on **Clients**. You can reopen it through **Tools > NetVsMcp**, select **Clients**, and register your MCP client. You can also configure HTTP manually with the endpoint shown there, usually `http://127.0.0.1:5050/mcp`.
4. For better results, use the agent-neutral NetVsMcp best-practices guides when an agent is about to use a matching tool family. The endpoint exposes small entrypoints as MCP resources such as `guide://netvsmcp/manage-visual-studio.md`, and tool-only clients can call `netvs_get_best_practices` to list and read entrypoints or focused references.

If the router instance exits, another loaded extension takes over the same endpoint. Clients reconnect after a brief interruption. Closing the final VS instance stops the endpoint. Settings apply without restarting VS; port and directory changes briefly reconnect the router. Upgrades stop the matching-channel legacy broker and remove its startup entry.

Project source, documentation, issues, and release assets are available in the [NetVsMcp GitHub repository](https://github.com/Alexander-Swan/netvs-mcp).

## What your agent can do

### Edit & navigate
Read and write documents, apply edits to the live in-memory buffer, go to definition or implementation, find all references, search symbols across the workspace. A **safe-edit workflow** lets the agent queue a preview diff that you review and approve inside Visual Studio before anything lands in the editor.

### Build & diagnose
Trigger solution or project builds, read the live error list and output panes, cancel in-progress builds, switch build configurations, and restore NuGet packages - all from the agent.

### Debug
Full debugger control: start, stop, attach, step (into/over/out), set and manage **conditional breakpoints**, read locals and the call stack, evaluate expressions in a chosen thread and frame, manage watches, switch threads, freeze/thaw threads, inspect parallel stacks, and take structured snapshots of debugger state.

### Solution, projects & tests
Query solution structure, project dependencies, and NuGet packages. Discover and run tests, debug a filtered test under the Visual Studio debugger, and read results.

## Tool highlights

| Area | Example tools |
| --- | --- |
| Documents | `document_read`, `document_write`, `document_outline`, `editor_goto_line` |
| Safe edits | `edit_preview`, `edit_approve`, `edit_reject` |
| Navigation | `code_go_to_definition`, `code_find_references`, `code_workspace_symbols`, `rename_symbol_apply` |
| Build | `build_solution`, `build_and_get_errors`, `errors_list`, `output_read` |
| Debugger | `debug_start`, `debug_step`, `debug_evaluate`, `debug_get_locals`, `debug_snapshot` |
| Breakpoints | `breakpoint_set`, `breakpoint_enable`, `breakpoint_group_list` |
| Threads | `thread_switch`, `thread_set_frozen`, `parallel_stacks` |
| Tests | `test_discover`, `test_run_and_get_results`, `test_debug` |
| NuGet | `nuget_search`, `nuget_install`, `nuget_update` |

See the current tool list in the [project README](https://github.com/Alexander-Swan/netvs-mcp#tool-coverage), or call `get_help` from your MCP client.

## Project

[Source, documentation, issue tracker, and releases](https://github.com/Alexander-Swan/netvs-mcp).
