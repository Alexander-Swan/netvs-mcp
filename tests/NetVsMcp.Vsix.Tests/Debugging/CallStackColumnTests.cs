using NetVsMcp.Vsix.Capabilities.Debugging.Models;

namespace NetVsMcp.Vsix.Tests.Debugging;

public sealed class CallStackColumnTests
{
    [Fact]
    public void AColumnIsAddedWithoutChangingTheRestOfTheFrame()
    {
        var frame = new CallStackFrameInfo("Program.Main", @"C:\work\Program.cs", 12, 0, 1, true).WithColumn(9);

        Assert.Equal(9, frame.Column);
        Assert.Equal("Program.Main", frame.FunctionName);
        Assert.Equal(@"C:\work\Program.cs", frame.File);
        Assert.Equal(12, frame.Line);
        Assert.Equal(1, frame.FrameIndex);
        Assert.True(frame.IsCurrent);
    }
}
