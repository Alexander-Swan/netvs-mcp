# S06 Editing and refactoring — functional cases

Direct edits, safe-edit previews/approval, rename, code actions, formatting.

26 cases. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [S06-001](#s06-001--direct-write-insert-replace-save) | Direct write, insert, replace, save | P0 | positive | FX-CONSOLE |
| [S06-002](#s06-002--goto-line-and-selection) | Goto line and selection | P1 | positive | FX-CONSOLE |
| [S06-003](#s06-003--safe-edit-preview-approve) | Safe edit preview, approve | P0 | positive | FX-CONSOLE |
| [S06-004](#s06-004--safe-edit-reject-leaves-bytes-untouched) | Safe edit reject leaves bytes untouched | P0 | positive | FX-CONSOLE |
| [S06-005](#s06-005--stale-and-duplicate-approvals) | Stale and duplicate approvals | P0 | state | FX-CONSOLE |
| [S06-006](#s06-006--rename-preview-and-apply) | Rename preview and apply | P0 | positive | FX-CONSOLE |
| [S06-007](#s06-007--code-actions-list-preview-apply-revert) | Code actions list, preview, apply, revert | P0 | positive | FX-CONSOLE |
| [S06-008](#s06-008--format-organize-and-cleanup) | Format, organize and cleanup | P1 | positive | FX-CONSOLE |
| [S06-009](#s06-009--close-dirty-document-policies) | Close dirty document policies | P1 | state | FX-CONSOLE |
| [S06-010](#s06-010--vb-edits-and-rename) | VB edits and rename | P1 | positive | FX-VB |
| [S06-C001](#s06-c001--actions-multi-document-preview-conflict-apply-and-owned-recovery) | Actions: multi-document preview conflict apply and owned recovery | P0 | positive | FX-CONTRACTS |
| [S06-C002](#s06-c002--automation-exact-code-action-preview-rejects-a-conflicting-live-edit) | Automation: exact code-action preview rejects a conflicting live edit | P0 | positive | FX-CONTRACTS |
| [S06-C003](#s06-c003--automation-code-action-apply-save-and-guarded-recovery-preserve-encoding) | Automation: code action apply save and guarded recovery preserve encoding | P0 | positive | FX-CONTRACTS |
| [S06-C004](#s06-c004--safeedits-reads-unsaved-live-buffer-instead-of-disk) | SafeEdits: reads unsaved live buffer instead of disk | P0 | positive | FX-CONTRACTS |
| [S06-C005](#s06-c005--safeedits-approves-unchanged-operation-once) | SafeEdits: approves unchanged $operation once | P0 | positive | FX-CONTRACTS |
| [S06-C006](#s06-c006--safeedits-rejects-stale-operation-and-retains-preview) | SafeEdits: rejects stale $operation and retains preview | P0 | positive | FX-CONTRACTS |
| [S06-C007](#s06-c007--safeedits-captures-unsaved-text-as-the-approval-baseline) | SafeEdits: captures unsaved text as the approval baseline | P0 | positive | FX-CONTRACTS |
| [S06-C008](#s06-c008--safeedits-first-queued-edit-invalidates-a-second-overlapping-preview) | SafeEdits: first queued edit invalidates a second overlapping preview | P0 | positive | FX-CONTRACTS |
| [S06-C009](#s06-c009--safeedits-newly-created-empty-file-conflicts-with-missing-file-preview) | SafeEdits: newly created empty file conflicts with missing-file preview | P0 | positive | FX-CONTRACTS |
| [S06-C010](#s06-c010--safeedits-deleted-file-is-not-recreated-by-stale-approval) | SafeEdits: deleted file is not recreated by stale approval | P0 | positive | FX-CONTRACTS |
| [S06-C011](#s06-c011--safeedits-unchanged-missing-file-can-be-created-and-saved-on-approval) | SafeEdits: unchanged missing file can be created and saved on approval | P0 | positive | FX-CONTRACTS |
| [S06-C012](#s06-c012--safeedits-transient-read-failure-retains-an-approval-for-retry) | SafeEdits: transient read failure retains an approval for retry | P0 | positive | FX-CONTRACTS |
| [S06-011](#s06-011--imports-organized-right-after-a-solution-opened-are-saved-as-reported) | Imports organized right after a solution opened are saved as reported | P1 | positive | FX-CONSOLE |
| [S06-C013](#s06-c013--edits-and-previews-keep-the-active-document-active) | Edits and previews keep the active document active | P1 | state | FX-CONTRACTS |
| [S06-C014](#s06-c014--code-actions-a-change-to-a-closed-file-can-be-reverted) | Code actions: a change to a closed file can be reverted | P0 | positive | FX-CONTRACTS |
| [S06-C015](#s06-c015--selection-without-an-open-document-the-error-says-so) | Selection: without an open document the error says so | P2 | negative | FX-CONTRACTS |
| [S06-C016](#s06-c016--safeedits-a-change-by-another-program-to-an-open-file-refuses-the-approval) | SafeEdits: a change by another program to an open file refuses the approval | P0 | negative | FX-CONTRACTS |
| [S06-C017](#s06-c017--direct-edits-a-change-by-another-program-to-an-open-file-is-not-overwritten) | Direct edits: a change by another program to an open file is not overwritten | P0 | negative | FX-CONTRACTS |
| [S06-C018](#s06-c018--edits-a-read-only-file-is-not-changed-when-its-dialog-is-cancelled) | Edits: a read-only file is not changed when its dialog is cancelled | P1 | negative | FX-CONTRACTS |
| [S06-C019](#s06-c019--safeedits-an-approved-edit-whose-save-is-cancelled-counts-as-applied) | SafeEdits: an approved edit whose save is cancelled counts as applied | P1 | negative | FX-CONTRACTS |

### S06-001 — Direct write, insert, replace, save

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
| 1 | `document_write` | `{"path": "${run.root}/Scratch.cs", "text": "class A {}\n", "createIfMissing": true}` | created unsaved |
| 2 | `editor_insert` | `{"path": "${run.root}/Scratch.cs", "line": 1, "column": 1, "text": "// head\n"}` | inserted |
| 3 | `editor_replace` | `{"path": "${run.root}/Scratch.cs", "startLine": 2, "startColumn": 7, "endLine": 2, "endColumn": 8, "text": "B"}` | replaced |
| 4 | `document_save` | `{"path": "${run.root}/Scratch.cs"}` | saved |

**Expected result**: Disk bytes equal the expected text.

**Independent oracle**: Read file bytes.

**Cleanup**: Delete scratch file. Restore files (even after a failure): document_close(path, policy=Discard, allowDirtyDiscard=true) for every document the case touched; the suite then restores every fixture file, and opens the solution again if a project or solution file changed.

### S06-002 — Goto line and selection

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `editor_goto_line` | `{"path": "${fx.program}", "line": 10, "column": 5}` | caret moved |
| 2 | `selection_set` | `{"path": "${fx.program}", "startLine": 10, "startColumn": 1, "endLine": 12, "endColumn": 1}` | selected |
| 3 | `selection_get` | — | the same range and text |

**Expected result**: Selection round-trips.

### S06-003 — Safe edit preview, approve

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
| 1 | `edit_preview` | `{"operation": "replace", "path": "${fx.program}", "startLine": "${fx.editLine}", "startColumn": 1, "endLine": "${fx.editLine}", "endColumn": 1, "text": "// qa\n"}` | pending edit — capture: editId |
| 2 | `edit_list_pending` | — | contains editId |
| 3 | `edit_approve` | `{"editId": "${editId}", "saveAfterApply": false}` | applied |

**Expected result**: Only the approved change is in the buffer.

**Independent oracle**: document_read and disk unchanged until save.

**Cleanup**: Undo/revert file. Restore files (even after a failure): document_close(path, policy=Discard, allowDirtyDiscard=true) for every document the case touched; the suite then restores every fixture file, and opens the solution again if a project or solution file changed.

### S06-004 — Safe edit reject leaves bytes untouched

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
| 1 | `edit_preview` | `{"operation": "insert", "path": "${fx.program}", "line": 1, "column": 1, "text": "// reject me\n"}` | pending — capture: editId |
| 2 | `edit_reject` | `{"editId": "${editId}"}` | rejected |
| 3 | `edit_list_pending` | — | empty |

**Expected result**: Buffer and disk unchanged.

**Independent oracle**: Hash before/after.

### S06-005 — Stale and duplicate approvals

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | state |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `edit_preview` | `{"operation": "insert", "path": "${fx.program}", "line": 1, "column": 1, "text": "// x\n"}` |  — capture: editId |
| 2 | `editor_insert` | `{"path": "${fx.program}", "line": 1, "column": 1, "text": "// concurrent\n"}` | source changed after preview |
| 3 | `edit_approve` | `{"editId": "${editId}"}` | stale-version rejection |
| 4 | `edit_approve` | `{"editId": "${editId}"}` | same stale-version rejection: an unsuccessful approval does not consume the preview |
| 5 | `edit_list_pending` | — | exactly one pending entry with editId; neither failed approval consumed it |
| 6 | `document_read` | `{"path": "${fx.program}"}` | contains the concurrent edit and no proposed // x line |
| 7 | `edit_reject` | `{"editId": "${editId}"}` | the retained preview is explicitly rejected |

**Expected result**: Stale previews never apply and remain pending until explicitly rejected; duplicate successful approval is tested separately by the executable safe-edit cases.

**Independent oracle**: Compare the live buffer and disk with their pre-preview baselines and inspect pending IDs.

**Cleanup**: Revert file. Restore files (even after a failure): document_close(path, policy=Discard, allowDirtyDiscard=true) for every document the case touched; the suite then restores every fixture file, and opens the solution again if a project or solution file changed.

### S06-006 — Rename preview and apply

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
| 1 | `rename_symbol_preview` | `{"documentPath": "${fx.program}", "line": "${fx.declLine}", "column": "${fx.declColumn}", "newName": "RenamedQa"}` | every reference listed |
| 2 | `rename_symbol_apply` | `{"documentPath": "${fx.program}", "line": "${fx.declLine}", "column": "${fx.declColumn}", "newName": "RenamedQa"}` | applied |
| 3 | `build_and_get_errors` | — | 0 errors |

**Expected result**: All references renamed and the build stays clean.

**Independent oracle**: Grep old/new names.

**Cleanup**: Rename back or restore files. Restore files (even after a failure): document_close(path, policy=Discard, allowDirtyDiscard=true) for every document the case touched; the suite then restores every fixture file, and opens the solution again if a project or solution file changed.

### S06-007 — Code actions list, preview, apply, revert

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
| 1 | `code_workspace_symbols` | `{"query": "RenamedQa"}` | none: Visual Studio has read the files that were restored after the rename case; until then every action is refused as stale |
| 2 | `code_actions_list` | `{"documentPath": "${fx.actionFile}", "line": "${fx.actionLine}", "column": "${fx.actionColumn}"}` | wait up to 30 seconds for the C# workspace; select the Convert to hex action at the marked numeric literal, never an assumed first index — capture: actionId |
| 3 | `code_actions_preview` | `{"documentPath": "${fx.actionFile}", "line": "${fx.actionLine}", "column": "${fx.actionColumn}", "actionId": "${actionId}"}` | diff converts 123 to 0x7B without applying |
| 4 | `code_actions_apply` | `{"documentPath": "${fx.actionFile}", "line": "${fx.actionLine}", "column": "${fx.actionColumn}", "actionId": "${actionId}"}` | applied — capture: recoveryId |
| 5 | `code_actions_revert` | `{"recoveryId": "${recoveryId}"}` | reverted |

**Expected result**: Revert restores byte-identical text.

**Independent oracle**: Hash before/after.

**Cleanup**: Restore files (even after a failure): document_close(path, policy=Discard, allowDirtyDiscard=true) for every document the case touched; the suite then restores every fixture file, and opens the solution again if a project or solution file changed.

### S06-008 — Format, organize and cleanup

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `format_and_organize` | `{"path": "${fx.messyFile}", "saveAfterCleanup": false}` | reports the format and organize-imports commands it ran, without saving |
| 2 | `document_read` | `{"path": "${fx.messyFile}"}` | the buffer is formatted (Sum on its own indented lines) and the usings are gone: implicit usings make all four unnecessary, so Remove and Sort drops them; the code is unchanged — capture: formattedText=text |
| 3 | `document_cleanup` | `{"path": "${fx.messyFile}", "saveAfterCleanup": false}` | reports the command actually executed; a second formatting pass is idempotent |
| 4 | `document_read` | `{"path": "${fx.messyFile}"}` | same buffer text as after the first pass; disk bytes still equal the bound baseline |

**Expected result**: Formatting is effective, idempotent and preserves source; command/status reporting is honest about organize-import support.

**Independent oracle**: Compare the two live-buffer reads, the fixture's non-whitespace tokens and unchanged disk hash.

**Cleanup**: Revert file. Restore files (even after a failure): document_close(path, policy=Discard, allowDirtyDiscard=true) for every document the case touched; the suite then restores every fixture file, and opens the solution again if a project or solution file changed.

### S06-009 — Close dirty document policies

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
| 1 | `editor_insert` | `{"path": "${fx.program}", "line": 1, "column": 1, "text": "// dirty\n"}` | — |
| 2 | `document_close` | `{"path": "${fx.program}"}` | refuses to discard by default |
| 3 | `document_close` | `{"path": "${fx.program}", "allowDirtyDiscard": true, "policy": "discard"}` | closed without saving |

**Expected result**: Unsaved edits are never silently lost or saved.

**Independent oracle**: Disk unchanged.

**Cleanup**: Restore files (even after a failure): document_close(path, policy=Discard, allowDirtyDiscard=true) for every document the case touched; the suite then restores every fixture file, and opens the solution again if a project or solution file changed.

### S06-010 — VB edits and rename

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-VB |
| Languages / cultures | vb |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `rename_symbol_preview` | `{"documentPath": "${fx.vbDeclFile}", "line": "${fx.vbDeclLine}", "column": "${fx.vbDeclColumn}", "newName": "RenamedVb"}` | renames Twice: the declaration ${fx.vbDeclFile}:${fx.vbDeclLine} and the call site ${fx.vbFile}:${fx.vbCallLine}; no other edits |
| 2 | `code_find_references` | `{"documentPath": "${fx.vbDeclFile}", "line": "${fx.vbDeclLine}", "column": "${fx.vbDeclColumn}"}` | the same two locations |

**Expected result**: VB rename lists all references and only them.

**Independent oracle**: Fixture markers vbDecl*/vbCall*.

### S06-C001 — Actions: multi-document preview conflict apply and owned recovery

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S06_Editing/CodeActionRecoveryTests.cs](../E2E/NetVsMcp.E2E.Tests/S06_Editing/CodeActionRecoveryTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Document symbols did not list the caller type and method.
- Edit in another affected document did not invalidate the preview.
- Rejected multi-file action overwrote source.
- No fresh multi-document action was found.
- Multi-document application was not verified.
- Owned multi-document recovery failed.
- Recovery did not restore both original documents.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S06-C002 — Automation: exact code-action preview rejects a conflicting live edit

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S06_Editing/CodeActionRecoveryTests.cs](../E2E/NetVsMcp.E2E.Tests/S06_Editing/CodeActionRecoveryTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- No source-only code action could be previewed for the controlled compiler error.
- Preview changed the live buffer.
- Rejected action overwrote the developer edit.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S06-C003 — Automation: code action apply save and guarded recovery preserve encoding

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S06_Editing/CodeActionRecoveryTests.cs](../E2E/NetVsMcp.E2E.Tests/S06_Editing/CodeActionRecoveryTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Preview version evidence is missing.
- Verified apply/recovery receipt is missing.
- Applied content does not match its verified version.
- Code action changed UTF-16 BOM or CRLF encoding.
- Guarded recovery did not return verified evidence.
- Recovery did not restore exact original source.
- Recovery overwrote a later developer edit.
- Rejected recovery changed the developer buffer.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S06-C004 — SafeEdits: reads unsaved live buffer instead of disk

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S06_Editing/SafeEditConflictTests.cs](../E2E/NetVsMcp.E2E.Tests/S06_Editing/SafeEditConflictTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Read did not return the unsaved buffer.
- Unsaved mutation unexpectedly changed disk.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S06-C005 — SafeEdits: approves unchanged $operation once

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S06_Editing/SafeEditConflictTests.cs](../E2E/NetVsMcp.E2E.Tests/S06_Editing/SafeEditConflictTests.cs) |
| Required variants | 3 |

**The test fails for any of these reasons**

- Preview mutated the document.
- Approval did not report an unsaved buffer edit.
- Approved text did not match the preview.
- Successful edit remained pending.
- An edit could be approved twice.
- Repeated approval changed the buffer.

**Expected result**: None of these happens in any variant. All 3 variant(s) pass, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S06-C006 — SafeEdits: rejects stale $operation and retains preview

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S06_Editing/SafeEditConflictTests.cs](../E2E/NetVsMcp.E2E.Tests/S06_Editing/SafeEditConflictTests.cs) |
| Required variants | 3 |

**The test fails for any of these reasons**

- Stale edit was not rejected as a conflict.
- Stale approval overwrote another edit.
- Failed approval discarded its preview.

**Expected result**: None of these happens in any variant. All 3 variant(s) pass, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S06-C007 — SafeEdits: captures unsaved text as the approval baseline

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S06_Editing/SafeEditConflictTests.cs](../E2E/NetVsMcp.E2E.Tests/S06_Editing/SafeEditConflictTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Approval compared against disk instead of the previewed live buffer.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S06-C008 — SafeEdits: first queued edit invalidates a second overlapping preview

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S06_Editing/SafeEditConflictTests.cs](../E2E/NetVsMcp.E2E.Tests/S06_Editing/SafeEditConflictTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- First approved edit was lost.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S06-C009 — SafeEdits: newly created empty file conflicts with missing-file preview

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S06_Editing/SafeEditConflictTests.cs](../E2E/NetVsMcp.E2E.Tests/S06_Editing/SafeEditConflictTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Disposable file already exists.
- Newly created file was overwritten.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S06-C010 — SafeEdits: deleted file is not recreated by stale approval

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S06_Editing/SafeEditConflictTests.cs](../E2E/NetVsMcp.E2E.Tests/S06_Editing/SafeEditConflictTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Stale approval recreated a deleted file.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S06-C011 — SafeEdits: unchanged missing file can be created and saved on approval

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S06_Editing/SafeEditConflictTests.cs](../E2E/NetVsMcp.E2E.Tests/S06_Editing/SafeEditConflictTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Disposable file already exists.
- Preview created a file before approval.
- Missing file was not saved by approval.
- Approved new file was not saved.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S06-C012 — SafeEdits: transient read failure retains an approval for retry

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S06_Editing/SafeEditConflictTests.cs](../E2E/NetVsMcp.E2E.Tests/S06_Editing/SafeEditConflictTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Read failure consumed the pending edit.
- Failed approval changed the file.
- Retained approval could not be retried after the lock was released.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S06-011 — Imports organized right after a solution opened are saved as reported

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Tools | `format_and_organize`, `solution_close`, `solution_open` |
| Execution | auto |
| C# test | [S06_Editing/OrganizeImportsTests.cs](../E2E/NetVsMcp.E2E.Tests/S06_Editing/OrganizeImportsTests.cs) |

**Procedure**

1. Close the solution, write a file with unsorted and unused imports, and open the solution.
2. Call `format_and_organize` with saving at once. Repeat 3 times.

**Expected result**: The call waits for the solution. The saved file keeps only `using System.Text;`, because the project imports the others itself. An error that the solution is still loading is accepted as well.

### S06-C013 — Edits and previews keep the active document active

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | state |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `document_active`, `document_open`, `edit_approve`, `edit_preview`, `editor_insert` |
| Execution | auto |
| C# test | [S06_Editing/SafeEditConflictTests.cs](../E2E/NetVsMcp.E2E.Tests/S06_Editing/SafeEditConflictTests.cs) |

**Procedure**

1. Open the scratch file, so that it is the active document.
2. Preview and approve an edit in a file that is not open.
3. Insert text into another file that is not open, and into the first one again.

**Expected result**: The scratch file stays the active document after every step.

### S06-C014 — Code actions: a change to a closed file can be reverted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `code_actions_apply`, `code_actions_list`, `code_actions_revert`, `document_list` |
| Execution | auto |
| C# test | [S06_Editing/CodeActionRecoveryTests.cs](../E2E/NetVsMcp.E2E.Tests/S06_Editing/CodeActionRecoveryTests.cs) |

**Procedure**

1. Write a new source file to the project folder and do not open it.
2. Apply "Convert to hex" to its number. Read the file on disk.
3. Wait 4 seconds, so that Visual Studio has read the changed file again.
4. Revert the action with its `recoveryId`.

**Expected result**: The action changes the file on disk without opening it. The revert reports `reverted`, and the file holds its original text.

### S06-C015 — Selection: without an open document the error says so

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `document_open`, `execute_command`, `selection_get` |
| Execution | auto |
| C# test | [S06_Editing/SelectionTests.cs](../E2E/NetVsMcp.E2E.Tests/S06_Editing/SelectionTests.cs) |

**Procedure**

1. `document_open` `Scratch.cs`, then `selection_get`.
2. `execute_command` `Window.CloseAllDocuments`, then `selection_get`.

**Expected result**: The first `selection_get` returns the caret. The second fails with "No text document is active in Visual Studio" and says how to open one.

### S06-C016 — SafeEdits: a change by another program to an open file refuses the approval

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `document_open`, `edit_approve`, `edit_list_pending`, `edit_preview` |
| Execution | auto |
| C# test | [S06_Editing/SafeEditConflictTests.cs](../E2E/NetVsMcp.E2E.Tests/S06_Editing/SafeEditConflictTests.cs) |

**Procedure**

1. Open a document and preview an edit.
2. Write another text to its file from outside Visual Studio, and approve the edit at once, with saving.
3. Preview and approve another edit right away.

**Expected result**: The approval is refused because the document changed. The edit stays pending, and the file keeps the text of the other program. The second edit is applied to that text.

### S06-C017 — Direct edits: a change by another program to an open file is not overwritten

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `document_open`, `document_read`, `editor_insert`, `editor_replace` |
| Execution | auto |
| C# test | [S06_Editing/DirectEditConflictTests.cs](../E2E/NetVsMcp.E2E.Tests/S06_Editing/DirectEditConflictTests.cs) |

**Procedure**

1. Open a document without unsaved changes.
2. Write another text to its file from outside Visual Studio, and call `editor_insert` at once, with saving. Read the document, and repeat the call.
3. Do the same with `editor_replace`.

**Expected result**: The first call is refused because the file changed on disk, and the file keeps the text of the other program. The document then shows that text, and the repeated call edits it.

### S06-C018 — Edits: a read-only file is not changed when its dialog is cancelled

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `debug_status`, `dialog_respond`, `document_close`, `document_save`, `document_write`, `editor_insert`, `editor_replace`, `project_add_reference`, `rename_symbol_apply` |
| Execution | auto |
| C# test | [S06_Editing/ReadOnlyFileContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S06_Editing/ReadOnlyFileContractTests.cs) |

**Procedure**

1. Make a file read-only on disk.
2. Change it with `editor_insert`, `editor_replace`, `document_write`, `rename_symbol_apply` and `project_add_reference`. Save a change made before the file was read-only with `document_save`, and with `document_close` and the policy `Save`. Cancel the dialog of Visual Studio if the reply reports one.

**Expected result**: No call reports success in the end, and the file keeps its text. The editor tools, `document_save` and `document_close` say that the file is read-only. The session accepts the next call.

### S06-C019 — SafeEdits: an approved edit whose save is cancelled counts as applied

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `debug_status`, `dialog_respond`, `document_close`, `document_read`, `edit_approve`, `edit_list_pending`, `edit_preview`, `editor_insert` |
| Execution | auto |
| C# test | [S06_Editing/ReadOnlyFileContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S06_Editing/ReadOnlyFileContractTests.cs) |

**Procedure**

1. Change a document without saving it, and preview another edit.
2. Make the file read-only on disk, and approve the edit with `saveAfterApply`. Cancel the dialog of Visual Studio.

**Expected result**: The approval fails, says that the file is read-only, and reports the edit as applied. The document has the edit once, and the edit is no longer pending.
