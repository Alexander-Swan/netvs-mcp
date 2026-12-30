# Tool Results, Errors, And Recovery

Read the tool's current description and input schema before calling it. Use the advertised MCP endpoint and parameter names; examples use placeholder paths and identities that must be replaced with observed values. User/project instructions and existing authorization govern mutations and cleanup.

## Read The MCP Result

Check MCP `isError` before treating a response as successful. JSON property names use lower camel case. Tools return a scalar, array, or object directly, without `success`/`value` wrappers. For example, `breakpoint_set` returns a name string, `debug_get_mode` normally returns a mode string, `execute_command` returns `true`, and `solution_close` returns `closed`. `console_*` tools also return their result directly. Only the `ui_*` and `web_*` tools retain a `success`/`value` envelope. Look at the reply rather than applying one response shape to every tool.

Read all relevant content blocks: guide text can accompany the JSON result. Compact scalar/array results may have no `structuredContent`. Optional/default fields can be omitted; absence of a pagination flag is not evidence of a failure. A scalar `false` has tool-specific meaning: successful `edit_approve` returns false when applied without saving.

Transport success or `isError: false` does not establish a domain outcome. Check `outcome`, debugger `mode`, `timedOut`, build/test status, and any partial-change, truncation or cleanup evidence. An accepted command is not necessarily complete; an unavailable backend is not an empty result. Keep returned session, operation, run, edit and recovery IDs for their documented lifetime.

## Recover Without Repeating Mutations

For `invalid_request`, correct the named argument against the schema. Resolve ambiguous routes using `vs_list_sessions`; changing the session changes the target. For stale debugger/document/action identities, refresh the corresponding read or preview before deciding on a new action. Do not silently omit guards to force success.

`mutation_conflict` has three causes; read the message. "Session is busy" means that another call to the same session is still running: the new call was not started or queued, so send it again after the first one returns. "Automation mutations are paused" means that `session_automation_control` paused the session. Otherwise look for a dialog as described below.

A timeout, cancellation or lost response does not prove that an execution, edit, build or test command failed to run. Reconcile through its operation ID, build status, retained test run or actual buffer/disk state. Never replay a mutation just to retrieve its result. Retry read-only queries when appropriate; their payload is still the original tool's result, not a `debug_status` operation wrapper.

## Modal-Blocked Commands

`dbgModalBlock`, `dialog_blocked`, or `mutation_conflict` can mean Visual Studio is waiting on a dialog. Use returned dialogs or `dialog_list` on the same session. A dialog's `message` holds its texts, at most 2000 characters, without the rows of its lists; `truncated` marks a message that was cut. Choose an enabled button within existing authorization; host-key, credential and destructive/save decisions can require user input. Respond with `dialog_respond(dialogId, buttonId, sessionId)`. IDs remain valid while that dialog is open and are consumed by a response; refresh them after an uncertain or rejected response.

When the original response contains `operationId` (directly or inside `operation`/metadata), poll `debug_status(operationId: ..., sessionId: ...)` for **that operation**. Wait while `operation.status` is `running`; inspect its terminal status and `operation.result` before issuing the next mutation. A dialog response alone does not prove completion. Do not interpret a missing top-level generation or outcome in a modal response as the original command's final result, and never issue another restart/continue/apply to recover it.

If no retained operation is available, inspect the relevant state and changes before deciding whether a new request is safe. Keep unresolved outcomes explicit. For event cursors and reconciliation, see [session events](events-control.md).
