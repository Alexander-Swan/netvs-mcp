using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Threading;
using NetVsMcp.Broker.Services;
using NetVsMcp.Contracts;
using NetVsMcp.Vsix.Routing;
using NetVsMcp.Vsix.Sessions;
using NetVsMcp.Vsix.UI.Notifications;
using NetVsMcp.Contracts.Sessions;

namespace NetVsMcp.Vsix.UI.StatusBar;

// VS exposes status text through IVsStatusbar but no public clickable-item API.
// Keep shell-template access isolated; Tools > NetVsMcp remains available if it changes.
internal sealed class RouterStatusBar : IDisposable
{
    private readonly JoinableTaskFactory taskFactory;
    private readonly Button button;
    private readonly TextBlock label;
    private readonly DispatcherTimer timer;
    private readonly ExtensionRouterHost host;
    private readonly RouterConnectionNotification notification;
    private readonly MenuItem makeMaster;
    private readonly Func<Task>? connectionAvailable;
    private DockPanel? panel;
    private bool refreshing;
    private bool transferring;

    public RouterStatusBar(ExtensionRouterHost host, RouterConnectionNotification notification, Action open, Action settings, JoinableTaskFactory taskFactory,
        Func<Task>? connectionAvailable = null)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        this.taskFactory = taskFactory;
        this.host = host;
        this.notification = notification;
        this.connectionAvailable = connectionAvailable;
        var content = new StackPanel { Orientation = Orientation.Horizontal };
        content.Children.Add(CreateIcon());
        label = new TextBlock { Text = " …", VerticalAlignment = VerticalAlignment.Center };
        content.Children.Add(label);
        button = new Button { Content = content, Padding = new Thickness(6, 0, 6, 0), BorderThickness = new Thickness(0),
            Background = Brushes.Transparent, ToolTip = "NetVsMcp is connecting…" };
        button.SetResourceReference(Control.ForegroundProperty, Microsoft.VisualStudio.PlatformUI.EnvironmentColors.StatusBarTextBrushKey);
        AutomationProperties.SetName(button, "NetVsMcp connection status and settings");
        makeMaster = new MenuItem { Header = "Make this instance master", IsEnabled = false };
        makeMaster.Click += OnMakeMaster;
        var menu = CreateMenu(open, settings);
        button.ContextMenu = menu;
        button.Click += (_, _) => menu.IsOpen = true;
        timer = new DispatcherTimer(TimeSpan.FromSeconds(3), DispatcherPriority.Background, OnTick, button.Dispatcher);
        timer.Start();
        Attach();
    }

    private static FrameworkElement CreateIcon()
    {
        // Preserve the existing two-node mark, outlined in the shell foreground.
        var connector = Geometry.Parse("M 3.9,10.9 L 10.9,3.9 L 12.1,5.1 L 5.1,12.1 Z");
        var nodes = Geometry.Combine(
            new EllipseGeometry(new Point(4.5, 11.5), 2.25, 2.25),
            new EllipseGeometry(new Point(11.5, 4.5), 2.25, 2.25),
            GeometryCombineMode.Union, null);
        var drawing = Geometry.Combine(nodes, connector, GeometryCombineMode.Union, null);
        drawing.Freeze();
        var icon = new System.Windows.Shapes.Path
        {
            Data = drawing, Width = 16, Height = 16, StrokeThickness = 1,
            StrokeLineJoin = PenLineJoin.Round, IsHitTestVisible = false,
            VerticalAlignment = VerticalAlignment.Center
        };
        icon.SetBinding(System.Windows.Shapes.Shape.StrokeProperty, new Binding(nameof(Control.Foreground))
        {
            RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(Button), 1)
        });
        return icon;
    }

    private ContextMenu CreateMenu(Action open, Action settings)
    {
        var menu = new ContextMenu { PlacementTarget = button, Placement = PlacementMode.Top };
        menu.SetResourceReference(FrameworkElement.StyleProperty, Microsoft.VisualStudio.Shell.VsResourceKeys.ContextMenuStyleKey);
        var sessions = new MenuItem { Header = "Open NetVsMcp…" };
        sessions.Click += (_, _) => open();
        var preferences = new MenuItem { Header = "Settings…" };
        preferences.Click += (_, _) => settings();
        menu.Items.Add(sessions);
        menu.Items.Add(preferences);
        menu.Items.Add(new Separator());
        menu.Items.Add(makeMaster);
        return menu;
    }

    private void OnMakeMaster(object sender, RoutedEventArgs args) =>
        taskFactory.RunAsync(MakeMasterAsync).FileAndForget("NetVsMcp/StatusBar/Handoff");

    private async Task MakeMasterAsync()
    {
        transferring = true;
        makeMaster.IsEnabled = false;
        try
        {
            var accepted = await RouterManagementClient.CallAsync((rpc, ct) =>
                rpc.RequestRouterHandoffAsync(SessionIdentity.CurrentProcessSessionId(), ct));
            button.ToolTip = accepted
                ? "Transferring router ownership to this VS instance…"
                : "Router ownership could not be transferred. Try again after reconnecting.";
        }
        catch (Exception ex)
        {
            button.ToolTip = "Router ownership could not be transferred: " + ex.Message;
        }
        finally
        {
            transferring = false;
            await RefreshAsync();
        }
    }

    private void Attach()
    {
        if (panel is not null && panel.Children.Contains(button)) return;
        panel = Find(Application.Current?.MainWindow, "StatusBarPanel") as DockPanel;
        if (panel is null)
        {
            var grip = Find(Application.Current?.MainWindow, "ResizeGripControl");
            if (grip is not null) panel = VisualTreeHelper.GetParent(grip) as DockPanel;
        }
        if (panel is null) return;
        DockPanel.SetDock(button, Dock.Right);
        panel.Children.Insert(0, button);
    }

    private void OnTick(object? sender, EventArgs args) =>
        taskFactory.RunAsync(RefreshAsync).FileAndForget("NetVsMcp/StatusBar/Refresh");

    private async Task RefreshAsync()
    {
        if (refreshing) return;
        refreshing = true;
        try
        {
            Attach();
            var snapshot = await RouterManagementClient.CallAsync((rpc, ct) => rpc.GetRouterStatusAsync(ct));
            if (connectionAvailable is not null) await connectionAvailable();
            ShowStatus(snapshot);
        }
        catch (Exception ex)
        {
            makeMaster.IsEnabled = false;
            label.Text = FormatLabel(host.IsRouter, "…");
            button.ToolTip = "NetVsMcp reconnecting\n" + (host.LastError ?? ex.Message) + "\nClick for connection settings.";
            button.Opacity = 0.6;
        }
        finally { refreshing = false; }
    }

    private void ShowStatus(BrokerStatus snapshot)
    {
        var isRouter = host.IsRouter;
        var connectedSessions = snapshot.Sessions.Where(session => session.Health == SessionHealth.Connected).ToArray();
        var currentSessionId = SessionIdentity.CurrentProcessSessionId();
        makeMaster.Header = isRouter ? "This instance is master" : "Make this instance master";
        makeMaster.IsEnabled = !isRouter && !transferring &&
            connectedSessions.Any(session => session.Session.SessionId == currentSessionId);
        label.Text = FormatLabel(isRouter, connectedSessions.Length.ToString());
        var role = isRouter ? "This instance hosts the router" : "Connected through another VS instance";
        button.ToolTip = $"NetVsMcp ready · {snapshot.Sessions.Count} session(s)\n{snapshot.McpEndpoint}\n{role}\nClick for settings and router actions.";
        if (notification.Issue == BrokerConnectivityIssue.UpdateRequired)
        {
            button.ToolTip = "NetVsMcp version mismatch. Update the extension in all VS instances and reconnect.";
        }
        button.Opacity = 1;
    }

    private static string FormatLabel(bool isRouter, string count) => $" {(isRouter ? "R" : "")}{count}";

    private static FrameworkElement? Find(DependencyObject? root, string name)
    {
        if (root is null) return null;
        if (!root.Dispatcher.CheckAccess()) return null;
        if (root is FrameworkElement element && element.Name == name) return element;
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var match = Find(VisualTreeHelper.GetChild(root, i), name);
            if (match is not null) return match;
        }
        return null;
    }

    public void Dispose()
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        timer.Stop();
        if (button.ContextMenu is not null) button.ContextMenu.IsOpen = false;
        panel?.Children.Remove(button);
    }
}
