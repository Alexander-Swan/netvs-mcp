using System;
using NetVsMcp.Vsix.Capabilities.Debugging.Tracepoints;

namespace NetVsMcp.Vsix.Tests.Debugging;

public class TracepointFramesTests
{
    private static readonly Guid Program = Guid.NewGuid();
    private static readonly Guid Framework = Guid.NewGuid();
    private static readonly TracedMethod Traced = new(Program, 0x06000078);
    private static readonly TracedMethod Caller = new(Program, 0x06000089);

    [Fact]
    public void ValuesAreReadInTheTopFrame_WhenTheThreadIsStillThere() =>
        Assert.Equal(0, TracepointFrames.Find([Traced, Caller], Traced));

    [Fact]
    public void ValuesAreReadInTheTracedMethod_WhenTheThreadIsAlreadyInACallOfIt()
    {
        TracedMethod?[] frames = [null, new(Framework, 0x06003E32), new(Program, 0x0600007B), Traced, Caller];

        Assert.Equal(3, TracepointFrames.Find(frames, Traced));
    }

    [Fact]
    public void TheNearestFrameIsUsed_WhenTheMethodCallsItself() =>
        Assert.Equal(1, TracepointFrames.Find([Caller, Traced, Traced], Traced));

    [Fact]
    public void NoFrameIsUsed_WhenTheThreadHasLeftTheMethod()
    {
        Assert.Equal(-1, TracepointFrames.Find([null, Caller], Traced));
        Assert.Equal(-1, TracepointFrames.Find([], Traced));
    }

    [Fact]
    public void AHitWhoseMethodIsLeftKeepsItsError() => Assert.Equal(TracepointCheck.KeepError,
        TracepointValueFallback.Classify(null, null, TracepointFrames.LeftMethod, refusedForSideEffect: false));

    [Fact]
    public void AMethodOfAnotherModuleIsNotMistakenForTheTracedOne() =>
        Assert.Equal(-1, TracepointFrames.Find([new(Framework, Traced.Token)], Traced));
}
