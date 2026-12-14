using System.ComponentModel;
using ModelContextProtocol.Server;
using NetVsMcp.Broker.Services;
using NetVsMcp.Contracts.Navigation;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Tools;

namespace NetVsMcp.Broker.Core.ToolServices.Actions;

[McpServerToolType]
internal sealed partial class ActionsToolService : BrokerToolServiceBase
{
    private readonly BrokerToolService _tools;
    internal ActionsToolService(BrokerToolService tools, BrokerRuntime runtime, IInspectionResponseFormatter formatter, DialogAutomationCoordinator dialogs)
        : base(runtime, formatter, dialogs) => _tools = tools;
    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "code_actions_preview", Title = "Preview Code Action", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Previews the original actionId's text edits across existing source documents without applying them. Apply the same ID/position with code_actions_apply for that transformation. Workspace changes invalidate it; IDs expire after two minutes. Structural/custom operations are unsupported.")]
    public Task<ToolResponse<CodeActionsApplyResult>> CodeActionsPreview(string documentPath, int line, int column,
        string actionId, int? endLine = null, int? endColumn = null,
        string? sessionId = null, string? solutionName = null, string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        var error = ValidateCodePosition(documentPath, line, column);
        if (error != null || string.IsNullOrWhiteSpace(actionId))
            return Task.FromResult(ToolResponse<CodeActionsApplyResult>.Fail(error ?? "actionId is required."));
        var request = new CodeActionsApplyRequest
        {
            DocumentPath = documentPath.Trim(), Line = line, Column = column,
            EndLine = endLine, EndColumn = endColumn, ActionId = actionId, PreviewOnly = true
        };
        return DispatchValueAsync(sessionId, solutionName, solutionPath,
            (connection, ct) => connection.CodeActionsPreviewAsync(request, ct), cancellationToken,
            workspacePath: GetRoutableWorkspacePath(request.DocumentPath));
    }

}
