# Build Visual Studio With NetVsMcp

Read this entrypoint, then relevant references. User/project instructions take precedence.

## First Rules

- Use explicit routing when multiple VS sessions may match.
- `build_and_get_errors` builds, waits, and returns that build's diagnostics in one call.
- Confirm before package install/update/uninstall unless explicitly requested.
- Report exit codes/messages from package operations instead of retrying blindly.

## Tool Order

Only calls that need an earlier call or state are listed; other calls have no required order.

- After a non-waiting build, `errors_list` and `output_read` are complete only once `build_status` reports it finished.
- `build_configuration_set` affects only builds started after it.
- `build_cancel` only requests cancellation; `build_status` confirms it.

## Reference Files

Read references with `netvs_get_best_practices(guide, file)`; use this guide unless the row names another.

| Task | Read |
| --- | --- |
| Interpret results or reconcile a timeout, cancellation, or blocking dialog | Guide `manage-visual-studio`, file `references/results-recovery.md` |
| Build, rebuild, clean, cancel, status, or configuration | `references/building.md` |
| Read errors or output panes | `references/errors-output.md` |
| Inspect or mutate Visual Studio Task List items | `references/task-list.md` |
| Restore packages, inspect dependencies, or manage NuGet packages | `references/packages.md` |

## Covered Tools

`build_*`, `clean_solution`, `rebuild_solution`, `errors_list`, `output_*`, `task_list_*`, `package_restore`, `project_dependencies`, `project_add_reference`, `project_remove_reference`, and `nuget_*`.
