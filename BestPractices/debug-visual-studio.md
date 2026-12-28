# Debug Visual Studio With NetVsMcp

Read this entrypoint, then relevant references. User/project instructions take precedence.

## First Rules

- Check `debug_status`: `dbgDesignMode` has no debuggee (start or attach); `dbgRunMode` is running (break or wait before inspection); `dbgBreakMode` is paused (inspect or step).
- For `dbgModalBlock`, use `dialog_respond` with returned `dialogId`/`buttonId` and the same session routing, choosing an enabled button within existing authorization. Then check `debug_status` with any returned `operationId`; never replay the original command. Refresh IDs with `dialog_list` after a timeout or rejected response.
- Confirm before `debug_stop`, `process_terminate`, or broad breakpoint removal unless explicitly requested.
- `debug_snapshot` can act and inspect in one call; `debug_wait_for_break` can wait and inspect in one call.
- Tracepoints record known values and order over many hits without pausing. Stopping breakpoints give stacks, locals, object expansion, stepping, and exceptions.
- While paused, step or move a breakpoint to where variables are available instead of reconstructing values manually. Keep locals opt-in; use watches for targeted values.
- Call stacks default to two frames; request `maxFrames` only for deeper callers.
- Frame-dependent tools accept optional `stackFrame` (1-based) and `threadId`; omit both for the selected frame. Explicit inspection preserves selection. See `references/inspection.md` for targeting and version requirements.
- Use `debug_select_frame` to change selection; refresh frame indices after stepping or switching threads.
- Use `module_list` in break mode to verify binaries and symbols; see `references/modules-symbols.md` for filters and engine limits.

## Tool Order

Only calls that need an earlier call or state are listed; other calls have no required order.

- Stacks, locals, evaluation, `debug_step`, and `debug_continue` need a paused debugger: a breakpoint, exception, or `debug_break`.
- `debug_continue` waits for the next stop and returns its file and line; `debug_step` returns them too. Neither needs a `debug_wait_for_break` or a call stack after it.
- When the program needs your next call to reach the stop (a click, a request, console input), use `debug_continue` with `timeoutSeconds: 0`, make that call, then `debug_wait_for_break`.
- `debug_wait_for_break` never resumes; if already paused, it returns that pause at once.
- A breakpoint or tracepoint must exist before its line runs; it can be set before or during debugging.
- `tracepoint_data` needs a tracepoint without `filePath` that was hit while debugging. Application logs do not need one: use `console_read` or `output_read`.
- `threadId` comes from `debug_get_threads`; `stackFrame` comes from that thread's call stack at the current stop.
- `debug_expand` and `debug_run_to` need the current `stopId` and `generation` from `debug_status`.
- `debug_hot_reload_apply` needs an active debug session and a source edit; evaluate the result at a new stop.
- `test_debug` needs an idle debugger. The first pause can be VSTest's own; continue once to reach your breakpoint.

## Reference Files

Read references with `netvs_get_best_practices(guide, file)`; use this guide unless the row names another.

| Task | Read |
| --- | --- |
| Interpret results, handle errors/dialogs, or reconcile a timed-out command | Guide `manage-visual-studio`, file `references/results-recovery.md` |
| Start, stop, continue, break, step, wait, or understand debugger states | `references/session-control.md` |
| Run to a source location with owned temporary breakpoint cleanup | `references/run-to-location.md` |
| Debug a specific test | `references/test-debugging.md` |
| Apply hot reload | `references/hot-reload.md` |
| Set, disable, group, remove, or clean up breakpoints/tracepoints | `references/breakpoints.md` |
| Collect repeated values without stopping for inspection; read, export or clear trace messages | `references/tracepoint-results.md` |
| Inspect breakpoint binding, bound locations, and engine warning history | `references/breakpoint-diagnostics.md` |
| Verify loaded modules, symbol status, or symbol-search diagnostics | `references/modules-symbols.md` |
| Compare loaded source checksums with disk and unsaved editor text | `references/source-evidence.md` |
| Inspect paused call stack, locals, variables, or expressions | `references/inspection.md` |
| Expand an object with bounded children and function evaluation off | `references/inspection.md` |
| Keep stack, locals, evaluations, and watches on one pause/thread/frame | `references/inspection-context.md` |
| Read exception details tied to the current pause | `references/exception-evidence.md` |
| Use `debug_snapshot` or `debug_wait_for_break` | `references/snapshots-waits.md` |
| Read or wait for session events and reconcile a cursor | Guide `manage-visual-studio`, file `references/events-control.md` |
| Use watches or immediate execution | `references/watches-immediate.md` |
| Attach, detach, list, or terminate processes, including remote transports | `references/processes-attach.md` |
| Threads, parallel stacks, or exception settings | `references/advanced-state.md` |

## Covered Tools

`debug_*`, `breakpoint_*`, `tracepoint_*`, `watch_*`, `thread_*`, `process_*`, `exception_settings_*`, `parallel_*`, `module_list`, `immediate_execute`, and `test_debug`.
