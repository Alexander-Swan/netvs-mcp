using System.Threading;
using System.Threading.Tasks;
using CodeActionsApplyRequest = NetVsMcp.Vsix.Capabilities.Editing.CodeActionsApplyRequest;
using CodeActionsApplyResult = NetVsMcp.Vsix.Capabilities.Editing.CodeActionsApplyResult;
using CodeActionsListRequest = NetVsMcp.Vsix.Capabilities.Editing.CodeActionsListRequest;
using CodeActionsListResult = NetVsMcp.Vsix.Capabilities.Editing.CodeActionsListResult;

namespace NetVsMcp.Vsix.Capabilities.Interfaces;

internal interface ICodeActionsCapabilityService
{
    Task<CodeActionsApplyResult> RevertCodeActionAsync(NetVsMcp.Contracts.Navigation.CodeActionRecoveryRequest request, CancellationToken cancellationToken);
    Task<CodeActionsListResult> ListCodeActionsAsync(CodeActionsListRequest request, CancellationToken cancellationToken);
    Task<CodeActionsApplyResult> ApplyCodeActionAsync(CodeActionsApplyRequest request, CancellationToken cancellationToken);
}
