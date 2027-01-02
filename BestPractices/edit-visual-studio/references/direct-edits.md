# Direct Edits

Use direct mutations when the change should apply immediately:

```json
editor_insert({ "path": "Project/File.cs", "line": 42, "column": 1, "text": "text", "saveAfterEdit": true, "sessionId": "..." })
editor_replace({ "path": "Project/File.cs", "startLine": 10, "startColumn": 1, "endLine": 12, "endColumn": 1, "text": "replacement", "saveAfterEdit": true, "sessionId": "..." })
document_write({ "path": "Project/File.cs", "text": "entire file", "createIfMissing": false, "saveAfterWrite": true, "sessionId": "..." })
document_save({ "path": "Project/File.cs", "sessionId": "..." })
```

`saveAfterEdit` and `saveAfterWrite` default to `false`; otherwise edits may remain unsaved in the editor.

`editor_insert` and `editor_replace` refuse an edit when another program changed the file of an open document without unsaved changes. Nothing is applied, and the document then shows the new text: read it and repeat the edit with positions in that text.

A read-only file opens a Visual Studio dialog, reported as `dialog_blocked`. After Cancel, the call fails and says whether the edit was refused or only the save. After a refused save the document keeps the change: make the file writable and call `document_save`, without repeating the edit.
