# Rename, Call Hierarchy, And Code Actions

Use preview before mutating broad source changes:

```json
rename_symbol_preview({ "documentPath": "...", "line": 590, "column": 24, "newName": "NewName", "sessionId": "..." })
rename_symbol_apply({ "documentPath": "...", "line": 590, "column": 24, "newName": "NewName", "sessionId": "..." })
```

Check MCP `isError` and inspect the preview's file-grouped changes before applying. Unsupported or unresolved symbols fail explicitly; they do not represent an empty successful preview. Rename apply recomputes changes from the supplied symbol position/name; it has no code-action-style prepared receipt, so keep the workspace stable and review again after intervening edits. Files open in the editor are changed there and stay unsaved; closed files are written to disk. Save the open ones, then follow broad renames with a build.

Use call hierarchy to inspect callers, callees, or both:

```json
call_hierarchy_get({ "documentPath": "...", "line": 590, "column": 24, "direction": "both", "maxDepth": 3, "sessionId": "..." })
```

`maxDepth` is clamped to 1-6 and the total tree is bounded.

Code actions mirror the Visual Studio lightbulb:

```json
code_actions_list({ "documentPath": "...", "line": 590, "column": 24, "sessionId": "..." })
code_actions_preview({ "documentPath": "...", "line": 590, "column": 24, "actionId": "<from list>", "sessionId": "..." })
code_actions_apply({ "documentPath": "...", "line": 590, "column": 24, "actionId": "<same ID>", "sessionId": "..." })
```

Call `code_actions_list` first, then preview and apply the returned `actionId` with the same route and position/span. IDs bind the original action to its workspace snapshot, expire after two minutes, and cannot be reused after apply. Preview prepares the exact transformation without applying it; any workspace change invalidates it. Structural/custom operations are explicitly unsupported. Actions with nested interactive choices are filtered out. Other nested choices are listed one per action, titled `Parent > choice` as in the lightbulb's submenus; titles follow the VS UI language. Legacy `index`-only apply recomputes actions and has no stale-selection protection.

Inspect MCP `isError`, `outcome`, changed document versions when retained, and any `recoveryId`, including on partial or unknown outcomes. Compact success can omit `success` and version details. Never replay apply to recover a lost response. To revert verified owned changes, use `code_actions_revert` with that receipt and the same route. Open the affected files with `document_open` before applying if you may need to revert: an action applied to a closed file is written to disk, and its revert can fail with `notApplied`. Receipts are single-use, expire after 15 minutes, are bounded to 32 entries, and disappear on VS restart. Later workspace source/project changes reject recovery; inspect current buffers instead of using broad IDE undo. Preview, verified IDs, and recovery require an updated extension.

Successful code-action previews group edits by file with line:column ranges. Verified apply and revert results return affected files and any recovery ID. Partial results retain observed changes and version evidence.
