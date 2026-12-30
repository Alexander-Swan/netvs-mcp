# S16 Modal dialogs — functional cases

Dialog listing and response, blocked operation recovery.

6 cases. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [S16-001](#s16-001--list-and-respond-to-a-vs-dialog) | List and respond to a VS dialog | P0 | positive | FX-CONSOLE |
| [S16-002](#s16-002--stale-or-wrong-dialog-ids) | Stale or wrong dialog ids | P1 | negative | FX-CONSOLE |
| [S16-003](#s16-003--blocked-operation-recovers-after-the-dialog) | Blocked operation recovers after the dialog | P1 | state | FX-CONSOLE |
| [S16-C001](#s16-c001--modalrecovery-cancel-file-open-and-inspect-the-original-operation) | ModalRecovery: cancel File Open and inspect the original operation | P0 | positive | FX-CONTRACTS |
| [S16-C002](#s16-c002--dialogs-a-floating-tool-window-is-not-listed-as-one) | Dialogs: a floating tool window is not listed as one | P1 | positive | FX-CONTRACTS |
| [S16-C003](#s16-c003--dialogs-the-message-holds-no-list-contents-and-is-limited) | Dialogs: the message holds no list contents and is limited | P1 | positive | FX-CONTRACTS |

### S16-001 — List and respond to a VS dialog

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `dialog_list` | — | [] (no supported dialog is open before the case starts) |
| 2 | `execute_command` | `{"commandName": "File.OpenFile"}` | error code dialog_blocked within a few seconds; metadata has dialogs (the Open File dialog: title, dialogId, buttons with buttonId/name/isEnabled) and an operationId; the message says not to issue the command again — capture: operationId, dialogId, cancelButtonId, dialogId=..dialogs.[0].dialogId, cancelButtonId=..dialogs.[0].buttons.[?name=Cancel].buttonId, operationId=..operationId |
| 3 | `dialog_list` | — | the same dialog with the same dialogId and button ids as the dialog_blocked metadata |
| 4 | `dialog_list` | — | same ids again on repeat |
| 5 | `dialog_respond` | `{"dialogId": "${dialogId}", "buttonId": "${cancelButtonId}"}` | success: the click was sent |
| 6 | `dialog_list` | — | []: the dialog closed |
| 7 | `debug_status` | `{"operationId": "${operationId}"}` | the original execute_command operation is complete; its outcome is reported |

**Expected result**: Ids stay stable while the dialog is open; the chosen button is pressed; the pending command's outcome is recoverable.

### S16-002 — Stale or wrong dialog ids

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `dialog_list` | — | [] (no supported dialog is open before the case starts) |
| 2 | `execute_command` | `{"commandName": "File.OpenFile"}` | error code dialog_blocked within a few seconds; metadata has dialogs (the Open File dialog: title, dialogId, buttons with buttonId/name/isEnabled) and an operationId; the message says not to issue the command again — capture: operationId, dialogId, cancelButtonId, dialogId=..dialogs.[0].dialogId, cancelButtonId=..dialogs.[0].buttons.[?name=Cancel].buttonId, operationId=..operationId |
| 3 | `dialog_respond` | `{"dialogId": "stale", "buttonId": "1"}` | rejected: unknown dialogId |
| 4 | `dialog_list` | — | the Open File dialog is still open with the same dialogId |
| 5 | `dialog_respond` | `{"dialogId": "${dialogId}", "buttonId": "${cancelButtonId}"}` | success |
| 6 | `dialog_respond` | `{"dialogId": "${dialogId}", "buttonId": "${cancelButtonId}"}` | rejected: a response attempt consumed the id and the dialog is gone |
| 7 | `debug_status` | `{"operationId": "${operationId}"}` | settle the exact original File.OpenFile operation before cleanup; never replay it |

**Expected result**: No dialog is closed by a stale or consumed id.

### S16-003 — Blocked operation recovers after the dialog

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | state |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `dialog_list` | — | [] (no supported dialog is open before the case starts) |
| 2 | `execute_command` | `{"commandName": "File.OpenFile"}` | error code dialog_blocked within a few seconds; metadata has dialogs (the Open File dialog: title, dialogId, buttons with buttonId/name/isEnabled) and an operationId; the message says not to issue the command again — capture: operationId, dialogId, cancelButtonId, dialogId=..dialogs.[0].dialogId, cancelButtonId=..dialogs.[0].buttons.[?name=Cancel].buttonId, operationId=..operationId |
| 3 | `dialog_respond` | `{"dialogId": "${dialogId}", "buttonId": "${cancelButtonId}"}` | success |
| 4 | `debug_status` | `{"operationId": "${operationId}"}` | operation complete: execute_command's original result, not a replay |
| 5 | `solution_info` | — | works: the open solution answers with no dialog_blocked error |
| 6 | `dialog_list` | — | [] |

**Expected result**: Modal state is reported with recoverable ids and the pending operation; after the response VS works normally.

### S16-C001 — ModalRecovery: cancel File Open and inspect the original operation

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S16_Dialogs/BlockedOperationTests.cs](../E2E/NetVsMcp.E2E.Tests/S16_Dialogs/BlockedOperationTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- File.OpenFile did not report its modal dialog.
- Blocked command has no retained operation ID.
- Debugger status did not expose modal blocking.
- Modal snapshot attempted module inspection or lost modal state.
- No enabled Cancel button was exposed. This suite currently requires English VS dialog labels.
- Status returned a different operation.
- Retained result is not the original IDE command payload.
- Retained operation state disagrees with the command result.
- Fixture did not return to design mode.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S16-C002 — Dialogs: a floating tool window is not listed as one

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `dialog_list`, `dialog_respond`, `execute_command`, `toolwindow_show`, `window_activate` |
| Execution | auto |
| C# test | [S16_Dialogs/FloatingWindowTests.cs](../E2E/NetVsMcp.E2E.Tests/S16_Dialogs/FloatingWindowTests.cs) |

**Procedure**

1. Make a tool window float, and open the Open File dialog.
2. List the dialogs.

**Expected result**: Only Open File is listed.

### S16-C003 — Dialogs: the message holds no list contents and is limited

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `debug_status`, `dialog_list`, `dialog_respond`, `execute_command` |
| Execution | auto |
| C# test | [S16_Dialogs/DialogMessageTests.cs](../E2E/NetVsMcp.E2E.Tests/S16_Dialogs/DialogMessageTests.cs) |

**Procedure**

1. Execute `Debug.AttachtoProcess` and wait 3 seconds, so that its list of processes is filled.
2. Read the dialog from the error of the command, with `dialog_list` and with `debug_status`.
3. Cancel the dialog.

**Expected result**: The message holds the texts of the dialog and at most 2000 characters. None of the three replies names a process of the list. The Cancel button is found.
