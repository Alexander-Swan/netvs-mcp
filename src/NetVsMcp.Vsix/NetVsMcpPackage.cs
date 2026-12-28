using System;
using System.ComponentModel.Design;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using NetVsMcp.Broker.Services;
using NetVsMcp.Vsix.Capabilities.Automation;
using NetVsMcp.Vsix.Capabilities.Build;
using NetVsMcp.Vsix.Capabilities.Debugging.Services;
using NetVsMcp.Vsix.Capabilities.Editing;
using NetVsMcp.Vsix.Capabilities.GeneralIde;
using NetVsMcp.Vsix.Capabilities.Navigation;
using NetVsMcp.Vsix.Capabilities.Projects;
using NetVsMcp.Vsix.Capabilities.Shared;
using NetVsMcp.Vsix.Migration;
using NetVsMcp.Vsix.Routing;
using NetVsMcp.Vsix.Sessions;
using NetVsMcp.Vsix.UI.Management;
using NetVsMcp.Vsix.UI.Notifications;
using NetVsMcp.Vsix.UI.StatusBar;
using Task = System.Threading.Tasks.Task;

namespace NetVsMcp.Vsix;

[PackageRegistration(UseManagedResourcesOnly = true, AllowsBackgroundLoading = true)]
[Guid(PackageGuidString)]
[ProvideAutoLoad(VSConstants.UICONTEXT.NoSolution_string, PackageAutoLoadFlags.BackgroundLoad)]
[ProvideAutoLoad(VSConstants.UICONTEXT.SolutionExists_string, PackageAutoLoadFlags.BackgroundLoad)]
[ProvideToolWindow(typeof(RouterToolWindow))]
[ProvideMenuResource("NetVsMcpCommands.CTMENU", 2)]
public sealed class NetVsMcpPackage : AsyncPackage
{
    public const string PackageGuidString = "8e51bd56-6a22-4461-a578-b23c67fbc087";

    private BrokerRegistrationLifecycle? lifecycle;
    private DebuggerCapabilityService? debuggerService;
    private BuildCapabilityService? buildService;
    private ExtensionRouterHost? routerHost;
    private RouterStatusBar? statusBar;
    private RouterStartupNotification? startupNotification;

    protected override async Task InitializeAsync(CancellationToken cancellationToken, IProgress<ServiceProgressData> progress)
    {
        await JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

        var snapshotProvider = new VisualStudioSessionSnapshotProvider(this);
        var stateMonitor = new VisualStudioStateChangeMonitor(this);
        await stateMonitor.InitializeAsync(cancellationToken);

        debuggerService = new DebuggerCapabilityService(this);
        await debuggerService.InitializeAsync(cancellationToken);
        buildService = new BuildCapabilityService(this, debuggerService.Events);
        await buildService.InitializeAsync(cancellationToken);
        debuggerService.BuildStartupProjects = buildService.BuildStartupProjectsAsync;
        var solutionService = new SolutionCapabilityService(this, debuggerService.Events)
        {
            AttachToTestHost = debuggerService.StartByAttaching
        };
        debuggerService.IsDebuggingExplorerTest = () => solutionService.IsDebuggingExplorerTest;
        var capabilities = new VisualStudioCapabilityCatalog(
            new GeneralIdeCapabilityService(this),
            new EditorCapabilityService(this),
            new NavigationCapabilityService(this),
            new CodeActionsCapabilityService(this),
            buildService,
            debuggerService,
            new AutomationCapabilityService(this),
            solutionService);
        var capabilityRpcTarget = new VisualStudioCapabilityRpcTarget(capabilities, snapshotProvider);
        var notification = new RouterConnectionNotification();
        await LegacyBrokerMigration.RunAsync(cancellationToken);
        await JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        routerHost = new ExtensionRouterHost();
        routerHost.StopWhen(VsShellUtilities.ShutdownToken);
        var shell = await GetServiceAsync(typeof(SVsShell)) as IVsShell;
        var infoBarFactory = await GetServiceAsync(typeof(SVsInfoBarUIFactory)) as IVsInfoBarUIFactory;
        await JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        if (shell is not null && infoBarFactory is not null &&
            ErrorHandler.Succeeded(shell.GetProperty((int)__VSSPROPID7.VSSPROPID_MainWindowInfoBarHost, out var infoBarHost)) &&
            infoBarHost is IVsInfoBarHost host)
            startupNotification = new RouterStartupNotification(routerHost, infoBarFactory, host, JoinableTaskFactory, OpenSettings);
        routerHost.Start();
        lifecycle = new BrokerRegistrationLifecycle(
            snapshotProvider,
            capabilities,
            stateMonitor,
            new ExtensionRouterConnectionFactory(
                BrokerPipeName.CurrentUserDefault(),
                capabilityRpcTarget),
            notification,
            debuggerService.Events);

        stateMonitor.StateChanged += (_, args) =>
        {
            if (VisualStudioStateChangeEvents.EventKind(args.Kind) is { } kind)
                debuggerService?.Events.Publish(kind);
        };

        await lifecycle.StartAsync(cancellationToken);
        var commands = await GetServiceAsync(typeof(IMenuCommandService)) as OleMenuCommandService;
        commands?.AddCommand(new MenuCommand((_, _) => OpenManagement(),
            new CommandID(new Guid("f10e0b76-1e27-41eb-8b77-a62b08c93fab"), 0x0100)));
        try { statusBar = new RouterStatusBar(routerHost, notification, OpenManagement, OpenSettings, JoinableTaskFactory,
            () => startupNotification?.ConnectionAvailableAsync() ?? Task.CompletedTask); }
        catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("NetVsMcp status item unavailable: {0}", ex); }
        _ = JoinableTaskFactory.RunAsync(ShowFirstInstallRegistrationAsync);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            lifecycle?.Dispose();
            lifecycle = null;
            routerHost?.Dispose();
            routerHost = null;
            JoinableTaskFactory.Run(async () =>
            {
                await JoinableTaskFactory.SwitchToMainThreadAsync();
                startupNotification?.Dispose();
                startupNotification = null;
                statusBar?.Dispose();
                statusBar = null;
                debuggerService?.Dispose();
                buildService?.Dispose();
                buildService = null;
                debuggerService = null;
            });
        }

        base.Dispose(disposing);
    }

    private void OpenManagement() => _ = JoinableTaskFactory.RunAsync(() => OpenWindowAsync(showSettings: false));

    private void OpenSettings() => _ = JoinableTaskFactory.RunAsync(() => OpenWindowAsync(showSettings: true));

    private async Task OpenWindowAsync(bool showSettings)
    {
        try
        {
            var window = await ShowToolWindowAsync(typeof(RouterToolWindow), 0, true, DisposalToken) as RouterToolWindow;
            if (showSettings) window?.ShowSettings();
        }
        catch (OperationCanceledException) when (DisposalToken.IsCancellationRequested) { }
        catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("NetVsMcp window could not be opened: {0}", ex); }
    }

    private async Task ShowFirstInstallRegistrationAsync()
    {
        var instanceId = Guid.NewGuid().ToString("N");
        while (!DisposalToken.IsCancellationRequested)
        {
            try
            {
                var claim = await RouterManagementClient.CallAsync((rpc, ct) => rpc.TryBeginRouterOnboardingAsync(instanceId, ct));
                if (claim == RouterOnboardingClaim.Completed) return;
                if (claim == RouterOnboardingClaim.Claimed)
                {
                    var shown = false;
                    try
                    {
                        await JoinableTaskFactory.SwitchToMainThreadAsync(DisposalToken);
                        var window = await ShowToolWindowAsync(typeof(RouterToolWindow), 0, true, DisposalToken) as RouterToolWindow;
                        if (window is null) throw new InvalidOperationException("The registration window could not be opened.");
                        window.ShowClients();
                        shown = true;
                    }
                    finally
                    {
                        await RouterManagementClient.CallAsync(async (rpc, ct) =>
                        {
                            await rpc.CompleteRouterOnboardingAsync(instanceId, shown, ct);
                            return true;
                        });
                    }
                    return;
                }
            }
            catch (OperationCanceledException) when (DisposalToken.IsCancellationRequested) { return; }
            catch (Exception ex) { System.Diagnostics.Trace.TraceInformation("NetVsMcp registration welcome will retry: {0}", ex.Message); }
            try { await Task.Delay(TimeSpan.FromSeconds(3), DisposalToken); }
            catch (OperationCanceledException) { return; }
        }
    }
}
