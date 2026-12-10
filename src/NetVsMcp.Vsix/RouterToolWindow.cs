using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.VisualStudio.Shell;
using NetVsMcp.Broker.Services;

namespace NetVsMcp.Vsix;

[Guid("2ae306c0-1b18-4c54-98ef-7e5771531d68")]
public sealed class RouterToolWindow : ToolWindowPane
{
    public RouterToolWindow() : base(null) { Caption = "NetVsMcp"; Content = new RouterManagementControl(); }
}

internal sealed class RouterManagementControl : UserControl
{
    private readonly TextBlock status = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(8) };
    private readonly TextBlock sessions = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(8) };
    private readonly StackPanel settings = new() { Margin = new Thickness(8) };
    private readonly StackPanel clients = new() { Margin = new Thickness(8) };
    private readonly DataGrid usage = new() { IsReadOnly = true, AutoGenerateColumns = true };
    private readonly TextBox port = new();
    private readonly TextBox retention = new();
    private readonly TextBox logs = new();
    private readonly TextBox sessionDirectory = new();
    private readonly ComboBox logLevel = new() { ItemsSource = Enum.GetValues(typeof(NetVsMcp.Contracts.BrokerLogLevel)) };
    private readonly CheckBox analytics = new() { Content = "Collect usage statistics" };
    private readonly CheckBox backups = new() { Content = "Back up client configuration before registration" };
    private RouterManagementSnapshot? snapshot;

    public RouterManagementControl()
    {
        SetResourceReference(BackgroundProperty, Microsoft.VisualStudio.PlatformUI.EnvironmentColors.ToolWindowBackgroundBrushKey);
        SetResourceReference(ForegroundProperty, Microsoft.VisualStudio.PlatformUI.EnvironmentColors.ToolWindowTextBrushKey);
        var root = new DockPanel();
        var actions = new StackPanel { Orientation = Orientation.Horizontal };
        AddButton(actions, "Refresh", RefreshAsync);
        AddButton(actions, "Copy endpoint", () => { if (snapshot is not null) Clipboard.SetText(snapshot.Status.McpEndpoint); return Task.CompletedTask; });
        AddButton(actions, "Open logs", () =>
        {
            Process.Start(new ProcessStartInfo(snapshot?.Settings.LogsDirectory ?? BrokerOptions.DefaultLogsDirectory) { UseShellExecute = true });
            return Task.CompletedTask;
        });
        DockPanel.SetDock(actions, Dock.Top); root.Children.Add(actions);
        DockPanel.SetDock(status, Dock.Top); root.Children.Add(status);
        var tabs = new TabControl();
        tabs.Items.Add(new TabItem { Header = "Sessions", Content = new ScrollViewer { Content = sessions } });
        tabs.Items.Add(new TabItem { Header = "Settings", Content = new ScrollViewer { Content = settings } });
        tabs.Items.Add(new TabItem { Header = "Clients", Content = new ScrollViewer { Content = clients } });
        tabs.Items.Add(new TabItem { Header = "Statistics", Content = usage });
        root.Children.Add(tabs);
        AddField("HTTP port (blank uses the channel default)", port);
        AddField("Log directory (blank uses the default)", logs);
        AddField("Session manifest directory (blank uses the default)", sessionDirectory);
        settings.Children.Add(new TextBlock { Text = "Minimum log level", Margin = new Thickness(0, 8, 0, 2) });
        settings.Children.Add(logLevel);
        settings.Children.Add(analytics);
        AddField("Statistics retention in days (blank keeps all)", retention);
        settings.Children.Add(backups);
        settings.Children.Add(new TextBlock { Text = "Port and directory changes apply after all VS instances using this channel restart.", TextWrapping = TextWrapping.Wrap });
        AddButton(settings, "Save settings", SaveAsync);
        Content = root;
        Loaded += async (_, _) => await RunAsync(RefreshAsync);
    }

    private void AddField(string label, TextBox box)
    { settings.Children.Add(new TextBlock { Text = label, Margin = new Thickness(0, 8, 0, 2) }); settings.Children.Add(box); }

    private void AddButton(Panel panel, string label, Func<Task> action)
    {
        var button = new Button { Content = label, Margin = new Thickness(4), Padding = new Thickness(8, 3, 8, 3), HorizontalAlignment = HorizontalAlignment.Left };
        button.Click += async (_, _) => { button.IsEnabled = false; try { await RunAsync(action); } finally { button.IsEnabled = true; } };
        panel.Children.Add(button);
    }

    private async Task RunAsync(Func<Task> action)
    { try { await action(); } catch (Exception ex) { status.Text = "NetVsMcp: " + ex.Message; } }

    private async Task RefreshAsync()
    {
        status.Text = "Connecting to NetVsMcp…";
        Apply(await RouterManagementClient.CallAsync((rpc, ct) => rpc.GetRouterManagementAsync(ct)));
        var result = await RouterManagementClient.CallAsync((rpc, ct) => rpc.GetRouterUsageAsync(new NetVsMcp.Contracts.ToolUsageSummaryQuery(GroupBy: "tool"), ct));
        usage.ItemsSource = result.Rows;
    }

    private void Apply(RouterManagementSnapshot value)
    {
        snapshot = value;
        status.Text = $"{value.Status.McpEndpoint} · {value.Status.Sessions.Count} session(s) · {value.Status.Version}";
        sessions.Text = string.Join("\n\n", value.Status.Sessions.Select(s => $"{s.Session.SolutionName ?? "No solution"} · {s.Health}\n{s.Session.SolutionPath}\nSession: {s.Session.SessionId} · Process: {s.Session.ProcessId}"));
        port.Text = value.Settings.Port?.ToString() ?? "";
        logs.Text = value.Settings.LogsDirectory ?? "";
        sessionDirectory.Text = value.Settings.SessionsDirectory ?? "";
        logLevel.SelectedItem = value.Settings.MinimumLogLevel;
        analytics.IsChecked = value.Settings.UsageAnalyticsEnabled;
        retention.Text = value.Settings.UsageAnalyticsRetentionDays?.ToString() ?? "";
        backups.IsChecked = value.Settings.BackupConfigBeforeRegistering;
        clients.Children.Clear();
        foreach (var client in value.Clients)
        {
            clients.Children.Add(new TextBlock { Text = $"{client.Client.DisplayName} · {(client.Registered ? "registered" : client.Detected ? "detected" : "not detected")}" });
            AddButton(clients, "Register " + client.Client.DisplayName, async () =>
                Apply(await RouterManagementClient.CallAsync((rpc, ct) => rpc.RegisterRouterClientAsync(client.Client.Id, ct))));
        }
    }

    private async Task SaveAsync()
    {
        if (snapshot is null) return;
        int? ParseOptional(string value) => string.IsNullOrWhiteSpace(value) ? null : int.Parse(value);
        var updated = snapshot.Settings with
        {
            Port = ParseOptional(port.Text), LogsDirectory = string.IsNullOrWhiteSpace(logs.Text) ? null : logs.Text,
            SessionsDirectory = string.IsNullOrWhiteSpace(sessionDirectory.Text) ? null : sessionDirectory.Text,
            MinimumLogLevel = logLevel.SelectedItem is NetVsMcp.Contracts.BrokerLogLevel level ? level : snapshot.Settings.MinimumLogLevel,
            UsageAnalyticsEnabled = analytics.IsChecked == true, UsageAnalyticsRetentionDays = ParseOptional(retention.Text),
            BackupConfigBeforeRegistering = backups.IsChecked == true
        };
        Apply(await RouterManagementClient.CallAsync((rpc, ct) => rpc.UpdateRouterSettingsAsync(snapshot.Generation, snapshot.Revision, updated, ct)));
        status.Text += " · Settings saved";
    }
}
