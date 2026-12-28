using System.ComponentModel;
using ModelContextProtocol.Server;
using NetVsMcp.Contracts.Navigation;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Tools;

namespace NetVsMcp.Broker.Core.ToolServices.Editing;

internal sealed partial class EditingToolService : BrokerToolServiceBase
{
    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "rename_symbol_preview", Title = "Rename Symbol Preview", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Returns safe rename preview status for a code position.")]
    public Task<ToolResponse<RenameSymbolPreviewResult>> RenameSymbolPreview(
        [Description(DocumentPathParameterDescription)]
        string documentPath,
        [Description(LineParameterDescription)]
        int line,
        [Description(ColumnParameterDescription)]
        int column,
        string newName,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        var validation = CreateRenameRequest(documentPath, line, column, newName, out var request);
        if (validation is not null)
        {
            return Task.FromResult(ToolResponse<RenameSymbolPreviewResult>.Fail(validation));
        }

        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.CodeRenameSymbolPreviewAsync(request!, ct),
            cancellationToken,
            workspacePath: GetRoutableWorkspacePath(request!.DocumentPath));
    }

    [BrokerToolMetadata(BrokerToolCategory.EditDirect, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "rename_symbol_apply", Title = "Rename Symbol Apply", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Applies a Roslyn solution-wide rename for the symbol at a code position through the routed VS session. rename_symbol_preview shows the changes without applying them; apply recomputes them.")]
    public Task<ToolResponse<RenameSymbolApplyResult>> RenameSymbolApply(
        [Description(DocumentPathParameterDescription)]
        string documentPath,
        [Description(LineParameterDescription)]
        int line,
        [Description(ColumnParameterDescription)]
        int column,
        string newName,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        var validation = CreateRenameRequest(documentPath, line, column, newName, out var request);
        if (validation is not null)
        {
            return Task.FromResult(ToolResponse<RenameSymbolApplyResult>.Fail(validation));
        }

        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.CodeRenameSymbolApplyAsync(request!, ct),
            cancellationToken,
            workspacePath: GetRoutableWorkspacePath(request!.DocumentPath));
    }


    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "code_actions_list", Title = "Code Actions List", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Lists available code fixes and refactorings (like the VS lightbulb) at a code position or selection through the routed VS session. Nested choices are titled 'Parent > choice'.")]
    public Task<ToolResponse<CodeActionsListResult>> CodeActionsList(
        [Description(DocumentPathParameterDescription)]
        string documentPath,
        [Description(LineParameterDescription)]
        int line,
        [Description(ColumnParameterDescription)]
        int column,
        [Description("Optional selection end line (1-based). Omit for a single-position lookup.")]
        int? endLine = null,
        [Description("Optional selection end column (1-based). Omit for a single-position lookup.")]
        int? endColumn = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (ValidateCodePosition(documentPath, line, column) is { } validation)
        {
            return Task.FromResult(ToolResponse<CodeActionsListResult>.Fail(validation));
        }

        var request = new CodeActionsListRequest
        {
            DocumentPath = documentPath.Trim(),
            Line = line,
            Column = column,
            EndLine = endLine,
            EndColumn = endColumn
        };

        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.CodeActionsListAsync(request, ct),
            cancellationToken,
            workspacePath: GetRoutableWorkspacePath(request.DocumentPath));
    }

    [BrokerToolMetadata(BrokerToolCategory.EditDirect, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "code_actions_apply", Title = "Code Actions Apply", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Applies a code fix or refactoring. Pass an actionId from code_actions_list at the same position: it binds the original action to the workspace snapshot and rejects stale or reused selections. IDs expire after two minutes. Legacy index-only calls recompute actions and do not provide stale-selection protection.")]
    public Task<ToolResponse<CodeActionsApplyResult>> CodeActionsApply(
        [Description(DocumentPathParameterDescription)]
        string documentPath,
        [Description(LineParameterDescription)]
        int line,
        [Description(ColumnParameterDescription)]
        int column,
        [Description("Legacy action index. Omit when supplying actionId; index-only calls have no stale-source protection.")]
        int? index = null,
        [Description("Optional selection end line (1-based). Must match the code_actions_list call that produced the index.")]
        int? endLine = null,
        [Description("Optional selection end column (1-based). Must match the code_actions_list call that produced the index.")]
        int? endColumn = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default,
        string? actionId = null)
    {
        if (ValidateCodePosition(documentPath, line, column) is { } validation)
        {
            return Task.FromResult(ToolResponse<CodeActionsApplyResult>.Fail(validation));
        }
        if (string.IsNullOrWhiteSpace(actionId) && (index is null or < 0))
            return Task.FromResult(FailWithCode<CodeActionsApplyResult>("Supply actionId from code_actions_list, or an explicit nonnegative legacy index.", ToolErrorCodes.InvalidRequest));

        var request = new CodeActionsApplyRequest
        {
            DocumentPath = documentPath.Trim(),
            Line = line,
            Column = column,
            EndLine = endLine,
            EndColumn = endColumn,
            Index = index.GetValueOrDefault(),
            ActionId = actionId
        };

        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => string.IsNullOrWhiteSpace(actionId)
                ? connection.CodeActionsApplyAsync(request, ct)
                : connection.CodeActionsApplyVerifiedAsync(request, ct),
            cancellationToken,
            workspacePath: GetRoutableWorkspacePath(request.DocumentPath));
    }


    private static string? CreateRenameRequest(
        string documentPath, int line, int column, string newName, out RenameSymbolRequest? request)
    {
        request = null;
        if (ValidateCodePosition(documentPath, line, column) is { } validation)
        {
            return validation;
        }

        if (string.IsNullOrWhiteSpace(newName))
        {
            return "New name is required.";
        }

        request = new RenameSymbolRequest
        {
            DocumentPath = documentPath.Trim(),
            Line = line,
            Column = column,
            NewName = newName.Trim()
        };
        return null;
    }

}
