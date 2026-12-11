using System.Runtime.InteropServices;
using Microsoft.VisualStudio.Shell;

namespace NetVsMcp.Vsix.UI.Management;

[Guid("2ae306c0-1b18-4c54-98ef-7e5771531d68")]
public sealed class RouterToolWindow : ToolWindowPane
{
    public RouterToolWindow() : base(null) { Caption = "NetVsMcp"; Content = new RouterManagementControl(() => ((AsyncPackage)Package).JoinableTaskFactory); }
    internal void ShowClients() => ((RouterManagementControl)Content).ShowClients();
    internal void ShowSettings() => ((RouterManagementControl)Content).ShowSettings();
}
