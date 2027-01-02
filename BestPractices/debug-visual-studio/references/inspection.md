# Paused-State Inspection

Inspect in `dbgBreakMode`. Step or move the breakpoint to where values are live; missing locals may be undeclared/uninitialized. Use `debug_eval_many` or snapshot watches for targeted values.

## Target A Frame

Get thread IDs from `debug_get_threads` and 1-based frame indices from `thread_get_callstack`/`debug_get_callstack`. Stacks default to two frames; use `maxFrames`/`hasMore` for deeper callers. Updated frames expose `index`/`isCurrent`.

A method that goes on after an `await` runs without its callers on the stack. `awaitedBy` then lists the methods that await it, nearest first, each at its `await`. They are not frames: no `stackFrame` index, no locals. It is absent when nothing awaits the method or the debugger cannot tell.

| Arguments | Inspection target |
| --- | --- |
| Neither `threadId` nor `stackFrame` | Selected frame, which need not be frame 1 |
| `threadId` only | Frame 1 of that thread |
| `stackFrame` only | Supplied frame of the current thread |
| Both | Supplied frame of that thread |

Inspection preserves selection/instruction position. Invalid/unavailable targets fail without fallback. Refresh indices after execution/thread switches. Explicit targeting requires updated VSIX; older versions return update/omit-selector guidance, never another frame's values.

```json
debug_get_locals({ "threadId": 42, "stackFrame": 2, "sessionId": "..." })
debug_evaluate({ "expression": "order.Total", "stackFrame": 2, "sessionId": "..." })
debug_eval_many({ "expressions": ["order.Total", "customer.Id"], "stackFrame": 2, "sessionId": "..." })
```

Locals, evaluations, variable writes, watches, and snapshots accept frame targeting. In snapshots/waits, `threadId` targets call stack, locals, and watches; `stackFrame` targets locals and watches. Other sections retain their scope. See [snapshots and waits](snapshots-waits.md) for inclusion defaults and [watches and immediate execution](watches-immediate.md) for those tools.

Use `debug_select_frame(frameIndex: ...)` only to deliberately change the selection for later calls; it persists until another debugger action changes it. Use `debug_set_variable(name: ..., value: ...)` only when the user wants runtime state changed. Expression evaluation can execute debuggee code; avoid side effects unless authorized.

A valid framework/native frame may lack evaluation context. Named values use debugger strings, `$preview`, or `{ "$error": "explanation" }`; an invalid value does not imply inspection failure. Duplicate/unnamed arrays retain validity flags. Retry in an explicit user-code frame from that thread's stack; evaluation never silently switches frames.

## Bounded Object Expansion

1. Read `stopId` and `generation` from `debug_status` or a stopped snapshot. Pass both as required `expectedStopId` and `expectedGeneration` to `debug_expand`, along with `expression` and optional thread/frame targeting.
2. Bound work with `maxChildren` (default 20), `maxDepth` (1), `maxNodes` (100), `maxValueCharacters` (1024), and `budgetMilliseconds` (1000). The elapsed budget is cooperative; synchronous engine calls can exceed it.
3. Function evaluation defaults off and auto-expand rules are disabled. Set `allowFunctionEvaluation: true` only when executing debuggee code is authorized.
4. For more children, follow the returned node's `memberPath` and pass its `nextOffset` as `childOffset`, retaining the same pause guards and frame. Incomplete/duplicate-member results expose `$value` plus `$expansion` with paths, offsets, and truncation evidence. Scalars, unexpanded objects, and failures use strings, `$preview`, and `$error` respectively.

Expansion requires an updated VSIX and never falls back to unguarded inspection. A stale guard requires reading current state before a new inspection, not replaying execution. See [inspection context](inspection-context.md) for identity and compatibility.
