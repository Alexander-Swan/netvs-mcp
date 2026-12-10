using System;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.VisualStudio.Shell;
using NetVsMcp.Broker.Services;

namespace NetVsMcp.Vsix;

// VS exposes status text through IVsStatusbar but no public clickable-item API.
// Keep shell-template access isolated; Tools > NetVsMcp remains available if it changes.
internal sealed class RouterStatusBar : IDisposable
{
    private readonly Button button;
    private readonly DispatcherTimer timer;
    private readonly ExtensionRouterHost host;
    private readonly RouterConnectionNotification notification;
    private DockPanel? panel;
    private bool refreshing;

    public RouterStatusBar(ExtensionRouterHost host, RouterConnectionNotification notification, Action open)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        this.host = host;
        this.notification = notification;
        var content = new StackPanel { Orientation = Orientation.Horizontal };
        var iconPath = Path.Combine(Path.GetDirectoryName(typeof(RouterStatusBar).Assembly.Location)!, "Assets", "broker.ico");
        if (File.Exists(iconPath)) content.Children.Add(new Image { Source = BitmapFrame.Create(new Uri(iconPath)), Width = 16, Height = 16 });
        content.Children.Add(new TextBlock { Text = " NetVsMcp", VerticalAlignment = VerticalAlignment.Center });
        button = new Button { Content = content, Padding = new Thickness(6, 0, 6, 0), BorderThickness = new Thickness(0),
            Background = Brushes.Transparent, ToolTip = "NetVsMcp is connecting…" };
        button.SetResourceReference(Control.ForegroundProperty, Microsoft.VisualStudio.PlatformUI.EnvironmentColors.StatusBarTextBrushKey);
        AutomationProperties.SetName(button, "NetVsMcp connection status and settings");
        button.Click += (_, _) => open();
        timer = new DispatcherTimer(TimeSpan.FromSeconds(3), DispatcherPriority.Background, OnTick, button.Dispatcher);
        timer.Start();
        Attach();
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

    private async void OnTick(object? sender, EventArgs args)
    {
        if (refreshing) return;
        refreshing = true;
        try
        {
            Attach();
            var snapshot = await RouterManagementClient.CallAsync((rpc, ct) => rpc.GetRouterStatusAsync(ct));
            button.ToolTip = $"NetVsMcp ready · {snapshot.Sessions.Count} session(s)\n{snapshot.McpEndpoint}\n{(host.IsRouter ? "This instance hosts the router" : "Connected through another VS instance")}\nClick for sessions, settings, clients and statistics.";
            if (notification.Issue == BrokerConnectivityIssue.UpdateRequired)
                button.ToolTip = "NetVsMcp version mismatch. Update the extension in all VS instances and reconnect.";
            button.Opacity = 1;
        }
        catch (Exception ex)
        {
            button.ToolTip = "NetVsMcp reconnecting\n" + (host.LastError ?? ex.Message) + "\nClick for connection settings.";
            button.Opacity = 0.6;
        }
        finally { refreshing = false; }
    }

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
    { ThreadHelper.ThrowIfNotOnUIThread(); timer.Stop(); panel?.Children.Remove(button); }
}
