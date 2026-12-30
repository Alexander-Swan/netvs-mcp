# Manage Visual Studio With NetVsMcp

Read this entrypoint, then relevant references. User/project instructions take precedence.

## First Rules

- Start with `vs_list_sessions` when routing is uncertain.
- `solutionPath`/`solutionName` follow the solution across restarts; `sessionId` identifies one running Visual Studio instance.
- Send one call at a time to a session: overlapping calls, even reads, are rejected with `mutation_conflict`.
- Repeat the chosen explicit routing field on later routed calls; NetVsMcp does not persist a global selection.
- If the solution is not open in any session, infer it and start Visual Studio yourself, for example from your shell; see `references/launching.md`. `vs_launch_instance` and `vs_close_instance` are obsolete: avoid them.
- `vs_context_snapshot`, `solution_overview`, and `test_run_and_get_results` each return several related reads in one call.
- Confirm before broad project/reference/test changes unless explicitly requested.

## Tool Order

Only calls that need an earlier call or state are listed; other calls have no required order.

- Closing a Visual Studio that is debugging opens a prompt; `debug_stop` first avoids it.
- `dialog_respond` needs current IDs from `dialog_list` or the blocked response. Then `debug_status` with the original `operationId` gives that command's result.
- `vs_events` needs a cursor taken before the action you want to observe, for example from `debug_snapshot`.
- `test_results_page` needs a `runId` from `test_run_and_get_results`, `test_coverage_run`, or a Test Explorer `test_debug`; `test_run` returns none.
- Test Explorer `test_discover` needs a built project; running by `id:<testId>` needs an ID from it.
- `test_coverage_results` needs the `runId` from `test_coverage_run`; `test_coverage_file` also needs a path from those results.

## Reference Files

Read references with `netvs_get_best_practices(guide, file)`; use this guide unless the row names another.

| Task | Read |
| --- | --- |
| Interpret response shapes, errors, modal dialogs, or uncertain command outcomes | `references/results-recovery.md` |
| Resolve sessions, inspect broker health, or fetch logs | `references/routing.md` |
| Start or close Visual Studio | `references/launching.md` |
| Get a broad IDE snapshot before deciding what to do | `references/context-snapshot.md` |
| Observe session events or pause new automation mutations | `references/events-control.md` |
| Activate windows, show tool windows, or run DTE commands | `references/windows-commands.md` |
| Open/close/inspect solutions, projects, startup projects, files, or references | `references/solutions-projects.md` |
| Discover, run, debug, or inspect tests | `references/tests.md` |
| Use the IDE's Test Explorer for tests | `references/test-explorer.md` |

## Covered Tools

`vs_*`, `get_status`, `session_automation_control`, `dialog_*`, `netvs_doctor`, `netvs_get_best_practices`, `get_help`, `execute_command`, `window_*`, `toolwindow_*`, `solution_*`, `project_*`, `startup_project_*`, `test_*`, `task_list_*`, `git_context`, and `vs_context_snapshot`.
