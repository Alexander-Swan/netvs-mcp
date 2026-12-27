using System.Runtime.InteropServices;
using System.Windows.Controls;
using Microsoft.VisualStudio.Shell;

namespace NetVsMcp.Vsix.UI.Management;

[Guid("2ae306c0-1b18-4c54-98ef-7e5771531d68")]
public sealed class RouterToolWindow : ToolWindowPane
{
    // Visual Studio keeps the Content it first hosted, so the control is swapped inside this fixed host.
    private readonly ContentControl host = new() { Focusable = false };

    public RouterToolWindow() : base(null)
    {
        Caption = "NetVsMcp";
        host.Content = CreateControl();
        Content = host;
    }

    private RouterManagementControl Control => (RouterManagementControl)host.Content;
    internal void ShowClients() => Control.ShowClients();
    internal void ShowSettings() => Control.ShowSettings();

    private RouterManagementControl CreateControl()
    {
        var control = new RouterManagementControl(() => ((AsyncPackage)Package).JoinableTaskFactory);
#if DEBUG
        // The XAML reads its strings once, so a debug language switch rebuilds the control.
        control.LanguageChanged += (_, _) => host.Content = CreateControl();
#endif
        return control;
    }
}
