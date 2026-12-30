# Threads, Parallel State, And Exceptions

```json
debug_get_threads({ "sessionId": "..." })
thread_switch({ "threadId": 8, "sessionId": "..." })
thread_get_callstack({ "threadId": 8, "sessionId": "..." })
thread_set_frozen({ "threadId": 8, "frozen": true, "sessionId": "..." })
parallel_stacks({ "sessionId": "..." })
parallel_watch({ "sessionId": "..." })
exception_settings_get({ "exceptionName": "InvalidOperationException", "sessionId": "..." })
exception_settings_set({ "exceptionName": "System.InvalidOperationException", "breakOnThrown": true, "sessionId": "..." })
```

Some debug engines do not expose thread freeze/thaw or stack frames through EnvDTE. The call then fails with the reason; report it and use available state.

`parallel_watch` evaluates the saved watches in the selected frame of the current thread, not on every thread. For another thread, call `watch_list` with `threadId`.

`exception_settings_get` returns settings keyed by exception name. A name that exists in several groups is keyed `<groupName>/<name>` instead; pass only `<name>` as `exceptionName`. It returns every exception whose name contains that text, so pass the full type name to narrow the result.

When setting an exception that is not found and `breakOnThrown` is true, the VSIX attempts to create it under Common Language Runtime Exceptions.

For locals or expressions on another thread preserving debugger selection, pass optional `threadId` and `stackFrame` to inspection tools. `threadId` alone uses frame 1; both omitted use the selected frame. See `inspection.md` for targeting, snapshot scope, and version requirements. Use `thread_switch` only for persistent selection changes.
