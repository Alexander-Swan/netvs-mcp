# Manage Visual Studio With NetVsMcp

Read this entrypoint, then relevant references. User/project instructions take precedence.

## First Rules

- Start with `vs_list_sessions` when routing is uncertain.
- Prefer solution-based routing (`solutionPath`, then `solutionName`) for normal work; use `sessionId` only when you intentionally need a specific running Visual Studio instance.
- Repeat the chosen explicit routing field on later routed calls; NetVsMcp does not persist a global selection.
- If the solution is not open in any session, infer it and start Visual Studio yourself, for example from your shell; see `references/launching.md`. `vs_launch_instance` and `vs_close_instance` are obsolete: avoid them.
- Prefer focused combo tools such as `vs_context_snapshot`, `solution_overview`, and `test_run_and_get_results` when they match the task.
- Confirm before broad project/reference/test changes unless explicitly requested.

## Reference Files

Read references with `netvs_get_best_practices(guide, file)`; use this guide unless the row names another.

| Task | Read |
| --- | --- |
| Resolve sessions, inspect broker health, or fetch logs | `references/routing.md` |
| Start or close Visual Studio | `references/launching.md` |
| Get a broad IDE snapshot before deciding what to do | `references/context-snapshot.md` |
| Observe session events or pause new automation mutations | `references/events-control.md` |
| Activate windows, show tool windows, or run DTE commands | `references/windows-commands.md` |
| Open/close/inspect solutions, projects, startup projects, files, or references | `references/solutions-projects.md` |
| Discover, run, debug, or inspect tests | `references/tests.md` |

## Covered Tools

`vs_*`, `session_automation_control`, `netvs_doctor`, `get_help`, `execute_command`, `window_*`, `toolwindow_*`, `solution_*`, `project_*`, `startup_project_*`, `test_*`, `task_list_*`, `git_context`, and `vs_context_snapshot`.
