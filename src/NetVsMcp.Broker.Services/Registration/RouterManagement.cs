using NetVsMcp.Contracts;
using NetVsMcp.Contracts.Analytics;
using NetVsMcp.Contracts.Sessions;

namespace NetVsMcp.Broker.Services;

public sealed record RouterClientStatus(McpClientDefinition Client, bool Detected, bool Registered);
public enum RouterOnboardingClaim { Completed, Busy, Claimed }
public sealed record RouterManagementSnapshot(string Generation, long Revision, BrokerStatus Status,
    BrokerSettings Settings, IReadOnlyList<RouterClientStatus> Clients,
    string? CurrentLogsDirectory = null, string? CurrentSessionsDirectory = null,
    int RouterProcessId = 0, bool ApplyingSettings = false, string? ConfigurationError = null);

public interface IRouterManagementRpc
{
    Task<bool> RequestRouterHandoffAsync(string sessionId, CancellationToken cancellationToken);
    Task<RouterOnboardingClaim> TryBeginRouterOnboardingAsync(string instanceId, CancellationToken cancellationToken);
    Task CompleteRouterOnboardingAsync(string instanceId, bool shown, CancellationToken cancellationToken);
    Task<BrokerStatus> GetRouterStatusAsync(CancellationToken cancellationToken);
    Task<RouterManagementSnapshot> GetRouterManagementAsync(CancellationToken cancellationToken);
    Task<RouterManagementSnapshot> UpdateRouterSettingsAsync(string generation, long revision, BrokerSettings settings, CancellationToken cancellationToken);
    Task<RouterManagementSnapshot> RegisterRouterClientAsync(string clientId, CancellationToken cancellationToken);
    Task<ToolUsageSummaryResult> GetRouterUsageAsync(ToolUsageSummaryQuery query, CancellationToken cancellationToken);
}
