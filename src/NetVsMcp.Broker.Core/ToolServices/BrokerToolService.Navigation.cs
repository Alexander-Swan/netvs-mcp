using NetVsMcp.Contracts;
using ModelContextProtocol.Server;
using System.ComponentModel;
using System.IO;
using NetVsMcp.Contracts.Editing;
using NetVsMcp.Contracts.Navigation;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Tools;
using NetVsMcp.Contracts.Projects;

namespace NetVsMcp.Broker.Services;

internal sealed partial class BrokerToolService
{
    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "code_document_symbols", Title = "Code Document Symbols", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Lists formatted symbol labels for a document. Compact output.")]
    public async Task<ToolResponse<IReadOnlyCollection<string>>> CodeDocumentSymbols(
        [Description(DocumentPathParameterDescription)]
        string documentPath,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(documentPath))
        {
            return ToolResponse<IReadOnlyCollection<string>>.Fail("Document path is required.");
        }

        var target = CreateTarget(
            sessionId,
            solutionName,
            solutionPath,
            workspacePath: GetInferredWorkspacePath(documentPath, sessionId, solutionName, solutionPath));
        var dispatch = await _runtime.Dispatcher.DispatchAsync(
            target,
            (connection, ct) => connection.ListDocumentSymbolsAsync(documentPath, ct),
            cancellationToken);

        var response = ToToolResponse(dispatch);
        AuditToolResult(nameof(CodeDocumentSymbols), target, response.Success, dispatch.Session?.SessionId, response.Message, dispatch.FailureReason.ToString());
        return response;
    }
    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "code_go_to_definition", Title = "Code Go To Definition", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Finds source definitions and navigates to a single destination when available. Compact output. Returns an array of locations; entries with distinct related symbols retain their names.")]
    public Task<ToolResponse<GoToDefinitionResult>> CodeGoToDefinition(
        [Description(DocumentPathParameterDescription)]
        string documentPath,
        [Description(LineParameterDescription)]
        int line,
        [Description(ColumnParameterDescription)]
        int column,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (ValidateCodePosition(documentPath, line, column) is { } validation)
        {
            return Task.FromResult(ToolResponse<GoToDefinitionResult>.Fail(validation));
        }

        var request = new CodePositionRequest
        {
            DocumentPath = documentPath.Trim(),
            Line = line,
            Column = column
        };

        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.CodeGoToDefinitionAsync(request, ct),
            cancellationToken,
            workspacePath: GetRoutableWorkspacePath(request.DocumentPath));
    }
    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "code_find_references", Title = "Code Find References", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Finds symbol references through a routed Visual Studio session. Returns symbol and references directly, without a success/value envelope. Symbol names include their containing type/namespace; locations use solution-relative file:line:column (external files remain absolute). References inherit the top-level symbol unless a different related symbol is returned. isImplicit is present only when true. Failures use the MCP error response. Compact output. Returns the requested data directly. Pagination, truncation, unavailable evidence and distinct identities remain explicit.")]
    public Task<ToolResponse<FindReferencesResult>> CodeFindReferences(
        [Description(DocumentPathParameterDescription)]
        string documentPath,
        [Description(LineParameterDescription)]
        int line,
        [Description(ColumnParameterDescription)]
        int column,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (ValidateCodePosition(documentPath, line, column) is { } validation)
        {
            return Task.FromResult(ToolResponse<FindReferencesResult>.Fail(validation));
        }

        var request = new CodePositionRequest
        {
            DocumentPath = documentPath.Trim(),
            Line = line,
            Column = column
        };

        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.CodeFindReferencesAsync(request, ct),
            cancellationToken,
            workspacePath: GetRoutableWorkspacePath(request.DocumentPath));
    }
    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "symbol_context", Title = "Symbol Context", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Returns a nearby snippet, definitions, and up to 50 references for the symbol at a code position. Compact output. Plain reference entries are location strings. Use code_find_references when referencesTruncated is true.")]
    public Task<ToolResponse<SymbolContextResult>> SymbolContext(
        [Description(DocumentPathParameterDescription)]
        string documentPath,
        [Description(LineParameterDescription)]
        int line,
        [Description(ColumnParameterDescription)]
        int column,
        int contextLines = 4,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (ValidateCodePosition(documentPath, line, column) is { } validation)
        {
            return Task.FromResult(ToolResponse<SymbolContextResult>.Fail(validation));
        }

        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            async (connection, ct) =>
            {
                var position = new CodePositionRequest { DocumentPath = documentPath.Trim(), Line = line, Column = column };
                var document = await connection.DocumentReadAsync(new DocumentReadRequest { Path = position.DocumentPath }, ct);
                return new SymbolContextResult(
                    document,
                    await connection.CodeGoToDefinitionAsync(position, ct),
                    await connection.CodeFindReferencesAsync(position, ct),
                    ExtractSnippet(document.Text, line, Math.Max(0, contextLines)));
            },
            cancellationToken,
            workspacePath: GetRoutableWorkspacePath(documentPath));
    }

    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "find_implementations", Title = "Find Implementations", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Returns best-effort implementation lookup status for a code position. Compact output. Returns symbol and locations. Identical nested symbols are inherited; related symbols and navigation outcomes remain explicit.")]
    public Task<ToolResponse<FindImplementationsResult>> FindImplementations(
        [Description(DocumentPathParameterDescription)]
        string documentPath,
        [Description(LineParameterDescription)]
        int line,
        [Description(ColumnParameterDescription)]
        int column,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (ValidateCodePosition(documentPath, line, column) is { } validation)
        {
            return Task.FromResult(ToolResponse<FindImplementationsResult>.Fail(validation));
        }

        var position = new CodePositionRequest { DocumentPath = documentPath.Trim(), Line = line, Column = column };
        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.CodeFindImplementationsAsync(position, ct),
            cancellationToken,
            workspacePath: GetRoutableWorkspacePath(position.DocumentPath));
    }

    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "call_hierarchy_get", Title = "Call Hierarchy Get", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Returns the call hierarchy (incoming callers and/or outgoing callees) for the symbol at a code position through a routed Visual Studio session. Compact output. Returns incoming/outgoing trees with qualified symbols and call-site locations; recursion/truncation evidence is preserved.")]
    public Task<ToolResponse<CallHierarchyResult>> CallHierarchyGet(
        [Description(DocumentPathParameterDescription)]
        string documentPath,
        [Description(LineParameterDescription)]
        int line,
        [Description(ColumnParameterDescription)]
        int column,
        [Description("Direction: incoming, outgoing, or both. Defaults to incoming.")]
        string direction = "incoming",
        [Description("Maximum recursion depth (1-6). Defaults to 3.")]
        int maxDepth = 3,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (ValidateCodePosition(documentPath, line, column) is { } validation)
        {
            return Task.FromResult(ToolResponse<CallHierarchyResult>.Fail(validation));
        }

        var request = new CallHierarchyRequest
        {
            DocumentPath = documentPath.Trim(),
            Line = line,
            Column = column,
            Direction = direction,
            MaxDepth = maxDepth
        };

        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.CallHierarchyGetAsync(request, ct),
            cancellationToken,
            workspacePath: GetRoutableWorkspacePath(request.DocumentPath));
    }

    private static string ResolveSearchRoot(string? rootPath, SolutionInfoResult solution)
    {
        var candidate = NormalizeOptional(rootPath);
        if (candidate is not null && !Path.IsPathRooted(candidate) && !string.IsNullOrWhiteSpace(solution.Path))
        {
            var solutionDirectory = Path.GetDirectoryName(solution.Path);
            if (!string.IsNullOrWhiteSpace(solutionDirectory))
            {
                candidate = Path.Combine(solutionDirectory, candidate);
            }
        }

        if (candidate is null && !string.IsNullOrWhiteSpace(solution.Path))
        {
            candidate = Path.GetDirectoryName(solution.Path);
        }

        if (string.IsNullOrWhiteSpace(candidate))
        {
            throw new DirectoryNotFoundException("A root path or routed solution path is required.");
        }

        var fullPath = Path.GetFullPath(candidate);
        if (!Directory.Exists(fullPath))
        {
            throw new DirectoryNotFoundException($"Root path '{fullPath}' does not exist.");
        }

        return fullPath;
    }

    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "editor_find", Title = "Editor Find", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Finds text in one editor document. Compact output. Returns the file once with line:column matches, optional surrounding text, and truncation evidence.")]
    public Task<ToolResponse<TextSearchResult>> EditorFind(
        string query,
        [Description(OptionalDocumentPathParameterDescription)]
        string path = "",
        bool matchCase = false,
        bool wholeWord = false,
        bool useRegex = false,
        int maxResults = 50,
        int contextLines = 0,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return Task.FromResult(FailWithCode<TextSearchResult>("Query is required.", ToolErrorCodes.InvalidRequest));
        }

        if (maxResults <= 0)
        {
            return Task.FromResult(FailWithCode<TextSearchResult>("Max results must be greater than zero.", ToolErrorCodes.InvalidRequest));
        }

        var request = new EditorFindRequest
        {
            Path = path,
            Query = query,
            MatchCase = matchCase,
            WholeWord = wholeWord,
            UseRegex = useRegex,
            MaxResults = maxResults,
            ContextLines = contextLines
        };

        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.EditorFindAsync(request, ct),
            cancellationToken);
    }
    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "find_in_files", Title = "Find In Files", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Runs Visual Studio Find in Files for a solution or root path. Compact output. Returns position/text matches with match/context information and truncation evidence.")]
    public Task<ToolResponse<TextSearchResult>> FindInFiles(
        string query,
        [Description("Optional search root relative to the solution or an absolute path. Prefer forward slashes, for example src/Project; if using Windows backslashes in JSON, escape them as double backslashes.")]
        string? rootPath = null,
        string? filePattern = null,
        bool matchCase = false,
        bool wholeWord = false,
        bool useRegex = false,
        int maxResults = 50,
        int contextLines = 0,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return Task.FromResult(FailWithCode<TextSearchResult>("Query is required.", ToolErrorCodes.InvalidRequest));
        }

        if (maxResults <= 0)
        {
            return Task.FromResult(FailWithCode<TextSearchResult>("Max results must be greater than zero.", ToolErrorCodes.InvalidRequest));
        }

        var request = new FindInFilesRequest
        {
            Query = query,
            RootPath = rootPath,
            FilePattern = filePattern,
            MatchCase = matchCase,
            WholeWord = wholeWord,
            UseRegex = useRegex,
            MaxResults = maxResults,
            ContextLines = contextLines
        };

        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.FindInFilesAsync(request, ct),
            cancellationToken,
            rootPath: GetRoutableWorkspacePath(rootPath));
    }
    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "code_go_to_implementation", Title = "Code Go To Implementation", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Finds implementation locations for a symbol at a code position. Compact output. Returns symbol and locations. Identical nested symbols are inherited; related symbols and navigation outcomes remain explicit.")]
    public Task<ToolResponse<FindImplementationsResult>> CodeGoToImplementation(
        [Description(DocumentPathParameterDescription)]
        string documentPath,
        int line,
        int column,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (ValidateCodePosition(documentPath, line, column) is { } validation)
        {
            return Task.FromResult(FailWithCode<FindImplementationsResult>(validation, ToolErrorCodes.InvalidRequest));
        }

        var request = new CodePositionRequest
        {
            DocumentPath = documentPath,
            Line = line,
            Column = column
        };
        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.CodeFindImplementationsAsync(request, ct),
            cancellationToken);
    }
    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "code_workspace_symbols", Title = "Code Workspace Symbols", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Searches symbols in the live Visual Studio workspace. Compact output. Returns qualified name/kind/location entries, preserving truncation/pagination when applicable.")]
    public Task<ToolResponse<CodeWorkspaceSymbolsResult>> CodeWorkspaceSymbols(string query, int maxResults = 50, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return Task.FromResult(FailWithCode<CodeWorkspaceSymbolsResult>("Query is required.", ToolErrorCodes.InvalidRequest));
        }

        if (maxResults <= 0)
        {
            return Task.FromResult(FailWithCode<CodeWorkspaceSymbolsResult>("Max results must be greater than zero.", ToolErrorCodes.InvalidRequest));
        }

        var request = new CodeWorkspaceSymbolsRequest { Query = query, MaxResults = maxResults };
        return DispatchValueAsync(sessionId, solutionName, solutionPath, (connection, ct) => connection.CodeWorkspaceSymbolsAsync(request, ct), cancellationToken);
    }
}
