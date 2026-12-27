using System;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using Microsoft.VisualStudio.Imaging;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using Microsoft.VisualStudio.Threading;
using NetVsMcp.Broker.Services;
using NetVsMcp.Contracts.Sessions;
using NetVsMcp.Vsix.Resources;
using NetVsMcp.Vsix.Routing;
using Task = System.Threading.Tasks.Task;

namespace NetVsMcp.Vsix.UI.Notifications;

/// <summary>Shows actionable startup failures without alerting during ordinary elections.</summary>
internal sealed class RouterStartupNotification : IVsInfoBarUIEvents, IDisposable
{
    private readonly ExtensionRouterHost router;
    private readonly IVsInfoBarUIFactory factory;
    private readonly IVsInfoBarHost host;
    private readonly JoinableTaskFactory tasks;
    private readonly Action openSettings;
    private IVsInfoBarUIElement? element;
    private uint cookie;
    private int? shownPort;
    private bool disposed;

    internal RouterStartupNotification(ExtensionRouterHost router, IVsInfoBarUIFactory factory,
        IVsInfoBarHost host, JoinableTaskFactory tasks, Action openSettings)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        this.router = router;
        this.factory = factory;
        this.host = host;
        this.tasks = tasks;
        this.openSettings = openSettings;
        router.StateChanged += OnStateChanged;
        OnStateChanged(this, EventArgs.Empty);
    }

    private void OnStateChanged(object? sender, EventArgs args) => tasks.RunAsync(async () =>
    {
        await tasks.SwitchToMainThreadAsync();
        if (disposed) return;
        var conflict = router.PortConflict;
        if (conflict?.Port == shownPort) return;
        Close();
        shownPort = conflict?.Port;
        if (conflict is null) return;
        var model = new InfoBarModel(new[] { new InfoBarTextSpan(FormatPortConflict(conflict.Port)) },
            new[] { new InfoBarHyperlink(Strings.SettingsEllipsis) }, KnownMonikers.StatusWarning, isCloseButtonVisible: true);
        element = factory.CreateInfoBar(model);
        if (element is null) { shownPort = null; return; }
        element.Advise(this, out cookie);
        host.AddInfoBar(element);
    }).FileAndForget("NetVsMcp/PortConflictNotification");

    // The exception message stays English for logs; the info bar uses the VS display language.
    internal static string FormatPortConflict(int port) => string.Format(CultureInfo.CurrentCulture, Strings.PortConflict, port);

    public void OnActionItemClicked(IVsInfoBarUIElement infoBarUIElement, IVsInfoBarActionItem actionItem)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        openSettings();
    }

    public void OnClosed(IVsInfoBarUIElement infoBarUIElement)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        if (!ReferenceEquals(element, infoBarUIElement)) return;
        element.Unadvise(cookie);
        element = null;
        // Respect dismissal until recovery or a different port failure occurs.
    }

    private void Close()
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        var previous = element;
        element = null;
        if (previous is null) return;
        previous.Unadvise(cookie);
        previous.Close();
    }

    internal async Task ConnectionAvailableAsync()
    {
        await tasks.SwitchToMainThreadAsync();
        if (disposed || element is null) return;
        try
        {
            var snapshot = await RouterManagementClient.CallAsync((rpc, ct) => rpc.GetRouterManagementAsync(ct));
            await tasks.SwitchToMainThreadAsync();
            // A compatible legacy broker can answer RPC while still occupying HTTP.
            if (!disposed && IsExtensionRouter(snapshot)) Close();
        }
        catch (Exception ex) { Trace.TraceInformation("NetVsMcp port conflict remains unresolved: {0}", ex.Message); }
    }

    internal static bool IsExtensionRouter(RouterManagementSnapshot snapshot) =>
        snapshot.Status.IsRunning && snapshot.RouterProcessId > 0 && snapshot.Status.Sessions.Any(session =>
            session.Health == SessionHealth.Connected && session.Session.ProcessId == snapshot.RouterProcessId);

    public void Dispose()
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        disposed = true;
        router.StateChanged -= OnStateChanged;
        Close();
    }
}
