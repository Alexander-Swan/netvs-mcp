using NetVsMcp.Contracts;
using NetVsMcp.Contracts.Analytics;
using NetVsMcp.Contracts.Routing;
using NetVsMcp.Contracts.Sessions;

namespace NetVsMcp.Broker.Services;

internal sealed class RouterManagementService(BrokerRuntime runtime, IBrokerSettingsStore store) : IRouterManagementRpc
{
    private readonly object gate = new();
    private readonly string generation = Guid.NewGuid().ToString("N");
    private readonly McpClientRegistrationService clients = new();
    private long revision;
    private string? onboardingOwner;
    private DateTimeOffset onboardingClaimedUtc;

    public Task<bool> RequestRouterHandoffAsync(string sessionId, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        lock (gate)
        {
            var route = runtime.Sessions.Resolve(new RoutingTarget(SessionId: sessionId));
            if (!route.Success || route.Session is null) throw new InvalidOperationException("The selected VS session is no longer registered.");
            using var process = System.Diagnostics.Process.GetCurrentProcess();
            if (route.Session.ProcessId == process.Id) return Task.FromResult(true);
            return Task.FromResult(runtime.HandoffRequested?.Invoke(route.Session.ProcessId) ?? false);
        }
    }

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
            var previous = store.Load();
            var reconnect = previous.Port != settings.Port || previous.LogsDirectory != settings.LogsDirectory || previous.SessionsDirectory != settings.SessionsDirectory;
            if (reconnect && runtime.RestartRequested is not null) ValidateLiveSettings(previous, settings);
            store.Update(current => settings with { HasOnboarded = current.HasOnboarded });
            this.revision++;
            runtime.ApplyImmediateSettings();
            if (reconnect && runtime.RestartRequested is not null)
            {
                runtime.ApplyingSettings = true;
                runtime.RestartRequested(previous);
            }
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
        runtime.CurrentLogsDirectory, runtime.CurrentSessionsDirectory,
        System.Diagnostics.Process.GetCurrentProcess().Id, runtime.ApplyingSettings, runtime.ConfigurationError);

    private void ValidateLiveSettings(BrokerSettings previous, BrokerSettings settings)
    {
        var port = settings.Port ?? BrokerOptions.DefaultPort;
        if (previous.Port != settings.Port && port != runtime.CurrentPort)
        {
            var probe = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, port);
            try { probe.Start(); }
            finally { probe.Stop(); }
        }
        void CheckDirectory(string path)
        {
            System.IO.Directory.CreateDirectory(path);
            var probe = System.IO.Path.Combine(path, ".netvsmcp-write-" + Guid.NewGuid().ToString("N"));
            using (new System.IO.FileStream(probe, System.IO.FileMode.CreateNew, System.IO.FileAccess.Write,
                System.IO.FileShare.None, 1, System.IO.FileOptions.DeleteOnClose)) { }
        }
        if (previous.LogsDirectory != settings.LogsDirectory) CheckDirectory(settings.LogsDirectory ?? BrokerOptions.DefaultLogsDirectory);
        if (previous.SessionsDirectory != settings.SessionsDirectory) CheckDirectory(settings.SessionsDirectory ?? BrokerOptions.DefaultSessionsDirectory);
    }
}
