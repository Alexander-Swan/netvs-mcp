using NetVsMcp.Contracts;

namespace NetVsMcp.Broker.Services;

public sealed record RouterClientStatus(McpClientDefinition Client, bool Detected, bool Registered);
public sealed record RouterManagementSnapshot(string Generation, long Revision, BrokerStatus Status,
    BrokerSettings Settings, IReadOnlyList<RouterClientStatus> Clients);

public interface IRouterManagementRpc
{
    Task<BrokerStatus> GetRouterStatusAsync(CancellationToken cancellationToken);
    Task<RouterManagementSnapshot> GetRouterManagementAsync(CancellationToken cancellationToken);
    Task<RouterManagementSnapshot> UpdateRouterSettingsAsync(string generation, long revision, BrokerSettings settings, CancellationToken cancellationToken);
    Task<RouterManagementSnapshot> RegisterRouterClientAsync(string clientId, CancellationToken cancellationToken);
    Task<ToolUsageSummaryResult> GetRouterUsageAsync(ToolUsageSummaryQuery query, CancellationToken cancellationToken);
}
