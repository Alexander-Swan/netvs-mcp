using NetVsMcp.Vsix.Capabilities.Build;

namespace NetVsMcp.Vsix.Tests.Build;

public class OutputPaneTextReaderTests
{
    [Fact]
    public void ContainsWrite_FalseUntilQueuedTextReachesThePane()
    {
        Assert.False(OutputPaneTextReader.ContainsWrite("old\r\n", "old\r\n", "MARKER\n"));
        Assert.True(OutputPaneTextReader.ContainsWrite("old\r\n", "old\r\nMARKER\r\n", "MARKER\n"));
    }

    [Fact]
    public void ContainsWrite_IgnoresAnEarlierCopyOfTheSameText()
    {
        Assert.False(OutputPaneTextReader.ContainsWrite("MARKER\nfiller line\n", "MARKER\nfiller line\n", "MARKER"));
        Assert.True(OutputPaneTextReader.ContainsWrite("MARKER\nfiller line\n", "MARKER\nfiller line\nMARKER", "MARKER"));
    }

    [Fact]
    public void ContainsWrite_EmptyWriteIsImmediatelyVisible()
    {
        Assert.True(OutputPaneTextReader.ContainsWrite("x", "x", ""));
    }

    [Fact]
    public void ContainsWrite_ClearedPaneStillFindsTheWrite()
    {
        Assert.True(OutputPaneTextReader.ContainsWrite("long previous text", "MARKER", "MARKER"));
    }

    [Fact]
    public void ContainsWrite_SameTextWrittenTwiceInARowWaitsForTheSecondCopy()
    {
        Assert.False(OutputPaneTextReader.ContainsWrite("x\r\nMARKER\r\n", "x\r\nMARKER\r\n", "MARKER\n"));
        Assert.True(OutputPaneTextReader.ContainsWrite("x\r\nMARKER\r\n", "x\r\nMARKER\r\nMARKER\r\n", "MARKER\n"));
    }

    [Fact]
    public void ContainsWrite_TextEndingTheEarlierPaneDoesNotCount()
    {
        Assert.False(OutputPaneTextReader.ContainsWrite("abcMARK", "abcMARK", "MARK"));
    }

    [Fact]
    public void ContainsWrite_WhitespaceOnlyWriteIsVisibleOnceThePaneGrows()
    {
        Assert.False(OutputPaneTextReader.ContainsWrite("x\n", "x\n", "\n"));
        Assert.True(OutputPaneTextReader.ContainsWrite("x\n", "x\n\n", "\n"));
    }
}
