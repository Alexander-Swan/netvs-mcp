# Breakpoints And Tracepoints

```json
breakpoint_set({ "documentPath": "D:\\Work\\App\\Program.cs", "line": 42, "sessionId": "..." })
breakpoint_list({ "sessionId": "..." })
breakpoint_remove({ "documentPath": "...", "line": 42, "sessionId": "..." })
breakpoint_enable({ "documentPath": "...", "line": 42, "enabled": false, "sessionId": "..." })
breakpoint_group_list({ "sessionId": "..." })
breakpoint_group_enable({ "groupName": "scenario-name", "enabled": false, "continueExecution": true, "sessionId": "..." })
breakpoint_group_remove({ "groupName": "scenario-name", "sessionId": "..." })
```

Useful `breakpoint_set` options include `condition`, `actionMessage`, `continueAfterAction`, `hitCount`, `hitCountType`, and `groupName`.

Pass conditions as literal code expressions, not HTML-encoded text: use `count > 3`, `a && b`, and `x => x.Id == id`.

For inspection, prefer a breakpoint on or after the line where the needed values are available. Do not stop before variables are declared and then manually reconstruct their values when stepping or moving the breakpoint would expose the live runtime values.

Group breakpoints created for one investigation. When finished, disable or remove only the breakpoints you created. Clear that investigation's collected messages with `tracepoint_data_clear` unless preservation is requested; removing tracepoints does not clear their results. Then continue execution if the debuggee is paused and the user did not ask to stop.

If a breakpoint does not bind, use `module_list` in break mode to check the loaded binary path and symbol association, then request symbol-search diagnostics if needed. See `modules-symbols.md`; loaded symbols alone do not guarantee a bindable source line.

After breakpoint mutations, re-list breakpoints when you need to confirm the resulting state.

Create continuing tracepoints with `tracepoint_set(documentPath: ..., line: ..., message: ..., groupName: ..., filePath: ..., session: ...)`; omit filePath to retain hits in memory. For collected messages, use `tracepoint_data(groupName: ...)` or select a source location. See [tracepoint results](tracepoint-results.md) for collection status, paging and cleanup.

Use `tracepoint_remove(name: ..., session: ...)` for one exact tracepoint or `tracepoint_remove(groupName: ..., session: ...)` for a group. Optional `filePath` dumps retained memory-backed data before removal; already file-backed points are only removed. Stopping breakpoints and existing trace files are preserved.
