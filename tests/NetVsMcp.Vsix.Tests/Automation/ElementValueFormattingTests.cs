using NetVsMcp.Vsix.Capabilities.Automation;

namespace NetVsMcp.Vsix.Tests.Automation;

public class ElementValueFormattingTests
{
    [Fact]
    public void ValueStaysOnOneLineWithEscapedQuotes()
    {
        Assert.Equal("a\\nb \\\"c\\\"", UiAutomationCapabilityService.FormatValue("a\nb \"c\""));
    }

    [Fact]
    public void LongValueIsTruncated()
    {
        var formatted = UiAutomationCapabilityService.FormatValue(new string('x', 500));
        Assert.Equal(UiAutomationCapabilityService.MaxSerializedValueLength + 3, formatted.Length);
        Assert.EndsWith("...", formatted);
    }
}
