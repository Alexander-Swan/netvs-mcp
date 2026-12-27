using NetVsMcp.Vsix.Capabilities.Debugging.Tracepoints;
using Xunit;

namespace NetVsMcp.Vsix.Tests.Debugging;

public class TracepointStringDisplayTests
{
    [Theory]
    [InlineData("\"", "...\"", true)]
    [InlineData("\"", "\"", false)]
    [InlineData("{", "...\"", false)]
    public void IsShortened_RecognizesALongShortenedDisplay(string start, string end, bool expected) =>
        Assert.Equal(expected, TracepointStringDisplay.IsShortened(start + new string('x', 1024) + end));

    [Theory]
    [InlineData("\"...\"")]
    [InlineData("\"short...\"")]
    [InlineData(null)]
    public void IsShortened_KeepsShortDisplays(string? display) => Assert.False(TracepointStringDisplay.IsShortened(display));

    [Fact]
    public void Format_KeepsTheWholeString()
    {
        var text = new string('x', 65_536);
        Assert.Equal("\"" + text + "\"", TracepointStringDisplay.Format(text, visualBasic: false));
    }

    [Fact]
    public void Format_EscapesLikeTheCSharpEvaluator() =>
        Assert.Equal("\"a\\\"b\\\\c\\r\\n\\t\\0\\u0001\"", TracepointStringDisplay.Format("a\"b\\c\r\n\t\0\u0001", visualBasic: false));

    [Fact]
    public void Format_DoublesQuotesForVisualBasic() =>
        Assert.Equal("\"a\"\"b\"", TracepointStringDisplay.Format("a\"b", visualBasic: true));

    [Fact]
    public void Format_ShowsNullAsNull() => Assert.Equal("null", TracepointStringDisplay.Format(null, visualBasic: false));
}
