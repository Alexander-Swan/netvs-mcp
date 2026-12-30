# Edit Visual Studio With NetVsMcp

Read this entrypoint, then relevant references. User/project instructions take precedence.

## First Rules

- Document/editor tools use `path`, not `documentPath`; only `document_outline` uses `documentPath`.
- Paths may be absolute or relative to the routed solution file's directory; use forward slashes.
- Line and column values are 1-based.
- Safe edits wait for approval without touching the document; direct editor tools apply at once and leave the buffer unsaved unless asked to save.

## Tool Order

Only calls that need an earlier call or state are listed; other calls have no required order.

- `edit_approve` and `edit_reject` need the `editId` from `edit_preview`.
- `editor_insert` and `editor_replace` need current positions; read again after an edit that moves lines.
- CLI tests need saved files: use `document_save` or a save option first.

## Reference Files

Read references with `netvs_get_best_practices(guide, file)`; use this guide unless the row names another.

| Task | Read |
| --- | --- |
| Interpret results or recover from an error, dialog, or uncertain edit outcome | Guide `manage-visual-studio`, file `references/results-recovery.md` |
| Open, read, list, close, or understand path conventions | `references/documents.md` |
| Insert, replace, write, or save immediately | `references/direct-edits.md` |
| Get or set editor selection | `references/selection.md` |
| Format, cleanup, or organize imports | `references/formatting.md` |
| Preview, approve, reject, and verify pending edits | `references/safe-edit.md` |
| Search text in a document or across the loaded solution | `references/search.md` |
| Read compiler diagnostics tied to the live document version | Guide `navigate-visual-studio`, file `references/search-diagnostics.md` |

## Covered Tools

`document_*`, `editor_*`, `selection_*`, `document_cleanup`, `format_and_organize`, `edit_*`, `find_in_files`, and `open_relevant_files`.
