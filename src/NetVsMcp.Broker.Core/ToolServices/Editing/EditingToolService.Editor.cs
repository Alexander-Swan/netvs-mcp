using System.ComponentModel;
using ModelContextProtocol.Server;
using NetVsMcp.Contracts.Editing;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Tools;

namespace NetVsMcp.Broker.Core.ToolServices.Editing;

internal sealed partial class EditingToolService : BrokerToolServiceBase
{
    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "selection_get", Title = "Selection Get", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Returns the current editor selection from the routed VS session. Returns location=file:anchorLine:anchorColumn-activeLine:activeColumn plus selected text/evidence.")]
    public Task<ToolResponse<SelectionInfo?>> SelectionGet(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            static (connection, ct) => connection.SelectionGetAsync(ct),
            cancellationToken,
            noValueMessage: "No text document is active in Visual Studio. Open one with document_open, or select text with selection_set.");
    }

    [BrokerToolMetadata(BrokerToolCategory.EditDirect, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "document_write", Title = "Document Write", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Replaces the whole document buffer; editor_insert/editor_replace change a range. path/text are required despite optional compatibility schema fields. Unsaved unless saveAfterWrite=true; createIfMissing permits a new file.")]
    public Task<ToolResponse<DocumentMutationResult>> DocumentWrite(
        [Description("Required path argument; solution-relative or absolute file path. Use forward slashes.")]
        string? path = null,
        [Description("Required replacement or inserted text. Empty text is valid; omission is rejected.")]
        string? text = null,
        bool createIfMissing = false,
        bool saveAfterWrite = false,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (ValidateRequiredPath(path) is { } pathValidation)
        {
            return Task.FromResult(ToolResponse<DocumentMutationResult>.Fail(pathValidation));
        }

        if (text is null)
        {
            return Task.FromResult(ToolResponse<DocumentMutationResult>.Fail(MissingRequiredParameter("text")));
        }

        var request = new DocumentWriteRequest
        {
            Path = path!.Trim(),
            Text = text,
            CreateIfMissing = createIfMissing,
            SaveAfterWrite = saveAfterWrite
        };

        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.DocumentWriteAsync(request, ct),
            cancellationToken);
    }

    [BrokerToolMetadata(BrokerToolCategory.EditDirect, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "document_save", Title = "Document Save", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Saves a document through the routed VS session.")]
    public Task<ToolResponse<DocumentMutationResult>> DocumentSave(
        [Description(OptionalDocumentPathParameterDescription)]
        string? path = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        var request = new DocumentSaveRequest { Path = NormalizeOptional(path) ?? string.Empty };
        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.DocumentSaveAsync(request, ct),
            cancellationToken);
    }

    [BrokerToolMetadata(BrokerToolCategory.EditDirect, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "editor_insert", Title = "Editor Insert", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Inserts text at a 1-based line and column in a source document buffer. path, line, column, and text are required. Changes stay unsaved unless saveAfterEdit=true.")]
    public Task<ToolResponse<DocumentMutationResult>> EditorInsert(
        [Description("Required path argument; solution-relative or absolute file path. Use forward slashes.")]
        string? path = null,
        [Description(LineParameterDescription)]
        int? line = null,
        [Description(ColumnParameterDescription)]
        int? column = null,
        [Description("Required replacement or inserted text. Empty text is valid; omission is rejected.")]
        string? text = null,
        bool saveAfterEdit = false,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (ValidateRequiredPath(path) is { } pathValidation)
        {
            return Task.FromResult(ToolResponse<DocumentMutationResult>.Fail(pathValidation));
        }

        if (ValidatePosition(line, column) is { } positionValidation)
        {
            return Task.FromResult(ToolResponse<DocumentMutationResult>.Fail(positionValidation));
        }

        if (text is null)
        {
            return Task.FromResult(ToolResponse<DocumentMutationResult>.Fail(MissingRequiredParameter("text")));
        }

        var request = new EditorInsertRequest
        {
            Path = path!.Trim(),
            Line = line!.Value,
            Column = column!.Value,
            Text = text,
            SaveAfterEdit = saveAfterEdit
        };

        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.EditorInsertAsync(request, ct),
            cancellationToken);
    }

    [BrokerToolMetadata(BrokerToolCategory.EditDirect, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "editor_replace", Title = "Editor Replace", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Replaces the source range from startLine/startColumn up to endLine/endColumn (exclusive) with text. path, all four 1-based coordinates, and text are required. Empty text deletes the range. Changes stay unsaved unless saveAfterEdit=true.")]
    public Task<ToolResponse<DocumentMutationResult>> EditorReplace(
        [Description("Required path argument; solution-relative or absolute file path. Use forward slashes.")]
        string? path = null,
        [Description(LineParameterDescription)]
        int? startLine = null,
        [Description(ColumnParameterDescription)]
        int? startColumn = null,
        [Description(LineParameterDescription)]
        int? endLine = null,
        [Description(ColumnParameterDescription)]
        int? endColumn = null,
        [Description("Required replacement or inserted text. Empty text is valid; omission is rejected.")]
        string? text = null,
        bool saveAfterEdit = false,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (ValidateRequiredPath(path) is { } pathValidation)
        {
            return Task.FromResult(ToolResponse<DocumentMutationResult>.Fail(pathValidation));
        }

        var rangeValidation = startLine is null
            ? MissingRequiredParameter("startLine")
            : startColumn is null
                ? MissingRequiredParameter("startColumn")
                : endLine is null
                    ? MissingRequiredParameter("endLine")
                    : endColumn is null
                        ? MissingRequiredParameter("endColumn")
                        : ValidateRange(startLine.Value, startColumn.Value, endLine.Value, endColumn.Value);
        if (rangeValidation is not null)
        {
            return Task.FromResult(ToolResponse<DocumentMutationResult>.Fail(rangeValidation));
        }

        if (text is null)
        {
            return Task.FromResult(ToolResponse<DocumentMutationResult>.Fail(MissingRequiredParameter("text")));
        }

        var request = new EditorReplaceRequest
        {
            Path = path!.Trim(),
            StartLine = startLine!.Value,
            StartColumn = startColumn!.Value,
            EndLine = endLine!.Value,
            EndColumn = endColumn!.Value,
            Text = text,
            SaveAfterEdit = saveAfterEdit
        };

        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.EditorReplaceAsync(request, ct),
            cancellationToken);
    }

    [BrokerToolMetadata(BrokerToolCategory.EditDirect, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "editor_goto_line", Title = "Editor Goto Line", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Moves the caret through the routed VS session. Pass path, not documentPath. Returns true on success; failures set MCP isError with a message.")]
    public Task<ToolResponse<EditorDocumentInfo>> EditorGotoLine(
        [Description(PathParameterDescription)]
        string? path = null,
        [Description(LineParameterDescription)]
        int? line = null,
        [Description(ColumnParameterDescription)]
        int? column = 1,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (ValidateRequiredPath(path) is { } pathValidation)
        {
            return Task.FromResult(ToolResponse<EditorDocumentInfo>.Fail(pathValidation));
        }

        if (ValidatePosition(line, column) is { } positionValidation)
        {
            return Task.FromResult(ToolResponse<EditorDocumentInfo>.Fail(positionValidation));
        }

        var request = new EditorGotoLineRequest
        {
            Path = path!.Trim(),
            Line = line!.Value,
            Column = column!.Value
        };

        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.EditorGotoLineAsync(request, ct),
            cancellationToken);
    }

    [BrokerToolMetadata(BrokerToolCategory.EditDirect, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "selection_set", Title = "Selection Set", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Sets the editor selection through the routed VS session. Pass path, not documentPath. Returns true on success; failures set MCP isError with a message.")]
    public Task<ToolResponse<SelectionInfo>> SelectionSet(
        [Description(PathParameterDescription)]
        string? path = null,
        [Description(LineParameterDescription)]
        int? startLine = null,
        [Description(ColumnParameterDescription)]
        int? startColumn = null,
        [Description(LineParameterDescription)]
        int? endLine = null,
        [Description(ColumnParameterDescription)]
        int? endColumn = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (ValidateRequiredPath(path) is { } pathValidation)
        {
            return Task.FromResult(ToolResponse<SelectionInfo>.Fail(pathValidation));
        }

        var rangeValidation = startLine is null
            ? MissingRequiredParameter("startLine")
            : startColumn is null
                ? MissingRequiredParameter("startColumn")
                : endLine is null
                    ? MissingRequiredParameter("endLine")
                    : endColumn is null
                        ? MissingRequiredParameter("endColumn")
                        : ValidateRange(startLine.Value, startColumn.Value, endLine.Value, endColumn.Value);
        if (rangeValidation is not null)
        {
            return Task.FromResult(ToolResponse<SelectionInfo>.Fail(rangeValidation));
        }

        var request = new SelectionSetRequest
        {
            Path = path!.Trim(),
            StartLine = startLine!.Value,
            StartColumn = startColumn!.Value,
            EndLine = endLine!.Value,
            EndColumn = endColumn!.Value
        };

        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.SelectionSetAsync(request, ct),
            cancellationToken);
    }

    [BrokerToolMetadata(BrokerToolCategory.EditDirect, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "document_cleanup", Title = "Document Cleanup", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Formats/cleans up a document through the routed VS session.")]
    public Task<ToolResponse<DocumentCleanupResult>> DocumentCleanup(
        [Description(DocumentPathParameterDescription)]
        string? path = null,
        bool saveAfterCleanup = false,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (ValidateRequiredPath(path) is { } pathValidation)
        {
            return Task.FromResult(ToolResponse<DocumentCleanupResult>.Fail(pathValidation));
        }

        var request = new DocumentCleanupRequest
        {
            Path = path!.Trim(),
            SaveAfterCleanup = saveAfterCleanup
        };

        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.DocumentCleanupAsync(request, ct),
            cancellationToken);
    }

    [BrokerToolMetadata(BrokerToolCategory.EditDirect, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "format_and_organize", Title = "Format And Organize", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Formats a document, then removes and sorts its C#/VB imports. importsOrganized reports the result; importsMessage says why not. Unsaved unless saveAfterCleanup.")]
    public Task<ToolResponse<FormatAndOrganizeResult>> FormatAndOrganize(
        [Description(DocumentPathParameterDescription)]
        string? path = null,
        bool saveAfterCleanup = false,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (ValidateRequiredPath(path) is { } pathValidation)
        {
            return Task.FromResult(ToolResponse<FormatAndOrganizeResult>.Fail(pathValidation));
        }

        var request = new DocumentCleanupRequest
        {
            Path = path!.Trim(),
            SaveAfterCleanup = saveAfterCleanup,
            OrganizeImports = true
        };

        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            async (connection, ct) =>
            {
                var cleanup = await connection.DocumentCleanupAsync(request, ct);
                var message = cleanup.Command is null
                    ? "Document cleanup completed; organize imports command was not reported by the VSIX."
                    : cleanup.ImportsOrganized == false
                        ? $"Document formatted with '{cleanup.Command}'; imports were not organized."
                        : $"Document cleanup completed with command '{cleanup.Command}'.";
                return new FormatAndOrganizeResult(cleanup, message);
            },
            cancellationToken);
    }

}
