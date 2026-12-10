using System.Diagnostics;
using System.Windows;

namespace NetVsMcp.Broker;

// Retained for compatibility tests. Version 2.5 no longer runs a standalone host.
public partial class App : System.Windows.Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Trace.WriteLine("The standalone NetVsMcp broker was retired in version 2.5. Install the Visual Studio extension.");
        Shutdown(1);
    }
}
