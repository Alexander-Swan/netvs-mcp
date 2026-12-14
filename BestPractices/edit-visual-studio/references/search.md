# Editor Search

```json
editor_find({ "query": "TODO", "path": "Project/File.cs", "matchCase": false, "wholeWord": false, "useRegex": false, "maxResults": 100, "sessionId": "..." })
find_in_files({ "query": "TODO", "rootPath": "src/Project", "filePattern": "*.cs", "maxResults": 100, "sessionId": "..." })
```

Use `editor_find` for one document; `find_in_files` for VS solution/folder search. Prefer agent-native filesystem search without a need for VS semantics.
