# Debug Session Control

```json
debug_status({ "sessionId": "..." })
debug_start({ "sessionId": "..." })
debug_start_without_debugging({ "sessionId": "..." })
debug_restart({ "sessionId": "..." })
debug_break({ "sessionId": "..." })
debug_continue({ "timeoutSeconds": 30, "sessionId": "..." })
debug_step({ "stepKind": "Into", "sessionId": "..." })
debug_wait_for_break({ "timeoutSeconds": 30, "include": ["callStack"], "sessionId": "..." })
debug_stop({ "sessionId": "..." })
```

`dbgDesignMode` means no active debuggee. `dbgRunMode` means running. `dbgBreakMode` means paused.

`debug_start` builds the startup projects first. If the build fails, it starts nothing and returns `build_failed` with the compiler `errors`: fix them and call it again. If the build is canceled, it returns `build_canceled` instead. No separate build is needed before it. `debug_restart` does the same after it has stopped the session. `debug_start_without_debugging` does not: a failed build there opens a Visual Studio dialog.

`debug_start` can already return `stopped` with a `stopId` when a breakpoint is hit at once; read `location` with `debug_status` or a snapshot. `debug_start_without_debugging` returns the process ID, or `launched: true` with `processIdUnavailable: true` when Visual Studio does not reveal it.

`debug_continue` waits for the next stop or the end of the program, up to `timeoutSeconds` (default 30, at most 240). Read `outcome`:

- `stopped`: `location` (`file:line:column`), `function` and `breakReason` describe the new pause, `stopId` and `generation` identify it. `debug_step` returns the same.
- `exited`: the program ended.
- `timedOut`: the program still runs. Wait on with `debug_wait_for_break`; do not continue again.
- `running`: only with `timeoutSeconds: 0`, which returns as soon as the program runs. Use it when the program needs your next call, such as a click, a request or console input, to reach the stop.

`location` is missing when no frame has source. With `frameIndex`, the stop itself is in code without source, such as a library that threw, and `location` is the nearest caller.

Use `debug_wait_for_break` when you need an immediate debugger snapshot such as call stack, locals, or watches.

`debug_restart` stops the debuggee and starts a new debug session, so the restarted session supports Hot Reload like any other `debug_start`. It always starts the startup project, so it refuses a session that `debug_attach` or `test_debug` started: call `debug_stop`, then attach or debug the test again.

Treat restart as an execution mutation, not a read/retry loop. With `dbgModalBlock`, answer the owned dialog within authorization and settle the returned `operationId` using `debug_status` before examining `operation.result` or issuing another restart. A modal response can have no top-level `generation`. After completion obtain the new generation/process and discard earlier pause/frame identities. See [results and recovery](../../manage-visual-studio/references/results-recovery.md).

Continue, step, and paused-state inspection require `dbgBreakMode`; use `debug_break` only when a pause is needed and authorized. `debug_stop` in design mode returns the already-stopped state. A wait timeout does not stop execution; read the returned mode before deciding what to do next.

Confirm before `debug_stop` unless stopping was explicitly requested.
