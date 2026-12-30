# Selection

```json
selection_get({ "sessionId": "..." })
selection_set({ "path": "Project/File.cs", "startLine": 5, "startColumn": 1, "endLine": 5, "endColumn": 20, "sessionId": "..." })
```

`selection_get` returns `text`, `isEmpty` and `location` (`file:startLine:startColumn-endLine:endColumn`). Without a selection, `text` is empty, `isEmpty` is true and `location` is the caret. It fails with "No text document is active" when no document is open. `selection_set` opens and activates `path` if needed. `editor_goto_line` does the same but only places the caret at a line.
