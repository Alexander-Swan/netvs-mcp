# Symbol Lists

Use `code_document_symbols` or `document_outline` for one file, and `code_workspace_symbols` across the live workspace:

```json
code_document_symbols({ "documentPath": "Project/File.cs", "sessionId": "..." })
document_outline({ "documentPath": "Project/File.cs", "sessionId": "..." })
code_workspace_symbols({ "query": "BrokerToolService", "maxResults": 100, "sessionId": "..." })
```

`code_document_symbols` and `document_outline` return the same array of labels, such as `App.Order (NamedType) D:\App\Order.cs:3:1`; call one of them. The paths are absolute.

`code_workspace_symbols` requires a non-empty `query`; `truncated: true` means more matches existed than `maxResults`. Untruncated compact results can be arrays; truncated results retain an object with `symbols` and truncation evidence.

Document outlines require a file available in the Roslyn workspace (currently C#/VB). F#/C++ or files not yet loaded into that workspace fail with a reason; an outline failure does not prove that the file contains no symbols. For a newly added supported file, wait briefly for project/workspace loading and retry the read; do not recreate the file or change languages to hide the failure.
