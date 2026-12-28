# Debug Session Control

```json
debug_status({ "sessionId": "..." })
debug_start({ "sessionId": "..." })
debug_start_without_debugging({ "sessionId": "..." })
debug_restart({ "sessionId": "..." })
debug_break({ "sessionId": "..." })
debug_continue({ "sessionId": "..." })
debug_step({ "stepKind": "Into", "sessionId": "..." })
debug_wait_for_break({ "timeoutSeconds": 30, "include": ["callStack"], "sessionId": "..." })
debug_stop({ "sessionId": "..." })
```

`dbgDesignMode` means no active debuggee. `dbgRunMode` means running. `dbgBreakMode` means paused.

`debug_start` builds the startup projects first. If the build fails, it starts nothing and returns `build_failed` with the compiler `errors`: fix them and call it again. If the build is canceled, it returns `build_canceled` instead. No separate build is needed before it. `debug_restart` and `debug_start_without_debugging` do not do this: a failed build there opens a Visual Studio dialog.

Use `debug_wait_for_break` when you need an immediate debugger snapshot such as call stack, locals, or watches.

Confirm before `debug_stop` unless stopping was explicitly requested.
