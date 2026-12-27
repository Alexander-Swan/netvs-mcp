# S16 Modal dialogs — regression cases

Dialog listing and response, blocked operation recovery.

1 case. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [REG-021](#reg-021--dialog-ids-stay-stable) | Dialog ids stay stable | P0 | regression | FX-CONSOLE |

### REG-021 — Dialog ids stay stable

| Field | Value |
|---|---|
| Area | Regression |
| Priority | P0 |
| Type | regression |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |
| Guards defect | Dialog ids changed when debug_status or blocked operations listed dialogs internally. |
| Fixed in | ec83670 |
| Defect status | fixed |
| Related | S16-001 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `dialog_list` | — | [] (no supported dialog is open before the case starts) |
| 2 | `execute_command` | `{"commandName": "File.OpenFile"}` | error code dialog_blocked within a few seconds; metadata has dialogs (the Open File dialog: title, dialogId, buttons with buttonId/name/isEnabled) and an operationId; the message says not to issue the command again — capture: operationId, dialogId, cancelButtonId, dialogId=..dialogs.[0].dialogId, cancelButtonId=..dialogs.[0].buttons.[?name=Cancel].buttonId, operationId=..operationId |
| 3 | `dialog_list` | — | the dialog_blocked dialogId and button ids |
| 4 | `debug_status` | — | dbgModalBlock with the same dialog ids (an internal listing) |
| 5 | `dialog_list` | — | still the same ids |
| 6 | `dialog_respond` | `{"dialogId": "${dialogId}", "buttonId": "${cancelButtonId}"}` | success |

**Expected result**: Ids are stable while the dialog is open, across internal listings.

**Independent oracle**: dialog_list.
