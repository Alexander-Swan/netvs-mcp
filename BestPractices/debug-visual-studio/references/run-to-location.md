# Run To A Source Location

Read `debug_status` and `process_list_debugged`. The current implementation requires one paused debugged process. Retain that process ID and the exact current `stopId`/`generation`:

```json
debug_run_to({
  "documentPath": "Program.cs",
  "line": 42,
  "expectedStopId": "<current stopId>",
  "expectedGeneration": 1,
  "expectedProcessId": 1234,
  "timeoutSeconds": 30,
  "sessionId": "<selected session>"
})
```

Creates process-filtered temporary breakpoints, continues once, waits for stop/exit/deadline, then removes only exact objects returned by creation; matching file/line alone never proves ownership. An existing enabled, unconditional stopping breakpoint can be reused unchanged (`breakpointMode: existingCallerBreakpoint`, zero owned creations), with actual stopped-source verification rather than cached names. Disabled, conditional, counted or differently filtered breakpoints are preserved/rejected, never reconfigured. Developer-changed ownership tags are preserved with incomplete cleanup. Older extensions fail explicitly; no broad-delete or unguarded-continue fallback.

Check `outcome` and `cleanup.complete`. `reachedLocation` requires an owned-breakpoint hit or verified stopped source for a reused breakpoint, in the expected process/path/line. `alreadyAtLocation` creates no artifacts and sends no execution command. Column 1 selects a line; other columns require exact bound columns. `boundAtDifferentLocation` reports engine relocation. Checksums remain unverified (`sourceMatchStatus: notVerified`); inspect module/source evidence if build/editor may differ.

`stoppedElsewhere` preserves earlier caller breakpoints/exceptions without continuing. Other outcomes: `exited`, `timedOut`, `waitCanceled`, `contextChanged`, `setupFailed`, `outcomeUnknown`. Timeout/cancellation cleans verified owned artifacts when possible, never stops the target. Read returned state; do not infer execution stopped. For incomplete cleanup, inspect evidence/breakpoints and preserve developer changes; repeating execution is not cleanup.

After disconnect, inspect the exact session's debugger state, process and breakpoints before further execution. `ownerId`, temporary group and `runTo.accepted`/`runTo.completed` identify artifacts, not durable receipts. Reconcile unknown outcomes; never replay automatically.
