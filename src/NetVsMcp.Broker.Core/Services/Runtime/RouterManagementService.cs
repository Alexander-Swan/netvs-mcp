using NetVsMcp.Contracts;

namespace NetVsMcp.Broker.Services;

internal sealed class RouterManagementService(BrokerRuntime runtime, IBrokerSettingsStore store) : IRouterManagementRpc
{
    private readonly object gate = new();
    private readonly string generation = Guid.NewGuid().ToString("N");
    private readonly McpClientRegistrationService clients = new();
    private long revision;
    private string? onboardingOwner;
    private DateTimeOffset onboardingClaimedUtc;

    public Task<RouterOnboardingClaim> TryBeginRouterOnboardingAsync(string instanceId, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(instanceId)) throw new ArgumentException("An instance identity is required.", nameof(instanceId));
        lock (gate)
        {
            if (store.Load().HasOnboarded) return Task.FromResult(RouterOnboardingClaim.Completed);
            if (onboardingOwner is not null && onboardingOwner != instanceId &&
                DateTimeOffset.UtcNow - onboardingClaimedUtc < TimeSpan.FromSeconds(30))
                return Task.FromResult(RouterOnboardingClaim.Busy);
            onboardingOwner = instanceId;
            onboardingClaimedUtc = DateTimeOffset.UtcNow;
            return Task.FromResult(RouterOnboardingClaim.Claimed);
        }
    }

    public Task CompleteRouterOnboardingAsync(string instanceId, bool shown, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        lock (gate)
        {
            if (onboardingOwner != instanceId) throw new InvalidOperationException("The onboarding claim belongs to another instance.");
            if (shown)
            {
                store.Update(settings => settings with { HasOnboarded = true });
            }
            onboardingOwner = null;
            return Task.CompletedTask;
        }
    }

    public Task<BrokerStatus> GetRouterStatusAsync(CancellationToken token)
    { token.ThrowIfCancellationRequested(); return Task.FromResult(runtime.GetStatus()); }

    public Task<RouterManagementSnapshot> GetRouterManagementAsync(CancellationToken token)
    { token.ThrowIfCancellationRequested(); lock (gate) return Task.FromResult(Snapshot()); }

    public Task<RouterManagementSnapshot> UpdateRouterSettingsAsync(string generation, long revision, BrokerSettings settings, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        lock (gate)
        {
            if (generation != this.generation || revision != this.revision)
                throw new InvalidOperationException("Router or settings changed. Refresh before saving.");
            if (settings.Port is < 1 or > 65535 || settings.UsageAnalyticsRetentionDays is <= 0)
                throw new ArgumentException("Port must be 1–65535 and retention must be positive or blank.");
            store.Update(current => settings with { HasOnboarded = current.HasOnboarded });
            this.revision++;
            return Task.FromResult(Snapshot());
        }
    }

    public Task<RouterManagementSnapshot> RegisterRouterClientAsync(string clientId, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        lock (gate)
        {
            var client = McpClientRegistrationService.KnownClients.Single(c => c.Id == clientId);
            clients.Register(client, runtime.Options, store.Load().BackupConfigBeforeRegistering);
            return Task.FromResult(Snapshot());
        }
    }

    public Task<ToolUsageSummaryResult> GetRouterUsageAsync(ToolUsageSummaryQuery query, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        return Task.FromResult(runtime.UsageAnalytics.Query(query, runtime.UsageAnalyticsEnabled, runtime.UsageAnalyticsRetentionDays));
    }

    private RouterManagementSnapshot Snapshot() => new(generation, revision, runtime.GetStatus(), store.Load(),
        McpClientRegistrationService.KnownClients.Select(c => new RouterClientStatus(c, clients.IsDetected(c), clients.IsRegistered(c, runtime.Options))).ToArray(),
        runtime.CurrentLogsDirectory, runtime.CurrentSessionsDirectory);
}
