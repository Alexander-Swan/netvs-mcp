using System;
using System.Threading.Tasks;
using NetVsMcp.Broker.Services;

namespace NetVsMcp.Vsix.UI.Management;

internal sealed class RouterPanelRefresh(
    Func<Task<RouterManagementSnapshot>> fetch,
    Action<RouterManagementSnapshot, bool> apply,
    Action<Exception> failed)
{
    private bool running;
    private bool initialized;

    // Called on the UI thread. Keep callbacks there and skip overlapping timer ticks.
    public async Task RefreshAsync(bool refreshSettings = false)
    {
        if (running) return;
        running = true;
        try
        {
            var value = await fetch();
            apply(value, refreshSettings || !initialized);
            initialized = true;
        }
        catch (Exception ex) { failed(ex); }
        finally { running = false; }
    }
}
