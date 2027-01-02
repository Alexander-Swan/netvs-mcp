# Safe-Edit Preview Workflow

Safe edit keeps a pending edit without touching the document until approval.

```json
edit_preview({ "operation": "replace", "path": "Project/File.cs", "text": "new code", "startLine": 10, "startColumn": 1, "endLine": 12, "endColumn": 1, "sessionId": "..." })
edit_list_pending({ "sessionId": "..." })
edit_approve({ "editId": "...", "saveAfterApply": true, "sessionId": "..." })
edit_reject({ "editId": "...", "sessionId": "..." })
```

`operation` is `write`, `insert`, or `replace`. Read the live buffer with `document_read` when needed. Approve the intended batch of edits before calling `build_and_get_errors` separately.

`edit_preview` returns `editId`, `path` and the range, and `edit_list_pending` adds the operation; neither returns a diff. To review the change, read that range with `document_read` and compare it with the text you sent. Preserve the same explicit route for the preview and decision calls. Approval returns true when saved and false when applied without saving. Rejection returns true.

Approval checks the whole captured document text and whether the file exists, using the current live buffer when open. It also checks that no other program changed the file of an open document. If any of these changed, it fails, applies nothing and retains the preview; reject that stale edit and create a fresh preview. The preview first loads the changed file again if the document has no unsaved changes. Applying one overlapping edit can invalidate another queued preview. A transient read/apply failure can also leave a preview pending: inspect the error, pending list and actual buffer before retrying. A lost response does not justify reapplying an edit. If the edit is applied but Visual Studio does not save it, the approval fails, says so, and consumes the ID: call `document_save` instead of approving again. Successful approval consumes its ID; previews live only in the current VS process. Reject only the investigation's unused previews when finished.
