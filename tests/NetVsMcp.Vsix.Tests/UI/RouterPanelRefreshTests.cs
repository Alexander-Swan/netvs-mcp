using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NetVsMcp.Broker.Services;
using NetVsMcp.Vsix.UI.Management;

namespace NetVsMcp.Vsix.Tests.UI;

public sealed class RouterPanelRefreshTests
{
    private static RouterManagementSnapshot Snapshot() => new("generation", 0, null!, new BrokerSettings(), Array.Empty<RouterClientStatus>());

    [Fact]
    public async Task RetriesStartupFailureAndPreservesEditorsAfterRecovery()
    {
        var requests = 0;
        var failures = 0;
        var updates = new List<bool>();
        var refresh = new RouterPanelRefresh(
            () => ++requests is 1 or 4 ? Task.FromException<RouterManagementSnapshot>(new TimeoutException()) : Task.FromResult(Snapshot()),
            (_, updateSettings) => updates.Add(updateSettings), _ => failures++);
        await refresh.RefreshAsync(); // Startup timeout.
        await refresh.RefreshAsync(); // Initializes on recovery.
        await refresh.RefreshAsync(); // Leaves unsaved editors alone.
        await refresh.RefreshAsync(); // Router disappears.
        await refresh.RefreshAsync(); // Recovers without replacing unsaved editors.
        await refresh.RefreshAsync(refreshSettings: true); // Explicit refresh.
        Assert.Equal(2, failures);
        Assert.Equal(new[] { true, false, false, true }, updates);
    }

    [Fact]
    public async Task SkipsOverlappingTicksAndCanRefreshAgainAfterCompletion()
    {
        var pending = new TaskCompletionSource<RouterManagementSnapshot>();
        var requests = 0;
#pragma warning disable VSTHRD003 // The test deliberately controls a completion signal to verify overlapping refresh requests.
        var refresh = new RouterPanelRefresh(() => { requests++; return pending.Task; }, (_, _) => { }, _ => { });
#pragma warning restore VSTHRD003
        var first = refresh.RefreshAsync();
        await refresh.RefreshAsync();
        Assert.Equal(1, requests);
        pending.SetResult(Snapshot());
        await first;
        await refresh.RefreshAsync();
        Assert.Equal(2, requests);
    }
}
