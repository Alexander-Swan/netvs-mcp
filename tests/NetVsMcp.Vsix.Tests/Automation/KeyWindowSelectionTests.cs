using System;
using System.Drawing;
using NetVsMcp.Vsix.Capabilities.Automation;
using TargetWindow = NetVsMcp.Vsix.Capabilities.Automation.UiAutomationCapabilityService.TargetWindow;

namespace NetVsMcp.Vsix.Tests.Automation;

public class KeyWindowSelectionTests
{
    private static readonly TargetWindow Floating = new(1, 10, "Tool window", new Rectangle(0, 0, 300, 200));
    private static readonly TargetWindow Main = new(2, 10, "Main", new Rectangle(0, 0, 800, 600));
    private static readonly TargetWindow[] Both = { Floating, Main };

    [Fact]
    public void AFloatingWindowAboveTheMainOneDoesNotTakeTheKeys()
    {
        Assert.Equal(Main.WindowHandle, Pick(Both, foreground: 99, lastActive: main => main));
    }

    [Fact]
    public void TheWindowInFrontTakesTheKeys()
    {
        Assert.Equal(Floating.WindowHandle, Pick(Both, foreground: 1, lastActive: main => main));
        Assert.Equal(Main.WindowHandle, Pick(Both, foreground: 2, lastActive: _ => 1));
    }

    [Fact]
    public void TheWindowThatWasActiveLastTakesTheKeysOfAProgramInTheBackground()
    {
        Assert.Equal(Floating.WindowHandle, Pick(Both, foreground: 99, lastActive: _ => 1));
    }

    [Fact]
    public void AHiddenPopupIsNotUsed()
    {
        Assert.Equal(Main.WindowHandle, Pick(Both, foreground: 99, lastActive: _ => 77));
    }

    [Fact]
    public void NoWindowsGiveNoTarget()
    {
        Assert.Null(Pick(Array.Empty<TargetWindow>(), foreground: 1, lastActive: main => main));
    }

    private static long? Pick(TargetWindow[] windows, long foreground, Func<long, long> lastActive) =>
        UiAutomationCapabilityService.PickKeyWindow(windows, foreground, lastActive)?.WindowHandle;
}
