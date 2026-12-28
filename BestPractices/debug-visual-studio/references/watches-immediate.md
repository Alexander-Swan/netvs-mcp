# Watches And Immediate Evaluation

```json
watch_add({ "expression": "order.Total", "sessionId": "..." })
watch_list({ "sessionId": "..." })
watch_remove({ "expression": "order.Total", "sessionId": "..." })
debug_snapshot({ "include": ["watch"], "watchExpressions": ["order.Total", "order.Items.Count"], "sessionId": "..." })
immediate_execute({ "statement": "someExpression", "sessionId": "..." })
```

`immediate_execute` uses VS expression evaluation, not keystrokes, and requires a paused debugger (`dbgBreakMode`).

`watch_add` saves unevaluable watches as `$unavailable` and evaluates immediately when paused. Snapshot `watchExpressions` evaluate once without changing saved watches.

`watch_add`, `watch_list`, and `immediate_execute` accept 1-based `stackFrame`. Omit it for the selected frame; explicit targeting requires a pause and preserves selection:

```json
watch_add({ "expression": "order.Total", "stackFrame": 2, "sessionId": "..." })
watch_list({ "stackFrame": 2, "sessionId": "..." })
immediate_execute({ "statement": "order.Total", "stackFrame": 2, "sessionId": "..." })
```

Saved watches are expression text, not frame bindings. `watch_add.stackFrame` controls initial evaluation; later `watch_list` calls use their own requested/current frame. `watch_remove` takes expression text, not a frame.

Assignments, calls and statement side effects persist despite preserved selection; state changes require user authorization. Older VSIX versions return guidance for unavailable explicit contexts, never another frame's values.

These tools also accept `threadId`; frame indices then belong to that thread and default to 1. Targeted inspection preserves selection. See `inspection.md` for examples and version requirements.

Named values use strings, `$preview` objects, or `$error`; successful saves with unavailable evaluation use `$unavailable`. Save/execution failures return explained MCP errors. Duplicate/unnamed arrays retain validity flags. To retry, select an explicit user-code frame from the target thread's stack; see `inspection.md`.
