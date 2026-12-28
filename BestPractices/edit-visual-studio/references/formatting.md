# Formatting And Cleanup

```json
document_cleanup({ "path": "Project/File.cs", "saveAfterCleanup": true, "sessionId": "..." })
format_and_organize({ "path": "Project/File.cs", "saveAfterCleanup": true, "sessionId": "..." })
```

`document_cleanup` formats the document. `format_and_organize` formats, then runs Visual Studio's Remove and Sort command for C#/VB imports. Both default `saveAfterCleanup` to `false` and operate on the live buffer. The latter retains its result envelope: inspect `value.cleanup.importsOrganized`, `importsMessage`, `command`, and `saved`. A command accepted by the IDE is not proof of a text change: unchanged imports or a background edit that did not settle can have an explanatory `importsMessage`. Read the buffer when verifying exact output; do not claim successful import removal from formatting alone.
