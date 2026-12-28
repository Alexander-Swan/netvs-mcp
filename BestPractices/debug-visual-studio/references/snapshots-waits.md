# Snapshots And Waiting

Use `debug_snapshot` for state/inspection after step, continue or break:

```json
debug_snapshot({ "action": "stepOver", "include": ["callStack"], "sessionId": "..." })
debug_snapshot({ "action": "stepOver", "include": ["watch"], "watchExpressions": ["count", "request.Id"], "sessionId": "..." })
debug_snapshot({ "include": ["locals"], "sessionId": "..." })
```

## Shared Defaults

- Omit `action` for read-only inspection. `debug_snapshot` also accepts `stepInto`, `stepOver`, `stepOut`, `continue`, or `break`.
- Omit `include` for call stack; `[]` returns state only. Sections: `callStack`, `locals`, `breakpoints`, `watch`, `threads`, `parallelStacks`, `parallelWatch`, `modules`. Locals/modules are opt-in; use `watch`/`watchExpressions` for targeted values.
- Call stacks default to two frames. Use `maxFrames` for deeper callers; `callStack.hasMore` reports omitted frames.
- Optional `threadId` targets stack, locals, and watches; `stackFrame` targets locals/watches. Other sections retain their scope. See [inspection](inspection.md) for targeting and [context](inspection-context.md) for `includeContext` and pause guards. Inspection preserves selection; an explicit action still advances execution.
- `moduleOptions` (`processId`, `name`, `includeSymbolLoadInformation`) applies only when modules are included, independently of thread/frame. See [modules and symbols](modules-symbols.md) for interpretation and support limits.

For events, use `include: []` and pass the coherent `state.eventCursor.epoch`/`watermark` to `vs_events` as `epoch`/`afterSequence`. Gaps/changed epochs require a fresh read-only snapshot, never replayed execution. `debug_status` also supplies coherent cursors; legacy, modal or stale observations may omit them. Never pair unrelated reads to fabricate one. See [session events](../../manage-visual-studio/references/events-control.md) for paging/timeouts. Break events may precede frame readiness; use bounded read-only probes.

MCP JSON has no `compact` argument or `success`/`value` envelope. Identical child states and matching cursor session IDs inherit enclosing state; distinct observations remain explicit. Locations use solution-relative `file:line:column` or absolute external paths. Locals/watches use expression-keyed debugger strings, `$preview` objects and `$error` values; duplicate/unnamed expressions retain arrays. Guards, diagnostics and pagination remain. Request `includeContext` for process/thread/frame identity.

While paused, `state.breakReason` reports `breakpoint`, `stepCompleted`, `exception`, `manualPause`, `unknown`, or `other`. It is null outside break mode or when an older extension does not supply it.

Wait for a breakpoint server-side instead of asking the user to tell you when it hits:

```json
debug_continue({ "timeoutSeconds": 30, "sessionId": "..." })
```

The reply has the file, line and function of the stop. When the program needs another call of yours to get there, or for a snapshot with the stop, resume without waiting and wait separately:

```json
debug_continue({ "timeoutSeconds": 0, "sessionId": "..." })
debug_wait_for_break({ "timeoutSeconds": 30, "include": ["callStack"], "sessionId": "..." })
```

Timeout succeeds with `timedOut: true`; wait again when reasonable. Waiting never starts, resumes or cancels execution. For `dbgModalBlock`, use authorized returned dialog/button IDs, then `debug_status` with any `operationId`; never replay the action.

Attachment/engine transitions can report break mode before usable frames. Updated extensions return `inspection_unavailable` for missing frame objects; `debug_wait_for_break` retries read-only inspection within the original deadline. At expiry it preserves state with `timedOut: true`, null inspection sections and `inspectionStatus`/`inspectionMessage`. This proves neither running execution nor eventual frame availability. Use `include: []` for state only; never repeat Continue, Step, launch or attach to obtain a frame.

Unguarded waits may reconcile a newer pause during collection. Explicit `expectedStopId`/`expectedGeneration` never refresh: changed pauses fail with `stale_debugger_context`.

## Verify Modules When A Breakpoint Is Reached

After `debug_start` or `debug_attach`, include `modules` in the wait request when verifying the loaded application and its symbols:

```json
debug_wait_for_break({ "include": ["callStack", "modules"], "moduleOptions": { "name": "App.dll" }, "sessionId": "..." })
```

Modules are queried once at break mode, never per poll. Check `state.mode`, `state.breakReason` and `timedOut` first. Running timeouts, ended sessions and modal dialogs omit modules. Continuing tracepoints alone cannot produce paused snapshots; use a stopping breakpoint.

Missing extension/Concord support returns `modules.supported: false`, preserving other sections; this does not prove missing binaries/symbols. Query separately with `module_list`.
