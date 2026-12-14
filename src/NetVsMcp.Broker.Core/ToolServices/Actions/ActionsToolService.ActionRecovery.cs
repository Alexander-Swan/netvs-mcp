using System.ComponentModel;
using ModelContextProtocol.Server;
using NetVsMcp.Contracts.Navigation;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Tools;

namespace NetVsMcp.Broker.Core.ToolServices.Actions;

internal sealed partial class ActionsToolService : BrokerToolServiceBase
{
    [BrokerToolMetadata(BrokerToolCategory.EditDirect, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "code_actions_revert", Title = "Revert Owned Code Action", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Reverts only verified source changes from a recoveryId, preserving developer edits. Receipts are single-use, capped at 32, expire after 15 minutes and vanish on VS restart; later workspace source/project changes reject them. Scoped recovery, not global VS undo. Returns observed source versions/new receipt; inspect partial/unknown outcomes before retrying.")]
    public Task<ToolResponse<CodeActionsApplyResult>> CodeActionsRevert(string recoveryId,
        string? sessionId = null, string? solutionName = null, string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(recoveryId)) return Task.FromResult(FailWithCode<CodeActionsApplyResult>("recoveryId is required.", ToolErrorCodes.InvalidRequest));
        return DispatchValueAsync(sessionId, solutionName, solutionPath,
            (connection, ct) => connection.CodeActionsRevertAsync(new() { RecoveryId = recoveryId }, ct), cancellationToken);
    }

}
