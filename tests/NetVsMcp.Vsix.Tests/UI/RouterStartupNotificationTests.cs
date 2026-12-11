using System;
using NetVsMcp.Broker.Services;
using NetVsMcp.Contracts;
using NetVsMcp.Contracts.Debugging;
using NetVsMcp.Contracts.Sessions;
using NetVsMcp.Vsix.UI.Notifications;

namespace NetVsMcp.Vsix.Tests.UI;

public sealed class RouterStartupNotificationTests
{
    [Theory]
    [InlineData(123, SessionHealth.Connected, true)]
    [InlineData(321, SessionHealth.Connected, false)]
    [InlineData(0, SessionHealth.Connected, false)]
    [InlineData(123, SessionHealth.Disconnected, false)]
    public void LegacyOrUnidentifiedOwnerCannotDismissPortConflict(int owner, SessionHealth health, bool expected)
    {
        var session = new VsSessionInfo("vs-123", 123, "18.0", "Community", null, null, null,
            DebuggerMode.Design, false, DateTimeOffset.UtcNow, []);
        var status = new BrokerStatus(true, "http://127.0.0.1:5050/mcp", "pipe", DateTimeOffset.UtcNow,
            "2.4.2", [new VsSessionStatus(session, health, TimeSpan.Zero)]);
        var snapshot = new RouterManagementSnapshot("generation", 0, status, new BrokerSettings(), [], RouterProcessId: owner);
        Assert.Equal(expected, RouterStartupNotification.IsExtensionRouter(snapshot));
        Assert.False(RouterStartupNotification.IsExtensionRouter(snapshot with { Status = status with { IsRunning = false } }));
    }
}
