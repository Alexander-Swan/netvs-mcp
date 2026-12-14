using System.Threading;
using System.Threading.Tasks;
using ExecuteCommandRequest = NetVsMcp.Vsix.Capabilities.GeneralIde.ExecuteCommandRequest;
using ExecuteCommandResult = NetVsMcp.Vsix.Capabilities.GeneralIde.ExecuteCommandResult;
using ToolWindowRequest = NetVsMcp.Vsix.Capabilities.GeneralIde.ToolWindowRequest;
using ToolWindowResult = NetVsMcp.Vsix.Capabilities.GeneralIde.ToolWindowResult;
using WindowActivateRequest = NetVsMcp.Vsix.Capabilities.GeneralIde.WindowActivateRequest;
using WindowActivateResult = NetVsMcp.Vsix.Capabilities.GeneralIde.WindowActivateResult;
using WindowListResult = NetVsMcp.Vsix.Capabilities.GeneralIde.WindowListResult;

namespace NetVsMcp.Vsix.Capabilities.Interfaces;

internal interface IGeneralIdeCapabilityService
{
    Task<ExecuteCommandResult> ExecuteCommandAsync(ExecuteCommandRequest request, CancellationToken cancellationToken);

    Task<WindowListResult> WindowListAsync(CancellationToken cancellationToken);

    Task<WindowActivateResult> WindowActivateAsync(WindowActivateRequest request, CancellationToken cancellationToken);

    Task<ToolWindowResult> ToolWindowShowAsync(ToolWindowRequest request, CancellationToken cancellationToken);

    Task<ToolWindowResult> ToolWindowHideAsync(ToolWindowRequest request, CancellationToken cancellationToken);
}
