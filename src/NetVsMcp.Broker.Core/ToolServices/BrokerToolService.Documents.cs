using NetVsMcp.Contracts;
using ModelContextProtocol.Server;
using System.ComponentModel;
using System.IO;
using NetVsMcp.Contracts.Editing;
using NetVsMcp.Contracts.Navigation;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Tools;

namespace NetVsMcp.Broker.Services;

internal sealed partial class BrokerToolService
{
    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "document_active", Title = "Document Active", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Returns the active document for a routed Visual Studio session. Compact output. Returns the active/opened document path directly.")]
    public async Task<ToolResponse<string?>> DocumentActive(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        var dispatch = await _runtime.Dispatcher.DispatchAsync(
            CreateTarget(sessionId, solutionName, solutionPath),
            static (connection, ct) => connection.GetActiveDocumentAsync(ct),
            cancellationToken);

        var response = ToToolResponse(dispatch);
        AuditToolResult(nameof(DocumentActive), CreateTarget(sessionId, solutionName, solutionPath), response.Success, dispatch.Session?.SessionId, response.Message, dispatch.FailureReason.ToString());
        return response;
    }

    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "document_outline", Title = "Document Outline", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Returns document symbol outline information. Compact output. Returns formatted outline labels directly as an array.")]
    public async Task<ToolResponse<DocumentOutlineResult>> DocumentOutline(
        [Description(DocumentPathParameterDescription)]
        string documentPath,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(documentPath))
        {
            return ToolResponse<DocumentOutlineResult>.Fail("Document path is required.");
        }

        var target = CreateTarget(
            sessionId,
            solutionName,
            solutionPath,
            workspacePath: GetInferredWorkspacePath(documentPath, sessionId, solutionName, solutionPath));
        var dispatch = await _runtime.Dispatcher.DispatchAsync(
            target,
            async (connection, ct) =>
            {
                var response = await connection.ListDocumentSymbolsAsync(documentPath.Trim(), ct);
                return new DocumentOutlineResult(documentPath.Trim(), response.Value ?? []);
            },
            cancellationToken);

        var response = ToValueToolResponse(dispatch);
        AuditToolResult(nameof(DocumentOutline), target, response.Success, dispatch.Session?.SessionId, response.Message, dispatch.FailureReason.ToString());
        return response;
    }

    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "document_read", Title = "Document Read", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Reads a document through a routed Visual Studio session, including unsaved buffers. Pass path, not documentPath. Optional startLine and lineCount select a range. Text is capped at 65536 UTF-16 code units per response. If the cap cuts the requested range short, pass nextLine and nextColumn as startLine and startColumn to continue. Returns startLine, returned lineCount, totalLines and truncated when applicable. An empty document has one line and a trailing newline starts an empty final line. A startLine beyond EOF returns empty text and lineCount=0. Compact output. Returns path/text/source and range/truncation fields directly.")]
    public Task<ToolResponse<DocumentReadOutput>> DocumentRead(
        [Description(PathParameterDescription)]
        string? path = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        [Description("1-based first line to return. Defaults to 1.")]
        int startLine = 1,
        [Description("Maximum lines to return. Omit to read through the end of the document.")]
        int? lineCount = null,
        CancellationToken cancellationToken = default,
        [Description("1-based UTF-16 column on startLine. Defaults to 1. Use nextColumn to continue a capped read.")]
        int startColumn = 1)
    {
        if (ValidateRequiredPath(path) is { } validation)
        {
            return Task.FromResult(ToolResponse<DocumentReadOutput>.Fail(validation));
        }

        var trimmedPath = path!.Trim();
        if (startLine < 1 || lineCount is <= 0 || startColumn < 1)
            return Task.FromResult(ToolResponse<DocumentReadOutput>.Fail("startLine, startColumn, and lineCount must be greater than zero."));
        var request = new DocumentReadRequest { Path = trimmedPath, StartLine = startLine, LineCount = lineCount, StartColumn = startColumn };
        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            async (connection, ct) =>
            {
                var result = await connection.DocumentReadAsync(request, ct);
                // Older extensions ignore the new request fields and return the whole document.
                var selected = result.StartLine.HasValue ? result : DocumentReadRange.Select(result, startLine, lineCount, startColumn);
                return _inspectionResponseFormatter.FormatDocumentRead(selected);
            },
            cancellationToken,
            workspacePath: GetRoutableWorkspacePath(request.Path));
    }
    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "document_open", Title = "Document Open", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Opens a document through a routed Visual Studio session. Pass path, not documentPath. Compact output. Returns the active/opened document path directly.")]
    public async Task<ToolResponse<EditorDocumentInfo>> DocumentOpen(
        [Description(PathParameterDescription)]
        string? path = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (ValidateRequiredPath(path) is { } validation)
        {
            return ToolResponse<EditorDocumentInfo>.Fail(validation);
        }

        var trimmedPath = path!.Trim();
        var request = new DocumentOpenRequest { Path = trimmedPath };
        var target = CreateTarget(
            sessionId,
            solutionName,
            solutionPath,
            workspacePath: GetInferredWorkspacePath(request.Path, sessionId, solutionName, solutionPath));
        var dispatch = await _runtime.Dispatcher.DispatchAsync(
            target,
            (connection, ct) => connection.DocumentOpenAsync(request, ct),
            cancellationToken);

        var response = ToValueToolResponse(dispatch);
        if (!response.Success && IsDocumentNotFoundFailure(response.Message))
        {
            response = new ToolResponse<EditorDocumentInfo>(
                false,
                default,
                $"Document '{request.Path}' was not found in the routed Visual Studio workspace or on disk.",
                new Dictionary<string, string>
                {
                    ["error_code"] = ToolErrorCodes.InvalidRequest,
                    ["failureReason"] = "DocumentNotFound",
                    ["sessionId"] = dispatch.Session?.SessionId ?? string.Empty
                });
        }

        AuditToolResult(nameof(DocumentOpen), target, response.Success, dispatch.Session?.SessionId, response.Message, response.Metadata?.GetValueOrDefault("failureReason") ?? dispatch.FailureReason.ToString());
        return response;
    }
    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "open_relevant_files", Title = "Open Relevant Files", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Opens a set of relevant files in the routed Visual Studio session. Compact output. Returns document entries directly, retaining active-document information when supplied.")]
    public Task<ToolResponse<OpenRelevantFilesResult>> OpenRelevantFiles(
        [Description(DocumentPathsParameterDescription)]
        string[]? paths = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (paths is null || paths.Length == 0)
        {
            return Task.FromResult(ToolResponse<OpenRelevantFilesResult>.Fail("At least one path is required."));
        }

        var normalizedPaths = paths
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Select(path => path.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (normalizedPaths.Length == 0)
        {
            return Task.FromResult(ToolResponse<OpenRelevantFilesResult>.Fail("At least one path is required."));
        }

        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            async (connection, ct) =>
            {
                var documents = new List<EditorDocumentInfo>();
                foreach (var path in normalizedPaths)
                {
                    documents.Add(await connection.DocumentOpenAsync(new DocumentOpenRequest { Path = path }, ct));
                }

                return new OpenRelevantFilesResult(documents);
            },
            cancellationToken,
            workspacePath: normalizedPaths.Select(GetRoutableWorkspacePath).FirstOrDefault(path => path is not null));
    }

    private static string ExtractSnippet(string text, int centerLine, int contextLines)
    {
        var lines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n');
        if (lines.Length == 0)
        {
            return string.Empty;
        }

        var start = Math.Max(1, centerLine - contextLines);
        var end = Math.Min(lines.Length, centerLine + contextLines);
        return string.Join(
            Environment.NewLine,
            Enumerable.Range(start, end - start + 1)
                .Select(lineNumber => $"{lineNumber}: {lines[lineNumber - 1]}"));
    }

    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "document_list", Title = "Document List", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Lists open documents in a routed Visual Studio session. Compact output. Returns document entries directly, retaining active-document information when supplied.")]
    public Task<ToolResponse<DocumentListResult>> DocumentList(string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) =>
        DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            static (connection, ct) => connection.DocumentListAsync(ct),
            cancellationToken);
    [BrokerToolMetadata(BrokerToolCategory.EditDirect, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "document_close", Title = "Document Close", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Closes an open document with save, discard, or no-save policy. Compact output. Returns true on success; failures use MCP isError with an error message.")]
    public Task<ToolResponse<DocumentCloseResult>> DocumentClose(
        [Description(DocumentPathParameterDescription)]
        string path = "",
        DocumentClosePolicy policy = DocumentClosePolicy.NoSave,
        bool allowDirtyDiscard = false,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        var request = new DocumentCloseRequest
        {
            Path = path,
            Policy = policy,
            AllowDirtyDiscard = allowDirtyDiscard
        };

        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.DocumentCloseAsync(request, ct),
            cancellationToken);
    }
}
