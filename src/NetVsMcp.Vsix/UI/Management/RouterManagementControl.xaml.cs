using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Threading;
using NetVsMcp.Broker.Services;
using NetVsMcp.Contracts;
using NetVsMcp.Vsix.Routing;
using NetVsMcp.Vsix.Sessions;
using NetVsMcp.Contracts.Analytics;
using NetVsMcp.Contracts.Logging;

namespace NetVsMcp.Vsix.UI.Management;

internal sealed partial class RouterManagementControl : UserControl
{
    private readonly Func<JoinableTaskFactory> getTaskFactory;
    private JoinableTaskFactory TaskFactory => getTaskFactory();
    private RouterManagementSnapshot? snapshot;
    private RouterManagementSnapshot? settingsSnapshot;
    private readonly RouterPanelRefresh refresh;
    private readonly DispatcherTimer refreshTimer;

    public RouterManagementControl() : this(() => throw new InvalidOperationException("The control must be hosted by its Visual Studio package.")) { }

    internal RouterManagementControl(Func<JoinableTaskFactory> getTaskFactory)
    {
        this.getTaskFactory = getTaskFactory;
        InitializeComponent();
        logLevel.ItemsSource = Enum.GetValues(typeof(BrokerLogLevel));
        portLabel.Text = $"HTTP port (default: {BrokerOptions.DefaultPort})";
#if DEBUG
        statisticsNavigation.Visibility = Visibility.Visible;
#endif
        refresh = new RouterPanelRefresh(
            () => RouterManagementClient.CallAsync((rpc, ct) => rpc.GetRouterManagementAsync(ct)),
            Apply, ex =>
            {
                Trace.TraceInformation("NetVsMcp panel reconnecting: {0}", ex.Message);
                status.Text = "Waiting for the NetVsMcp router… Reconnecting automatically.";
            });
        refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        if (DesignerProperties.GetIsInDesignMode(this)) return;
        refreshTimer.Tick += (_, _) => TaskFactory.RunAsync(() => refresh.RefreshAsync()).FileAndForget("NetVsMcp/Management/Refresh");
        Loaded += (_, _) => { refreshTimer.Start(); TaskFactory.RunAsync(RefreshAsync).FileAndForget("NetVsMcp/Management/Load"); };
        Unloaded += (_, _) => refreshTimer.Stop();
    }

    internal void ShowClients() => SelectPage(clientsNavigation);
    internal void ShowSettings() => SelectPage(settingsNavigation);

    private void OnNavigate(object sender, RoutedEventArgs args) => SelectPage((ToggleButton)sender);

    private void SelectPage(ToggleButton selected)
    {
        foreach (var button in navigation.Children.OfType<ToggleButton>())
            button.IsChecked = button == selected;
        foreach (var page in pages.Children.OfType<FrameworkElement>())
            page.Visibility = Equals(page.Tag, selected.Tag) ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnAction(object sender, RoutedEventArgs args) =>
        TaskFactory.RunAsync(() => RunButtonActionAsync((Button)sender)).FileAndForget("NetVsMcp/Management/Action");

    private async Task RunButtonActionAsync(Button button)
    {
        button.IsEnabled = false;
        try { await RunAsync(() => ExecuteActionAsync(button)); }
        finally { button.IsEnabled = true; }
    }

    private Task ExecuteActionAsync(Button button)
    {
        switch (button.Tag as string)
        {
            case "Refresh": return RefreshAsync();
            case "MakeMaster": return MakeMasterAsync();
            case "Save": return SaveAsync();
            case "Register": return RegisterClientAsync((RouterClientStatus)button.DataContext);
            case "OpenLogs":
                Process.Start(new ProcessStartInfo(snapshot?.CurrentLogsDirectory ?? BrokerOptions.DefaultLogsDirectory) { UseShellExecute = true });
                break;
            case "CopyMain": Clipboard.SetText(mainEndpoint.Text); break;
            case "CopyWeb": Clipboard.SetText(webEndpoint.Text); break;
            case "CopyConfiguration":
                if (snapshot is not null)
                    Clipboard.SetText((BrokerOptions.LocalDefault with { McpEndpoint = snapshot.Status.McpEndpoint }).McpRegistrationJson);
                break;
        }
        return Task.CompletedTask;
    }

    private async Task RegisterClientAsync(RouterClientStatus client) =>
        Apply(await RouterManagementClient.CallAsync((rpc, ct) => rpc.RegisterRouterClientAsync(client.Client.Id, ct)), false);

    private void OnBackupPreferenceChanged(object sender, RoutedEventArgs args) =>
        TaskFactory.RunAsync(SaveBackupPreferenceAsync).FileAndForget("NetVsMcp/Management/BackupPreference");

    private async Task SaveBackupPreferenceAsync()
    {
        backups.IsEnabled = false;
        try { await RunAsync(SaveClientPreferenceAsync); }
        finally
        {
            backups.IsChecked = snapshot?.Settings.BackupConfigBeforeRegistering;
            backups.IsEnabled = true;
        }
    }

    private async Task RunAsync(Func<Task> action)
    { try { await action(); } catch (Exception ex) { status.Text = "NetVsMcp: " + ex.Message; } }

    private async Task RefreshAsync()
    {
        await refresh.RefreshAsync(refreshSettings: true);
#if DEBUG
        try
        {
            if (snapshot is null) return;
            var result = await RouterManagementClient.CallAsync((rpc, ct) => rpc.GetRouterUsageAsync(new NetVsMcp.Contracts.Analytics.ToolUsageSummaryQuery(GroupBy: "tool"), ct));
            usage.ItemsSource = result.Rows;
        }
        catch (Exception ex) { Trace.TraceInformation("NetVsMcp statistics refresh deferred: {0}", ex.Message); }
#endif
    }

    private void Apply(RouterManagementSnapshot value, bool refreshSettings = true)
    {
        if (!refreshSettings && settingsSnapshot?.Settings == value.Settings) settingsSnapshot = value;
        snapshot = value;
        status.Text = $"{value.Status.McpEndpoint} · {value.Status.Sessions.Count} session(s) · {value.Status.Version}";
        if (value.ApplyingSettings) status.Text += " · Applying settings…";
        if (value.ConfigurationError is not null) status.Text += " · " + value.ConfigurationError;
        using var process = Process.GetCurrentProcess();
        var isMaster = value.RouterProcessId == process.Id;
        makeMaster.Content = isMaster ? "This instance is master" : "Make this instance master";
        makeMaster.IsEnabled = !isMaster && !value.ApplyingSettings && value.Status.Sessions.Any(s => s.Session.ProcessId == process.Id);
        sessions.ItemsSource = value.Status.Sessions.Select(s => new
        {
            Solution = s.Session.SolutionName ?? "No solution",
            Session = s.Session.SessionId, Path = s.Session.SolutionPath
        }).ToArray();
        if (refreshSettings)
        {
            settings.IsEnabled = true;
            settingsSnapshot = value;
            port.Text = (value.Settings.Port ?? BrokerOptions.DefaultPort).ToString();
            logs.Text = value.Settings.LogsDirectory ?? BrokerOptions.DefaultLogsDirectory;
            sessionDirectory.Text = value.Settings.SessionsDirectory ?? BrokerOptions.DefaultSessionsDirectory;
            logLevel.SelectedItem = value.Settings.MinimumLogLevel;
            analytics.IsChecked = value.Settings.UsageAnalyticsEnabled;
            retention.Text = value.Settings.UsageAnalyticsRetentionDays?.ToString() ?? "";
        }
        portHint.Text = $"Currently listening on port {new Uri(value.Status.McpEndpoint).Port}. Clear to use the default ({BrokerOptions.DefaultPort}). Update your client URLs when changing ports.";
        logsHint.Text = $"Default: {BrokerOptions.DefaultLogsDirectory}\nActive: {value.CurrentLogsDirectory ?? BrokerOptions.DefaultLogsDirectory}\nClear the field to restore the default.";
        sessionsHint.Text = $"Default: {BrokerOptions.DefaultSessionsDirectory}\nActive: {value.CurrentSessionsDirectory ?? BrokerOptions.DefaultSessionsDirectory}\nClear the field to restore the default.";
        if (backups.IsEnabled) backups.IsChecked = value.Settings.BackupConfigBeforeRegistering;
        clients.ItemsSource = value.Clients.Where(client => client.Detected || client.Registered).ToArray();
        noClients.Visibility = clients.Items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        var options = BrokerOptions.LocalDefault with { McpEndpoint = value.Status.McpEndpoint };
        mainEndpoint.Text = options.McpEndpoint;
        webEndpoint.Text = options.McpWebAutomationEndpoint;
    }

    private async Task SaveAsync()
    {
        if (settingsSnapshot is null) return;
        var baseline = settingsSnapshot;
        int? ParseOptional(string value) => string.IsNullOrWhiteSpace(value) ? null : int.Parse(value);
        var selectedPort = ParseOptional(port.Text);
        // Display the default without turning an unchanged default into a shared port override.
        if (baseline.Settings.Port is null && selectedPort == BrokerOptions.DefaultPort) selectedPort = null;
        string? DirectoryOverride(string text, string defaultPath, string? previous) =>
            string.IsNullOrWhiteSpace(text) || previous is null && string.Equals(text.Trim(), defaultPath, StringComparison.OrdinalIgnoreCase) ? null : text.Trim();
        var updated = baseline.Settings with
        {
            Port = selectedPort, LogsDirectory = DirectoryOverride(logs.Text, BrokerOptions.DefaultLogsDirectory, baseline.Settings.LogsDirectory),
            SessionsDirectory = DirectoryOverride(sessionDirectory.Text, BrokerOptions.DefaultSessionsDirectory, baseline.Settings.SessionsDirectory),
            MinimumLogLevel = logLevel.SelectedItem is NetVsMcp.Contracts.Logging.BrokerLogLevel level ? level : baseline.Settings.MinimumLogLevel,
            UsageAnalyticsEnabled = analytics.IsChecked == true, UsageAnalyticsRetentionDays = ParseOptional(retention.Text)
        };
        Apply(await RouterManagementClient.CallAsync((rpc, ct) => rpc.UpdateRouterSettingsAsync(baseline.Generation, baseline.Revision, updated, ct)));
        status.Text += " · Settings saved";
    }

    private async Task SaveClientPreferenceAsync()
    {
        if (snapshot is null) return;
        var current = snapshot;
        var updated = current.Settings with { BackupConfigBeforeRegistering = backups.IsChecked == true };
        snapshot = await RouterManagementClient.CallAsync((rpc, ct) => rpc.UpdateRouterSettingsAsync(
            current.Generation, current.Revision, updated, ct));
        if (settingsSnapshot?.Generation == current.Generation && settingsSnapshot.Revision == current.Revision)
            settingsSnapshot = snapshot;
        status.Text = $"{snapshot.Status.McpEndpoint} · Client preference saved";
    }

    private async Task MakeMasterAsync()
    {
        var sessionId = SessionIdentity.CurrentProcessSessionId();
        var accepted = await RouterManagementClient.CallAsync((rpc, ct) => rpc.RequestRouterHandoffAsync(sessionId, ct));
        if (!accepted) throw new InvalidOperationException("The current router could not transfer ownership. Update all participating extensions.");
        status.Text = "Transferring router ownership to this VS instance…";
    }
}
