using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using Microsoft.VisualStudio.PlatformUI;
using Microsoft.VisualStudio.Shell;
using NetVsMcp.Broker.Services;

namespace NetVsMcp.Vsix;

[Guid("2ae306c0-1b18-4c54-98ef-7e5771531d68")]
public sealed class RouterToolWindow : ToolWindowPane
{
    public RouterToolWindow() : base(null) { Caption = "NetVsMcp"; Content = new RouterManagementControl(); }
    internal void ShowClients() => ((RouterManagementControl)Content).ShowClients();
    internal void ShowSettings() => ((RouterManagementControl)Content).ShowSettings();
}

internal sealed class RouterManagementControl : UserControl
{
    private readonly TextBlock status = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0), Opacity = 0.8 };
    private readonly DataGrid sessions = new();
    private readonly StackPanel settings = new() { MaxWidth = 720, HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly StackPanel clients = new() { MaxWidth = 720, HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly DataGrid usage = new();
    private readonly TextBox port = new();
    private readonly TextBlock portHint = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8) };
    private readonly TextBox retention = new();
    private readonly TextBox logs = new();
    private readonly TextBox sessionDirectory = new();
    private readonly TextBlock logsHint = Hint();
    private readonly TextBlock sessionsHint = Hint();
    private readonly ComboBox logLevel = new() { ItemsSource = Enum.GetValues(typeof(NetVsMcp.Contracts.BrokerLogLevel)) };
    private readonly CheckBox analytics = new() { Content = "Collect usage statistics" };
    private readonly CheckBox backups = new() { Content = "Back up client configuration before registration" };
    private readonly Button makeMaster;
    private RouterManagementSnapshot? snapshot;
    private RouterManagementSnapshot? settingsSnapshot;
    private readonly RouterPanelRefresh refresh;
    private readonly DispatcherTimer refreshTimer;
    private Action? showClients;
    private Action? showSettings;

    public RouterManagementControl()
    {
        refresh = new RouterPanelRefresh(
            () => RouterManagementClient.CallAsync((rpc, ct) => rpc.GetRouterManagementAsync(ct)),
            Apply, ex =>
            {
                Trace.TraceInformation("NetVsMcp panel reconnecting: {0}", ex.Message);
                status.Text = "Waiting for the NetVsMcp router… Reconnecting automatically.";
            });
        refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        refreshTimer.Tick += async (_, _) => await refresh.RefreshAsync();
        SetResourceReference(BackgroundProperty, Microsoft.VisualStudio.PlatformUI.EnvironmentColors.ToolWindowBackgroundBrushKey);
        SetResourceReference(ForegroundProperty, Microsoft.VisualStudio.PlatformUI.EnvironmentColors.ToolWindowTextBrushKey);
        Resources.MergedDictionaries.Add((ResourceDictionary)FindResource(VsResourceKeys.ThemedDialogDefaultStylesKey));
        port.SetResourceReference(StyleProperty, VsResourceKeys.ThemedDialogTextBoxStyleKey);
        retention.SetResourceReference(StyleProperty, VsResourceKeys.ThemedDialogTextBoxStyleKey);
        logs.SetResourceReference(StyleProperty, VsResourceKeys.ThemedDialogTextBoxStyleKey);
        sessionDirectory.SetResourceReference(StyleProperty, VsResourceKeys.ThemedDialogTextBoxStyleKey);
        logLevel.SetResourceReference(StyleProperty, VsResourceKeys.ThemedDialogComboBoxStyleKey);
        analytics.SetResourceReference(StyleProperty, VsResourceKeys.ThemedDialogCheckBoxStyleKey);
        backups.SetResourceReference(StyleProperty, VsResourceKeys.ThemedDialogCheckBoxStyleKey);
        analytics.Margin = new Thickness(0, 0, 0, 16);
        backups.Content = new TextBlock { Text = "Back up client configuration before registration", TextWrapping = TextWrapping.Wrap };
        backups.Click += async (_, _) =>
        {
            backups.IsEnabled = false;
            try { await RunAsync(SaveClientPreferenceAsync); }
            finally { backups.IsChecked = snapshot?.Settings.BackupConfigBeforeRegistering; backups.IsEnabled = true; }
        };
        ConfigureTable(sessions, ("Solution", "Solution", 180),
            ("Session", "Session", 120), ("Path", "Path", 400));
        ConfigureTable(usage, ("Tool", "ToolName", 220), ("Calls", "CallCount", 80),
            ("Succeeded", "SuccessCount", 90), ("Failed", "FailureCount", 80),
            ("Average duration (ms)", "AverageDurationMs", 150), ("Estimated tokens", "EstimatedTotalTokensTotal", 130));
        var root = new DockPanel { Margin = new Thickness(20) };
        var header = new DockPanel { Margin = new Thickness(0, 0, 0, 20) };
        var actions = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        AddButton(actions, "Refresh", RefreshAsync);
        makeMaster = AddButton(actions, "Make this instance master", MakeMasterAsync);
        DockPanel.SetDock(actions, Dock.Right); header.Children.Add(actions);
        var identity = new StackPanel();
        identity.Children.Add(new TextBlock { Text = "NetVsMcp", FontSize = 20, FontWeight = FontWeights.SemiBold });
        identity.Children.Add(status);
        header.Children.Add(identity);
        DockPanel.SetDock(header, Dock.Top); root.Children.Add(header);
        var sessionActions = new WrapPanel();
        AddButton(sessionActions, "Copy endpoint", () => { if (snapshot is not null) Clipboard.SetText(snapshot.Status.McpEndpoint); return Task.CompletedTask; });
        var settingsPage = Page("Settings", "Changes apply immediately. Port and directory changes briefly reconnect the router; Visual Studio stays open.", Scroller(settings));
        var saveActions = new WrapPanel { Margin = new Thickness(0, 16, 0, 0) };
        AddButton(saveActions, "Save settings", SaveAsync);
        DockPanel.SetDock(saveActions, Dock.Bottom); settingsPage.Children.Insert(settingsPage.Children.Count - 1, saveActions);
        var clientBody = new DockPanel();
        var preferences = new StackPanel { Margin = new Thickness(0, 0, 0, 24) };
        preferences.Children.Add(backups);
        preferences.Children.Add(Hint("This preference is saved immediately."));
        DockPanel.SetDock(preferences, Dock.Top); clientBody.Children.Add(preferences);
        clientBody.Children.Add(Scroller(clients));
        var pages = new (string Name, FrameworkElement Content)[]
        {
            ("Sessions", Page("Sessions", "Visual Studio instances available for automation.", sessions, sessionActions)),
            ("Settings", settingsPage),
            ("Clients", Page("Clients", "Register NetVsMcp with a detected MCP client. Existing registrations are shown below.", clientBody)),
#if DEBUG
            ("Statistics", Page("Statistics", "Local aggregate usage. Select a column header to sort.", usage))
#endif
        };
        var navigation = new WrapPanel { Margin = new Thickness(0, 0, 0, 20) };
        var content = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch };
        var navigationButtons = new System.Collections.Generic.List<ToggleButton>();
        foreach (var page in pages)
        {
            var button = new ToggleButton { Content = page.Name, Padding = new Thickness(16, 8, 16, 8), Margin = new Thickness(0, 0, 8, 4), MinHeight = 32 };
            button.SetResourceReference(StyleProperty, VsResourceKeys.ThemedDialogToggleButtonStyleKey);
            button.Click += (_, _) =>
            {
                foreach (var item in navigationButtons) item.IsChecked = item == button;
                content.Content = page.Content;
            };
            navigationButtons.Add(button); navigation.Children.Add(button);
            if (page.Name == "Clients") showClients = () =>
            {
                foreach (var item in navigationButtons) item.IsChecked = item == button;
                content.Content = page.Content;
            };
            if (page.Name == "Settings") showSettings = () =>
            {
                foreach (var item in navigationButtons) item.IsChecked = item == button;
                content.Content = page.Content;
            };
        }
        navigationButtons[0].IsChecked = true; content.Content = pages[0].Content;
        DockPanel.SetDock(navigation, Dock.Top); root.Children.Add(navigation);
        root.Children.Add(content);
        AddSection("Connection");
        AddField($"HTTP port (default: {BrokerOptions.DefaultPort})", port);
        settings.Children.Add(portHint);
        AddField("Session manifest directory", sessionDirectory);
        settings.Children.Add(sessionsHint);
        AddSection("Logging");
        AddField("Log directory", logs);
        settings.Children.Add(logsHint);
        var logActions = new WrapPanel { Margin = new Thickness(0, 0, 0, 12) };
        AddButton(logActions, "Open active log directory", () =>
        {
            Process.Start(new ProcessStartInfo(snapshot?.CurrentLogsDirectory ?? BrokerOptions.DefaultLogsDirectory) { UseShellExecute = true });
            return Task.CompletedTask;
        });
        settings.Children.Add(logActions);
        AddField("Minimum log level", logLevel);
        AddSection("Usage statistics");
        settings.Children.Add(analytics);
        AddField("Retention in days", retention);
        settings.Children.Add(Hint("Leave blank to keep all usage history."));
        settings.IsEnabled = false;
        Content = root;
        Loaded += async (_, _) => { refreshTimer.Start(); await RefreshAsync(); };
        Unloaded += (_, _) => refreshTimer.Stop();
    }

    internal void ShowClients() => showClients?.Invoke();
    internal void ShowSettings() => showSettings?.Invoke();

    private static TextBlock Hint(string text = "") => new() { Text = text, TextWrapping = TextWrapping.Wrap, Opacity = 0.75, Margin = new Thickness(0, 6, 0, 16) };

    private static ScrollViewer Scroller(FrameworkElement content) => new()
    {
        Content = content, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Padding = new Thickness(0, 0, 12, 0)
    };

    private static DockPanel Page(string title, string description, FrameworkElement body, Panel? actions = null)
    {
        var page = new DockPanel();
        var heading = new DockPanel { Margin = new Thickness(0, 0, 0, 16) };
        if (actions is not null) { DockPanel.SetDock(actions, Dock.Right); heading.Children.Add(actions); }
        var text = new StackPanel();
        text.Children.Add(new TextBlock { Text = title, FontSize = 16, FontWeight = FontWeights.SemiBold });
        text.Children.Add(Hint(description));
        heading.Children.Add(text);
        DockPanel.SetDock(heading, Dock.Top); page.Children.Add(heading);
        page.Children.Add(body);
        return page;
    }

    private void AddSection(string title) => settings.Children.Add(new TextBlock
    {
        Text = title, FontSize = 14, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, settings.Children.Count == 0 ? 0 : 16, 0, 12)
    });

    private static void ConfigureTable(DataGrid table, params (string Header, string Path, double Width)[] columns)
    {
        table.IsReadOnly = true;
        table.AutoGenerateColumns = false;
        table.CanUserAddRows = false;
        table.CanUserDeleteRows = false;
        table.HeadersVisibility = DataGridHeadersVisibility.Column;
        table.GridLinesVisibility = DataGridGridLinesVisibility.None;
        table.SelectionMode = DataGridSelectionMode.Single;
        table.SelectionUnit = DataGridSelectionUnit.FullRow;
        table.MinRowHeight = 34;
        table.ColumnHeaderHeight = 38;
        table.SetResourceReference(BackgroundProperty, EnvironmentColors.ToolWindowBackgroundBrushKey);
        table.SetResourceReference(ForegroundProperty, EnvironmentColors.ToolWindowTextBrushKey);
        table.SetResourceReference(BorderBrushProperty, EnvironmentColors.ToolWindowBackgroundBrushKey);
        Style ThemeStyle(Type type)
        {
            var style = new Style(type);
            style.Setters.Add(new Setter(BackgroundProperty, new DynamicResourceExtension(EnvironmentColors.ToolWindowBackgroundBrushKey)));
            style.Setters.Add(new Setter(ForegroundProperty, new DynamicResourceExtension(EnvironmentColors.ToolWindowTextBrushKey)));
            return style;
        }
        var headerStyle = ThemeStyle(typeof(DataGridColumnHeader));
        headerStyle.Setters.Add(new Setter(PaddingProperty, new Thickness(8, 6, 8, 6)));
        headerStyle.Setters.Add(new Setter(FontWeightProperty, FontWeights.SemiBold));
        table.ColumnHeaderStyle = headerStyle;
        table.RowStyle = ThemeStyle(typeof(DataGridRow));
        var cellStyle = ThemeStyle(typeof(DataGridCell));
        cellStyle.Setters.Add(new Setter(BorderThicknessProperty, new Thickness(0)));
        cellStyle.Setters.Add(new Setter(PaddingProperty, new Thickness(8, 4, 8, 4)));
        var selected = new Trigger { Property = DataGridCell.IsSelectedProperty, Value = true };
        selected.Setters.Add(new Setter(BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey)));
        selected.Setters.Add(new Setter(ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey)));
        cellStyle.Triggers.Add(selected);
        table.CellStyle = cellStyle;
        foreach (var column in columns)
            table.Columns.Add(new DataGridTextColumn { Header = column.Header, Binding = new Binding(column.Path), Width = column.Width });
        ScrollViewer.SetHorizontalScrollBarVisibility(table, ScrollBarVisibility.Auto);
        ScrollViewer.SetVerticalScrollBarVisibility(table, ScrollBarVisibility.Auto);
    }

    private void AddField(string label, Control box)
    {
        settings.Children.Add(new TextBlock { Text = label, Margin = new Thickness(0, 0, 0, 6) });
        box.MinHeight = 28; box.Margin = new Thickness(0, 0, 0, 12);
        box.VerticalContentAlignment = VerticalAlignment.Center;
        box.Padding = new Thickness(8, 4, 8, 4);
        settings.Children.Add(box);
    }

    private Button AddButton(Panel panel, string label, Func<Task> action)
    {
        var button = new Button { Content = label, Margin = new Thickness(0, 0, 8, 0), Padding = new Thickness(12, 6, 12, 6), MinHeight = 28, HorizontalAlignment = HorizontalAlignment.Left };
        button.SetResourceReference(StyleProperty, VsResourceKeys.ThemedDialogButtonStyleKey);
        button.Click += async (_, _) => { button.IsEnabled = false; try { await RunAsync(action); } finally { button.IsEnabled = true; } };
        panel.Children.Add(button);
        return button;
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
            var result = await RouterManagementClient.CallAsync((rpc, ct) => rpc.GetRouterUsageAsync(new NetVsMcp.Contracts.ToolUsageSummaryQuery(GroupBy: "tool"), ct));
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
        clients.Children.Clear();
        foreach (var client in value.Clients.Where(client => client.Detected || client.Registered))
        {
            var row = new Grid { Margin = new Thickness(0, 0, 0, 16), MinHeight = 48 };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var details = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 0) };
            details.Children.Add(new TextBlock
            {
                Text = client.Client.DisplayName, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap
            });
            details.Children.Add(new TextBlock
            {
                Text = client.Registered ? "Registered" : "Ready to register", Opacity = 0.75, Margin = new Thickness(0, 4, 0, 0)
            });
            row.Children.Add(details);
            if (!client.Registered)
            {
                var actions = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                Grid.SetColumn(actions, 1);
                AddButton(actions, "Register", async () =>
                    Apply(await RouterManagementClient.CallAsync((rpc, ct) => rpc.RegisterRouterClientAsync(client.Client.Id, ct)), false));
                row.Children.Add(actions);
            }
            clients.Children.Add(row);
        }
        if (clients.Children.Count == 0)
            clients.Children.Add(new TextBlock { Text = "No supported MCP clients detected.", Margin = new Thickness(0, 8, 0, 0) });
        clients.Children.Add(new TextBlock
        {
            Text = "Manual registration", FontSize = 14, FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 24, 0, 8)
        });
        clients.Children.Add(Hint("For other clients, add either endpoint using Streamable HTTP. Copy configuration includes both servers in mcpServers JSON."));
        var options = BrokerOptions.LocalDefault with { McpEndpoint = value.Status.McpEndpoint };
        AddManualEndpoint("Visual Studio tools", options.McpEndpoint);
        AddManualEndpoint("Web automation tools", options.McpWebAutomationEndpoint);
        var manualActions = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        AddButton(manualActions, "Copy configuration", () => { Clipboard.SetText(options.McpRegistrationJson); return Task.CompletedTask; });
        clients.Children.Add(manualActions);
    }

    private void AddManualEndpoint(string label, string endpoint)
    {
        clients.Children.Add(new TextBlock { Text = label, Margin = new Thickness(0, 0, 0, 6) });
        var row = new DockPanel { Margin = new Thickness(0, 0, 0, 16) };
        var actions = new WrapPanel { Margin = new Thickness(12, 0, 0, 0) };
        AddButton(actions, "Copy URL", () => { Clipboard.SetText(endpoint); return Task.CompletedTask; });
        DockPanel.SetDock(actions, Dock.Right); row.Children.Add(actions);
        var address = new TextBox
        {
            Text = endpoint, IsReadOnly = true, MinHeight = 28,
            VerticalContentAlignment = VerticalAlignment.Center, Padding = new Thickness(8, 4, 8, 4)
        };
        address.SetResourceReference(StyleProperty, VsResourceKeys.ThemedDialogTextBoxStyleKey);
        row.Children.Add(address);
        clients.Children.Add(row);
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
            MinimumLogLevel = logLevel.SelectedItem is NetVsMcp.Contracts.BrokerLogLevel level ? level : baseline.Settings.MinimumLogLevel,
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
