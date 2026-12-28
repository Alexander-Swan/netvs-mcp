using System;
using System.Drawing;
using NetVsMcp.Vsix.Capabilities.Automation;
using TargetWindow = NetVsMcp.Vsix.Capabilities.Automation.UiAutomationCapabilityService.TargetWindow;

namespace NetVsMcp.Vsix.Tests.Automation;

public class PrimaryWindowSelectionTests
{
    [Fact]
    public void TitledWindowWinsOverEarlierUntitledHelperOfSimilarSize()
    {
        var helper = new TargetWindow(1, 10, "", new Rectangle(215, 208, 406, 253));
        var main = new TargetWindow(2, 10, "NetVsMcp Automation Fixture", new Rectangle(200, 200, 420, 260));

        Assert.Equal(2, UiAutomationCapabilityService.PickPrimaryWindow(new[] { helper, main })!.Value.WindowHandle);
    }

    [Fact]
    public void LargestTitledWindowWinsAmongTitledWindows()
    {
        var dialog = new TargetWindow(1, 10, "Automation Fixture", new Rectangle(0, 0, 300, 150));
        var main = new TargetWindow(2, 10, "Main", new Rectangle(0, 0, 800, 600));

        Assert.Equal(2, UiAutomationCapabilityService.PickPrimaryWindow(new[] { dialog, main })!.Value.WindowHandle);
    }

    [Fact]
    public void NoWindowsGivesNoTarget()
    {
        Assert.Null(UiAutomationCapabilityService.PickPrimaryWindow(Array.Empty<TargetWindow>()));
    }
}
