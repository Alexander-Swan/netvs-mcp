# Search, Diagnostics, Git Context, And Relevant Files

Use `diagnostics_for_document` for the Error List rows of one file, including analyzer results. The Error List follows an edit with a delay of several seconds; only `documentPath` in the reply means that it has no rows for the file yet, not that the latest text is clean. Use `document_diagnostics` for the current text.

Use `diagnostics_binding_errors` for XAML binding errors of a running debuggee. It returns the matching output lines as `text` and their number as `metadata.matches`; `target` narrows them. Check MCP errors; unavailable diagnostics are not a clean result.

For compiler diagnostics tied to an exact live buffer, use `document_diagnostics` with `path` (not `documentPath`). Pass the first diagnostic page's `textVersion` as `expectedTextVersion` on subsequent pages. It includes unsaved text and returns Roslyn compiler diagnostics, excluding analyzer and build Error List diagnostics. Use zero-based `offset`, `maxItems` from 1–200, and follow `nextOffset` with the same text version. Linked files require an unambiguous `projectName` or project path. `stale_document` means read the current buffer and restart the query; do not combine pages from different versions. This tool requires an updated extension.

```json
diagnostics_for_document({ "documentPath": "Project/File.cs", "includeWarnings": true, "maxItems": 200, "sessionId": "..." })
diagnostics_binding_errors({ "target": "MainWindow.xaml", "timeoutMilliseconds": 5000, "sessionId": "..." })
```

`find_in_files` searches the loaded solution's files, `editor_find` one document; both include unsaved editor text. Filesystem search sees saved files only.

```json
editor_find({ "query": "TODO", "path": "Project/File.cs", "maxResults": 100, "sessionId": "..." })
find_in_files({ "query": "TODO", "rootPath": "src/Project", "filePattern": "*.cs", "maxResults": 100, "sessionId": "..." })
git_context({ "rootPath": "src/NetVsMcp.Broker", "maxFiles": 100, "sessionId": "..." })
open_relevant_files({ "paths": ["Project/File.cs"], "sessionId": "..." })
```

`open_relevant_files` is a batch `document_open`, useful before reading or editing several files in Visual Studio.

`git_context` reports the repository `rootPath`, changed files relative to that root, available `branch`, and `truncated` when `maxFiles` omits entries. A subdirectory filter is not a separate repository root. Treat missing Git/repository support as unavailable evidence rather than a clean tree.
