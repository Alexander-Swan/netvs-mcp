# Navigate Visual Studio With NetVsMcp

Read this entrypoint, then relevant references. User/project instructions take precedence.

## First Rules

- Pass an explicit route when multiple VS windows may match.
- Navigation, `diagnostics_*`, and breakpoint tools and `document_outline` use `documentPath`; other document/editor tools, including `document_diagnostics`, use `path`.
- `line` and `column` are 1-based.
- `find_in_files` covers the loaded solution and unsaved editor text; filesystem search sees saved files only.

## Tool Order

Only calls that need an earlier call or state are listed; other calls have no required order.

- `code_actions_preview` and `code_actions_apply` need an `actionId` from `code_actions_list` at the same position; `code_actions_revert` needs the `recoveryId` from apply.
- Position-based tools need a current `line`/`column`; edits can move it.

## Reference Files

Read references with `netvs_get_best_practices(guide, file)`; use this guide unless the row names another.

| Task | Read |
| --- | --- |
| Interpret results, errors, or an uncertain mutation outcome | Guide `manage-visual-studio`, file `references/results-recovery.md` |
| Path, document, line, and column conventions | `references/path-position.md` |
| Definition, references, implementation, or symbol context | `references/symbol-position.md` |
| Document symbols, outline, or workspace symbols | `references/symbol-lists.md` |
| Rename, call hierarchy, code fixes, or refactorings | `references/code-intelligence.md` |
| Diagnostics, binding errors, text search, git context, or opening relevant files | `references/search-diagnostics.md` |

## Covered Tools

`document_active`, `code_*`, `symbol_context`, `document_outline`, `find_implementations`, `rename_symbol_*`, `call_hierarchy_get`, `code_actions_*`, `document_read`, `document_open`, `document_list`, `document_close`, `open_relevant_files`, `errors_list`, `diagnostics_*`, `editor_find`, `find_in_files`, and `git_context`.
