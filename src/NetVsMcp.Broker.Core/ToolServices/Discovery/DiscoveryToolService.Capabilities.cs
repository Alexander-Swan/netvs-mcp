using ModelContextProtocol.Server;
using NetVsMcp.Broker.Services;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Sessions;

namespace NetVsMcp.Broker.Core.ToolServices.Discovery;

[McpServerToolType]
internal sealed partial class DiscoveryToolService : BrokerToolServiceBase
{
    private readonly BrokerToolService _tools;
    internal DiscoveryToolService(BrokerToolService tools, BrokerRuntime runtime, IInspectionResponseFormatter formatter, DialogAutomationCoordinator dialogs)
        : base(runtime, formatter, dialogs) => _tools = tools;
    internal Task<ToolResponse<SessionCapabilityReport>> SessionCapabilities(string? sessionId = null,
        string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) =>
        DispatchValueAsync(sessionId, solutionName, solutionPath,
            async (connection, ct) => (await connection.SessionCapabilitiesAsync(ct)) with { BrokerVersion = _runtime.GetStatus().Version },
            cancellationToken, unsupportedByVsixMessage: "Session capability discovery is unavailable in the selected session.");

}
