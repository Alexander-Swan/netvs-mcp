# Editor Search

```json
editor_find({ "query": "TODO", "path": "Project/File.cs", "matchCase": false, "wholeWord": false, "useRegex": false, "maxResults": 100, "sessionId": "..." })
find_in_files({ "query": "TODO", "rootPath": "src/Project", "filePattern": "*.cs", "maxResults": 100, "sessionId": "..." })
```

Use `editor_find` for one document; `find_in_files` for the loaded solution's files (or a folder), including unsaved editor text. Both take .NET regular expressions with `useRegex` and return `contextLines` of context. `maxResults` is capped at 1,000; when `truncated` is true, narrow `rootPath`, `filePattern`, or `query`.
