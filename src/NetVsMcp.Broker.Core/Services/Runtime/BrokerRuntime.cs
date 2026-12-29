using System.Diagnostics;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using NetVsMcp.Broker.Core.ToolServices;
using NetVsMcp.Contracts.Logging;
using NetVsMcp.Contracts.Sessions;

namespace NetVsMcp.Broker.Services;

public sealed class BrokerRuntime
{
    // Stale-session sweeping previously only happened as a side effect of the WPF
    // MainWindowViewModel.Refresh() - a UI-layer method - so it would silently stop happening
    // if the status window were never opened. Own it here instead, as a runtime-level timer.
    private static readonly TimeSpan StaleSessionSweepInterval = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan VsixIdleShutdownInitialDelay = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan VsixIdleShutdownInterval = TimeSpan.FromSeconds(5);

    // Audit-yyyyMMdd.jsonl is a daily rolling log. Keep today's file by default and prune older
    // files once at startup and then daily, similar in spirit to SessionManifestService.CleanupStale.
    private static readonly TimeSpan AuditLogPruneInterval = TimeSpan.FromHours(24);
    private static readonly TimeSpan UsageAnalyticsPruneInterval = TimeSpan.FromHours(24);
    public const int DefaultAuditLogRetentionDays = 1;

    private readonly LocalMcpHttpHost _httpHost;
    private readonly VsixRegistrationPipeListener _registrationPipeListener;
    private readonly IBrokerSettingsStore _settingsStore;
    private readonly BrokerShutdownPolicy _shutdownPolicy;
    private System.Threading.Timer? _staleSessionSweepTimer;
    private System.Threading.Timer? _vsixIdleShutdownTimer;
    private System.Threading.Timer? _auditLogPruneTimer;
    private System.Threading.Timer? _usageAnalyticsPruneTimer;
    private volatile bool _hasSeenVisualStudioSession;
    private readonly TaskCompletionSource<bool> _listenersStopped = new(TaskCreationOptions.RunContinuationsAsynchronously);

    internal BrokerRuntime(BrokerOptions options, SessionRegistry sessions)
        : this(
            options,
            sessions,
            new VsSessionConnectionMap(),
            new VisualStudioLauncher(sessions),
            new BrokerRegistrationRpcService(sessions),
            new AuditLogService(options.EffectiveLogsDirectory),
            new DisabledToolUsageAnalyticsService(options.AnalyticsDatabaseFilePath),
            new SessionManifestService(options.EffectiveSessionsDirectory),
            new BrokerSettingsStore(options.EffectiveSettingsFilePath),
            new BestPracticeGuideCatalog())
    {
    }

    internal BrokerRuntime(
        BrokerOptions options,
        SessionRegistry sessions,
        IVsSessionConnectionMap connections,
        VisualStudioLauncher launcher,
        BrokerRegistrationRpcService registration,
        IAuditLogService auditLog,
        IToolUsageAnalyticsService usageAnalytics,
        ISessionManifestService sessionManifests,
        IBrokerSettingsStore settingsStore,
        BestPracticeGuideCatalog bestPracticeGuides,
        BrokerShutdownPolicy? shutdownPolicy = null,
        IDialogAutomationService? dialogAutomation = null,
        IMcpResponseFormatter? responseFormatter = null,
        IInspectionResponseFormatter? inspectionResponseFormatter = null)
    {
        Options = options;
        Sessions = sessions;
        StartedUtc = DateTimeOffset.UtcNow;
        Connections = connections;
        Dialogs = new DialogAutomationCoordinator(dialogAutomation ?? new DialogAutomationService());
        var sessionDispatcher = new VsSessionDispatcher(sessions, Connections);
        Mutations = sessionDispatcher.Mutations;
        DialogOperations = new DialogAwareSessionDispatcher(sessionDispatcher, sessions, Dialogs, connections: connections);
        Dispatcher = DialogOperations;
        Launcher = launcher;
        Registration = registration;
        AuditLog = auditLog;
        UsageAnalytics = usageAnalytics;
        SessionManifests = sessionManifests;
        _settingsStore = settingsStore;
        _shutdownPolicy = shutdownPolicy ?? new BrokerShutdownPolicy();
        BestPracticeGuides = bestPracticeGuides;
        Tools = new BrokerToolService(this, inspectionResponseFormatter ?? new InspectionResponseFormatter());
        _httpHost = new LocalMcpHttpHost(options, Tools, BestPracticeGuides,
            responseFormatter ?? new CompactMcpResponseFormatter());
        _registrationPipeListener = new VsixRegistrationPipeListener(options, sessions, Connections, _shutdownPolicy,
            new RouterManagementService(this, settingsStore));
        Sessions.SessionsChanged += OnSessionsChanged;
        Sessions.SessionConnected += OnSessionConnected;
    }

    internal static BrokerRuntime Create(IServiceProvider provider) => new(
        provider.GetRequiredService<BrokerOptions>(),
        provider.GetRequiredService<SessionRegistry>(),
        provider.GetRequiredService<IVsSessionConnectionMap>(),
        provider.GetRequiredService<VisualStudioLauncher>(),
        provider.GetRequiredService<BrokerRegistrationRpcService>(),
        provider.GetRequiredService<IAuditLogService>(),
        provider.GetRequiredService<IToolUsageAnalyticsService>(),
        provider.GetRequiredService<ISessionManifestService>(),
        provider.GetRequiredService<IBrokerSettingsStore>(),
        provider.GetRequiredService<BestPracticeGuideCatalog>(),
        provider.GetService<BrokerShutdownPolicy>(),
        responseFormatter: provider.GetRequiredService<IMcpResponseFormatter>(),
        inspectionResponseFormatter: provider.GetRequiredService<IInspectionResponseFormatter>());

    public BrokerOptions Options { get; }
    internal Action<BrokerSettings>? RestartRequested { get; set; }
    internal Func<int, bool>? HandoffRequested { get; set; }
    internal bool ApplyingSettings { get; set; }
    internal string? ConfigurationError { get; set; }
    internal void ApplyImmediateSettings() => PruneUsageAnalytics();
    internal SessionMutationCoordinator Mutations { get; }

    /// <summary>The port the broker is actually listening on for this run.</summary>
    public int CurrentPort => Options.Port;

    /// <summary>The named pipe the broker is actually listening on for this run.</summary>
    public string CurrentPipeName => Options.PipeName;

    /// <summary>The logs folder the broker is actually using for this run.</summary>
    public string CurrentLogsDirectory => Options.EffectiveLogsDirectory;

    /// <summary>The sessions folder the broker is actually using for this run.</summary>
    public string CurrentSessionsDirectory => Options.EffectiveSessionsDirectory;

    /// <summary>
    /// The port saved for the next broker start, or <c>null</c> if no override is configured
    /// and the compiled-in default (5050 Release / 5051 Debug) will be used. Setting this does
    /// not affect the currently running HTTP listener; the broker must be restarted to apply it.
    /// </summary>
    public int? PendingPort
    {
        get => _settingsStore.Load().Port;
        set => UpdatePendingSetting(s => s with { Port = value }, $"port override to '{value?.ToString() ?? "(default)"}'");
    }

    /// <summary>The logs folder saved for the next broker start. Requires a restart to apply.</summary>
    public string? PendingLogsDirectory
    {
        get => _settingsStore.Load().LogsDirectory;
        set => UpdatePendingSetting(s => s with { LogsDirectory = value }, $"logs folder override to '{value ?? "(default)"}'");
    }

    /// <summary>The sessions folder saved for the next broker start. Requires a restart to apply.</summary>
    public string? PendingSessionsDirectory
    {
        get => _settingsStore.Load().SessionsDirectory;
        set => UpdatePendingSetting(s => s with { SessionsDirectory = value }, $"sessions folder override to '{value ?? "(default)"}'");
    }

    /// <summary>Whether update checks should include dev/pre-release versions. Applies immediately, no restart required.</summary>
    public bool IncludeDevVersionUpdates
    {
        get => _settingsStore.Load().IncludeDevVersionUpdates;
        set => _settingsStore.Update(s => s with { IncludeDevVersionUpdates = value });
    }

    /// <summary>Whether registering NetVsMcp with a client backs up its existing config file first. Applies immediately.</summary>
    public bool BackupConfigBeforeRegistering
    {
        get => _settingsStore.Load().BackupConfigBeforeRegistering;
        set => _settingsStore.Update(s => s with { BackupConfigBeforeRegistering = value });
    }

    public bool HasOnboarded => _settingsStore.Load().HasOnboarded;

    public void MarkOnboarded() =>
        _settingsStore.Update(s => s with { HasOnboarded = true });

    /// <summary>
    /// The version of the last update the user chose to ignore, or <c>null</c> if none was ignored.
    /// Suppresses the update banner for that specific version only; a newer release still surfaces.
    /// </summary>
    public string? IgnoredUpdateVersion
    {
        get => _settingsStore.Load().IgnoredUpdateVersion;
        set => _settingsStore.Update(s => s with { IgnoredUpdateVersion = value });
    }

    /// <summary>How many calendar-day audit log files to keep, including today.</summary>
    public int AuditLogRetentionDays => DefaultAuditLogRetentionDays;

    public bool UsageAnalyticsEnabled
    {
        get => _settingsStore.Load().UsageAnalyticsEnabled;
        set => _settingsStore.Update(s => s with { UsageAnalyticsEnabled = value });
    }

    public int? UsageAnalyticsRetentionDays
    {
        get => _settingsStore.Load().UsageAnalyticsRetentionDays;
        set
        {
            if (value is <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "Usage analytics retention days must be blank or greater than zero.");
            }

            _settingsStore.Update(s => s with { UsageAnalyticsRetentionDays = value });
            PruneUsageAnalytics();
        }
    }

    public BrokerLogLevel MinimumLogLevel
    {
        get => _settingsStore.Load().MinimumLogLevel;
        set => _settingsStore.Update(s => s with { MinimumLogLevel = value });
    }

    public event EventHandler? PendingSettingsChanged;
    internal event EventHandler? Stopped;

    /// <summary>Ends when <see cref="StopAsync"/> has stopped both listeners and all requests, before <see cref="Stopped"/>.</summary>
    internal Task ListenersStopped => _listenersStopped.Task;

    private void UpdatePendingSetting(Func<BrokerSettings, BrokerSettings> mutate, string description)
    {
        _settingsStore.Update(mutate);
        Trace.WriteLine($"NetVsMcp broker {description}. Restart the broker to apply.");
        PendingSettingsChanged?.Invoke(this, EventArgs.Empty);
    }

    public SessionRegistry Sessions { get; }

    public IVsSessionConnectionMap Connections { get; }

    public IVsSessionDispatcher Dispatcher { get; }

    internal DialogAutomationCoordinator Dialogs { get; }

    internal DialogAwareSessionDispatcher DialogOperations { get; }

    internal VisualStudioLauncher Launcher { get; }

    internal BrokerToolService Tools { get; }

    internal BrokerRegistrationRpcService Registration { get; }

    public IAuditLogService AuditLog { get; }

    public IToolUsageAnalyticsService UsageAnalytics { get; }

    public ISessionManifestService SessionManifests { get; }

    internal BestPracticeGuideCatalog BestPracticeGuides { get; }

    public DateTimeOffset StartedUtc { get; }

    public bool IsHttpEndpointRunning => _httpHost.IsRunning;

    public bool IsRegistrationPipeRunning => _registrationPipeListener.IsRunning;

    public string Version =>
        Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "0.0.0";

    public BrokerStatus GetStatus() => new(
        IsHttpEndpointRunning,
        Options.McpEndpoint,
        Options.PipeName,
        StartedUtc,
        Version,
        Sessions.ListSessionStatuses());

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await _httpHost.StartAsync(cancellationToken);
        await _registrationPipeListener.StartAsync(cancellationToken);
        Trace.WriteLine($"NetVsMcp broker endpoint listening at {Options.McpEndpoint}.");
        Trace.WriteLine($"NetVsMcp VSIX registration pipe listening at {Options.PipeName}.");

        _staleSessionSweepTimer = new System.Threading.Timer(
            _ => SweepStaleSessions(),
            null,
            StaleSessionSweepInterval,
            StaleSessionSweepInterval);

        if (_shutdownPolicy.IsShutdownAllowed())
        {
            _vsixIdleShutdownTimer = new System.Threading.Timer(
                _ => RequestShutdownIfNoSessionsRemain(),
                null,
                VsixIdleShutdownInitialDelay,
                VsixIdleShutdownInterval);
        }

        _auditLogPruneTimer = new System.Threading.Timer(
            _ => PruneAuditLogs(),
            null,
            TimeSpan.Zero,
            AuditLogPruneInterval);

        _usageAnalyticsPruneTimer = new System.Threading.Timer(
            _ => PruneUsageAnalytics(),
            null,
            TimeSpan.Zero,
            UsageAnalyticsPruneInterval);
    }

    public async Task StopAsync()
    {
        var timers = new[] { _staleSessionSweepTimer, _vsixIdleShutdownTimer, _auditLogPruneTimer, _usageAnalyticsPruneTimer };
        _staleSessionSweepTimer = null;
        _vsixIdleShutdownTimer = null;
        _auditLogPruneTimer = null;
        _usageAnalyticsPruneTimer = null;
        await Task.WhenAll(timers.Select(DrainTimerAsync));

        try { await _registrationPipeListener.StopAsync(); }
        finally
        {
            try { await _httpHost.StopAsync(); }
            finally
            {
                Sessions.SessionsChanged -= OnSessionsChanged;
                Sessions.SessionConnected -= OnSessionConnected;
                _listenersStopped.TrySetResult(true);
                Stopped?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    private static async Task DrainTimerAsync(System.Threading.Timer? timer)
    {
        if (timer is null) return;
        using var finished = new ManualResetEvent(false);
        if (timer.Dispose(finished)) await Task.Run(() => finished.WaitOne()).ConfigureAwait(false);
    }

    private void SweepStaleSessions()
    {
        try
        {
            var removed = Sessions.RemoveStaleSessions();
            if (removed > 0)
            {
                Trace.WriteLine($"NetVsMcp broker swept {removed} stale Visual Studio session(s).");
                RequestShutdownIfNoSessionsRemain();
            }
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"NetVsMcp broker stale-session sweep failed: {ex}");
        }
    }

    private void RequestShutdownIfNoSessionsRemain()
    {
        try
        {
            if (Sessions.ListSessions().Count > 0)
            {
                return;
            }

            if (!_hasSeenVisualStudioSession)
            {
                return;
            }

            var response = Registration.ShutdownAsync(CancellationToken.None)
                .ConfigureAwait(false)
                .GetAwaiter()
                .GetResult();
            if (response.Success)
            {
                Trace.WriteLine("NetVsMcp broker requested shutdown because no Visual Studio sessions remain.");
            }
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"NetVsMcp broker idle shutdown check failed: {ex}");
        }
    }

    private void PruneAuditLogs()
    {
        try
        {
            var removed = AuditLog.PruneOldLogs(AuditLogRetentionDays);
            if (removed > 0)
            {
                Trace.WriteLine($"NetVsMcp broker pruned {removed} audit log file(s) older than {AuditLogRetentionDays} day(s).");
            }
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"NetVsMcp broker audit log pruning failed: {ex}");
        }
    }

    private void PruneUsageAnalytics()
    {
        try
        {
            if (!UsageAnalyticsEnabled || UsageAnalyticsRetentionDays is not int retentionDays)
            {
                return;
            }

            var removed = UsageAnalytics.PruneOldBuckets(retentionDays);
            if (removed > 0)
            {
                Trace.WriteLine($"NetVsMcp broker pruned {removed} usage analytics bucket(s) older than {retentionDays} day(s).");
            }
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"NetVsMcp broker usage analytics pruning failed: {ex}");
        }
    }

    private void OnSessionsChanged(object? sender, EventArgs e)
    {
        try
        {
            SessionManifests.Sync(Sessions.ListSessions());
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"NetVsMcp session manifest sync failed: {ex}");
        }
    }

    private void OnSessionConnected(object? sender, SessionConnectedEventArgs e)
    {
        _ = e;
        _hasSeenVisualStudioSession = true;
    }
}
