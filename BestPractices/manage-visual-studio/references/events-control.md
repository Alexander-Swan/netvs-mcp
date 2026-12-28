# Session Events And Automation Control

Use `debug_snapshot({ "include": [], "sessionId": "..." })` for debugger state with a coherent `state.eventCursor`. `debug_status` exposes the cursor directly on its returned state. Pass the cursor's `epoch` and `watermark` as `epoch` and `afterSequence` to `vs_events`, preserving the same session route:

```json
vs_events({ "epoch": "<cursor epoch>", "afterSequence": 42, "timeoutSeconds": 30, "maxItems": 100, "sessionId": "..." })
```

`timeoutSeconds: 0` reads immediately; 1–60 waits for events. `maxItems` is 1–1000. Omitting the cursor obtains the current watermark without replaying history; capture it before a command when subsequent events must include fast completion. Advance paged reads using the last returned event's `sequence`, not the batch watermark while unread events remain. An empty page can advance to its watermark. Events are observations; a current-state snapshot alone does not prove a particular command completed.

When `requiresReconciliation` is true, obtain a fresh read-only `debug_snapshot` and resume from its cursor; reconcile build/test outcomes through their own status or retained run tools. Never repeat a mutation to repair lost events. Legacy extensions can lack events; modal or stale state can lack a cursor. Do not fabricate one by pairing unrelated reads. MCP notification support is unnecessary: events flow internally from VS to the broker. For debugger stops, `debug_wait_for_break` waits without client polling. The session keeps the latest 256 events; a cursor older than those also sets `requiresReconciliation`.

Match events by exact `kind`. Version 2.5.2 renamed the Visual Studio state events; sessions running 2.5.1 or earlier still send the old names:

| Old name | New name |
|---|---|
| `SolutionOpened` | `solution.opened` |
| `SolutionClosed` | `solution.closed` |
| `ActiveDocumentChanged` | `document.activeChanged` |
| `ActiveWindowChanged` | `window.activeChanged` |
| `DocumentSaved` | `document.saved` |
| `DebuggerModeChanged` | `debugger.modeChanged` |
| `BuildStarted` | `build.started` |
| `BuildCompleted` | `build.completed` |

`session_automation_control` requires explicit `sessionId`. Omit `paused` to inspect; `true` blocks new mutations and `false` resumes them. Reads and recovery controls (`build_cancel`, `debug_break`) remain available. Existing commands continue: inspect `activeMethod` and their domain outcomes. Pausing neither suspends the developer/debuggee nor cancels work. Current VSIX pause state lasts for the VS session, including router takeover; legacy state lasts for the router lifetime.
