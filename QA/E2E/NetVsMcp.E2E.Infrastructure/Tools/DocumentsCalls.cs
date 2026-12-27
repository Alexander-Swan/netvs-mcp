namespace NetVsMcp.E2E.Infrastructure.Tools;

/// <summary>Calls <c>diagnostics_binding_errors</c>.</summary>
internal sealed class DiagnosticsBindingErrors(
    string? target = null,
    Number? timeoutMilliseconds = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "diagnostics_binding_errors",
        ("target", target),
        ("timeoutMilliseconds", timeoutMilliseconds),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>diagnostics_for_document</c>.</summary>
internal sealed class DiagnosticsForDocument(
    string? documentPath = null,
    bool? includeWarnings = null,
    Number? maxItems = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "diagnostics_for_document",
        ("documentPath", documentPath),
        ("includeWarnings", includeWarnings),
        ("maxItems", maxItems),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>document_active</c>.</summary>
internal sealed class DocumentActive(string? sessionId = null, string? solutionName = null, string? solutionPath = null)
    : ToolCall(
        "document_active",
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>document_cleanup</c>.</summary>
internal sealed class DocumentCleanup(
    string? path = null,
    bool? saveAfterCleanup = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "document_cleanup",
        ("path", path),
        ("saveAfterCleanup", saveAfterCleanup),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>document_close</c>.</summary>
internal sealed class DocumentClose(
    string? path = null,
    string? policy = null,
    bool? allowDirtyDiscard = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "document_close",
        ("path", path),
        ("policy", policy),
        ("allowDirtyDiscard", allowDirtyDiscard),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>document_diagnostics</c>.</summary>
internal sealed class DocumentDiagnostics(
    string path,
    string? expectedTextVersion = null,
    string? projectName = null,
    bool? includeWarnings = null,
    Number? offset = null,
    Number? maxItems = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "document_diagnostics",
        ("path", path),
        ("expectedTextVersion", expectedTextVersion),
        ("projectName", projectName),
        ("includeWarnings", includeWarnings),
        ("offset", offset),
        ("maxItems", maxItems),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>document_list</c>.</summary>
internal sealed class DocumentList(string? sessionId = null, string? solutionName = null, string? solutionPath = null)
    : ToolCall(
        "document_list",
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>document_open</c>.</summary>
internal sealed class DocumentOpen(
    string? path = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "document_open",
        ("path", path),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>document_outline</c>.</summary>
internal sealed class DocumentOutline(
    string documentPath,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "document_outline",
        ("documentPath", documentPath),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>document_read</c>.</summary>
internal sealed class DocumentRead(
    string? path = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null,
    Number? startLine = null,
    Number? lineCount = null,
    Number? startColumn = null)
    : ToolCall(
        "document_read",
        ("path", path),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath),
        ("startLine", startLine),
        ("lineCount", lineCount),
        ("startColumn", startColumn));

/// <summary>Calls <c>document_save</c>.</summary>
internal sealed class DocumentSave(
    string? path = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "document_save",
        ("path", path),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>document_write</c>.</summary>
internal sealed class DocumentWrite(
    string? path = null,
    string? text = null,
    bool? createIfMissing = null,
    bool? saveAfterWrite = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "document_write",
        ("path", path),
        ("text", text),
        ("createIfMissing", createIfMissing),
        ("saveAfterWrite", saveAfterWrite),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>edit_approve</c>.</summary>
internal sealed class EditApprove(
    string? editId = null,
    bool? saveAfterApply = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "edit_approve",
        ("editId", editId),
        ("saveAfterApply", saveAfterApply),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>edit_list_pending</c>.</summary>
internal sealed class EditListPending(
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "edit_list_pending",
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>edit_preview</c>.</summary>
internal sealed class EditPreview(
    string? operation = null,
    string? path = null,
    string? text = null,
    bool? createIfMissing = null,
    bool? saveAfterEdit = null,
    Number? line = null,
    Number? column = null,
    Number? startLine = null,
    Number? startColumn = null,
    Number? endLine = null,
    Number? endColumn = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "edit_preview",
        ("operation", operation),
        ("path", path),
        ("text", text),
        ("createIfMissing", createIfMissing),
        ("saveAfterEdit", saveAfterEdit),
        ("line", line),
        ("column", column),
        ("startLine", startLine),
        ("startColumn", startColumn),
        ("endLine", endLine),
        ("endColumn", endColumn),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>edit_reject</c>.</summary>
internal sealed class EditReject(
    string? editId = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "edit_reject",
        ("editId", editId),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>editor_find</c>.</summary>
internal sealed class EditorFind(
    string query,
    string? path = null,
    bool? matchCase = null,
    bool? wholeWord = null,
    bool? useRegex = null,
    Number? maxResults = null,
    Number? contextLines = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "editor_find",
        ("query", query),
        ("path", path),
        ("matchCase", matchCase),
        ("wholeWord", wholeWord),
        ("useRegex", useRegex),
        ("maxResults", maxResults),
        ("contextLines", contextLines),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>editor_goto_line</c>.</summary>
internal sealed class EditorGotoLine(
    string? path = null,
    Number? line = null,
    Number? column = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "editor_goto_line",
        ("path", path),
        ("line", line),
        ("column", column),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>editor_insert</c>.</summary>
internal sealed class EditorInsert(
    string? path = null,
    Number? line = null,
    Number? column = null,
    string? text = null,
    bool? saveAfterEdit = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "editor_insert",
        ("path", path),
        ("line", line),
        ("column", column),
        ("text", text),
        ("saveAfterEdit", saveAfterEdit),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>editor_replace</c>.</summary>
internal sealed class EditorReplace(
    string? path = null,
    Number? startLine = null,
    Number? startColumn = null,
    Number? endLine = null,
    Number? endColumn = null,
    string? text = null,
    bool? saveAfterEdit = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "editor_replace",
        ("path", path),
        ("startLine", startLine),
        ("startColumn", startColumn),
        ("endLine", endLine),
        ("endColumn", endColumn),
        ("text", text),
        ("saveAfterEdit", saveAfterEdit),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>open_relevant_files</c>.</summary>
internal sealed class OpenRelevantFiles(
    string[]? paths = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "open_relevant_files",
        ("paths", paths),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>selection_get</c>.</summary>
internal sealed class SelectionGet(string? sessionId = null, string? solutionName = null, string? solutionPath = null)
    : ToolCall(
        "selection_get",
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>selection_set</c>.</summary>
internal sealed class SelectionSet(
    string? path = null,
    Number? startLine = null,
    Number? startColumn = null,
    Number? endLine = null,
    Number? endColumn = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "selection_set",
        ("path", path),
        ("startLine", startLine),
        ("startColumn", startColumn),
        ("endLine", endLine),
        ("endColumn", endColumn),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));
