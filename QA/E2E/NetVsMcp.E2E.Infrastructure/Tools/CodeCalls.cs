namespace NetVsMcp.E2E.Infrastructure.Tools;

/// <summary>Calls <c>call_hierarchy_get</c>.</summary>
internal sealed class CallHierarchyGet(
    string documentPath,
    Number line,
    Number column,
    string? direction = null,
    Number? maxDepth = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "call_hierarchy_get",
        ("documentPath", documentPath),
        ("line", line),
        ("column", column),
        ("direction", direction),
        ("maxDepth", maxDepth),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>code_actions_apply</c>.</summary>
internal sealed class CodeActionsApply(
    string documentPath,
    Number line,
    Number column,
    Number? index = null,
    Number? endLine = null,
    Number? endColumn = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null,
    string? actionId = null)
    : ToolCall(
        "code_actions_apply",
        ("documentPath", documentPath),
        ("line", line),
        ("column", column),
        ("index", index),
        ("endLine", endLine),
        ("endColumn", endColumn),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath),
        ("actionId", actionId));

/// <summary>Calls <c>code_actions_list</c>.</summary>
internal sealed class CodeActionsList(
    string documentPath,
    Number line,
    Number column,
    Number? endLine = null,
    Number? endColumn = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "code_actions_list",
        ("documentPath", documentPath),
        ("line", line),
        ("column", column),
        ("endLine", endLine),
        ("endColumn", endColumn),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>code_actions_preview</c>.</summary>
internal sealed class CodeActionsPreview(
    string documentPath,
    Number line,
    Number column,
    string actionId,
    Number? endLine = null,
    Number? endColumn = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "code_actions_preview",
        ("documentPath", documentPath),
        ("line", line),
        ("column", column),
        ("actionId", actionId),
        ("endLine", endLine),
        ("endColumn", endColumn),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>code_actions_revert</c>.</summary>
internal sealed class CodeActionsRevert(
    string recoveryId,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "code_actions_revert",
        ("recoveryId", recoveryId),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>code_document_symbols</c>.</summary>
internal sealed class CodeDocumentSymbols(
    string documentPath,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "code_document_symbols",
        ("documentPath", documentPath),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>code_find_references</c>.</summary>
internal sealed class CodeFindReferences(
    string documentPath,
    Number line,
    Number column,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "code_find_references",
        ("documentPath", documentPath),
        ("line", line),
        ("column", column),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>code_go_to_definition</c>.</summary>
internal sealed class CodeGoToDefinition(
    string documentPath,
    Number line,
    Number column,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "code_go_to_definition",
        ("documentPath", documentPath),
        ("line", line),
        ("column", column),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>code_go_to_implementation</c>.</summary>
internal sealed class CodeGoToImplementation(
    string documentPath,
    Number line,
    Number column,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "code_go_to_implementation",
        ("documentPath", documentPath),
        ("line", line),
        ("column", column),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>code_workspace_symbols</c>.</summary>
internal sealed class CodeWorkspaceSymbols(
    string query,
    Number? maxResults = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "code_workspace_symbols",
        ("query", query),
        ("maxResults", maxResults),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>find_implementations</c>.</summary>
internal sealed class FindImplementations(
    string documentPath,
    Number line,
    Number column,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "find_implementations",
        ("documentPath", documentPath),
        ("line", line),
        ("column", column),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>find_in_files</c>.</summary>
internal sealed class FindInFiles(
    string query,
    string? rootPath = null,
    string? filePattern = null,
    bool? matchCase = null,
    bool? wholeWord = null,
    bool? useRegex = null,
    Number? maxResults = null,
    Number? contextLines = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "find_in_files",
        ("query", query),
        ("rootPath", rootPath),
        ("filePattern", filePattern),
        ("matchCase", matchCase),
        ("wholeWord", wholeWord),
        ("useRegex", useRegex),
        ("maxResults", maxResults),
        ("contextLines", contextLines),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>format_and_organize</c>.</summary>
internal sealed class FormatAndOrganize(
    string? path = null,
    bool? saveAfterCleanup = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "format_and_organize",
        ("path", path),
        ("saveAfterCleanup", saveAfterCleanup),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>rename_symbol_apply</c>.</summary>
internal sealed class RenameSymbolApply(
    string documentPath,
    Number line,
    Number column,
    string newName,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "rename_symbol_apply",
        ("documentPath", documentPath),
        ("line", line),
        ("column", column),
        ("newName", newName),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>rename_symbol_preview</c>.</summary>
internal sealed class RenameSymbolPreview(
    string documentPath,
    Number line,
    Number column,
    string newName,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "rename_symbol_preview",
        ("documentPath", documentPath),
        ("line", line),
        ("column", column),
        ("newName", newName),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>symbol_context</c>.</summary>
internal sealed class SymbolContext(
    string documentPath,
    Number line,
    Number column,
    Number? contextLines = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "symbol_context",
        ("documentPath", documentPath),
        ("line", line),
        ("column", column),
        ("contextLines", contextLines),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));
