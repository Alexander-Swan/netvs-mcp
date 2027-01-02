using NetVsMcp.Broker.Core.ToolServices;
using NetVsMcp.Contracts.Debugging;
using NetVsMcp.Contracts.Protocol;

namespace NetVsMcp.Broker.Tests.ToolServices.Debugging;

/// <summary><c>debug_continue</c> waits for the next stop; it and <c>debug_step</c> say where that stop is.</summary>
public sealed class StopLocationToolServiceTests : BrokerToolServiceTestBase
{
    private static readonly DebuggerStateInfo Running = new("dbgRunMode", Outcome: "running", Generation: 1);

    private static readonly DebuggerStateInfo Stopped =
        new("dbgBreakMode", BreakReason: "breakpoint", Outcome: "stopped", Generation: 1, StopId: "next");

    private static readonly DebuggerStateInfo Exited = new("dbgDesignMode", Outcome: "exited", Generation: 1);

    private static readonly CallStackFrameInfo Line32 = new("App.Program.Main", @"C:\Repo\App\Program.cs", 32, 9, 1, true);


    [Fact]
    public async Task ContinueWaitsForTheNextStopAndSaysWhereItIs()
    {
        var polls = 0;
        var session = new FakeVisualStudioSessionRpc("Program.cs")
        {
            DebugContinueState = Running,
            DebugStatusHandler = _ => Task.FromResult(++polls < 3 ? Running : Stopped),
            FrameInspectionHandler = (request, _) =>
            {
                Assert.Equal("next", request.ExpectedStopId);
                Assert.Equal(1, request.ExpectedGeneration);
                Assert.Equal(1, request.CallStack!.MaxFrames);
                Assert.True(request.CallStack.OmitAwaitingMethods);
                return Task.FromResult(Inspection(Line32));
            }
        };

        var response = await Tools(session).DebugContinue(sessionId: "vs-1");

        Assert.True(response.Success, response.Message);
        Assert.Equal("stopped", response.Value!.Outcome);
        Assert.Equal("breakpoint", response.Value.BreakReason);
        Assert.Equal(Line32, response.Value.StoppedAt);
        Assert.Equal(3, polls);
        Assert.Equal(1, session.DebugExecutionCommands);
    }


    [Fact]
    public async Task ContinueReportsTheEndOfTheProgramWithoutReadingFrames()
    {
        var session = new FakeVisualStudioSessionRpc("Program.cs")
        {
            DebugContinueState = Running,
            DebugStatusHandler = _ => Task.FromResult(Exited),
            FrameInspectionHandler = (_, _) => throw new InvalidOperationException("No frames after the program ended.")
        };

        var response = await Tools(session).DebugContinue(sessionId: "vs-1");

        Assert.True(response.Success, response.Message);
        Assert.Equal("exited", response.Value!.Outcome);
        Assert.Null(response.Value.StoppedAt);
        Assert.Null(session.LastFrameInspectionRequest);
    }


    [Fact]
    public async Task ContinueTimeoutKeepsTheProgramRunningAndDoesNotContinueAgain()
    {
        var session = new FakeVisualStudioSessionRpc("Program.cs")
        {
            DebugContinueState = Running,
            DebugStatusHandler = _ => Task.FromResult(Running)
        };

        var response = await Tools(session).DebugContinue(sessionId: "vs-1", timeoutSeconds: 1);

        Assert.True(response.Success, response.Message);
        Assert.Equal("dbgRunMode", response.Value!.Mode);
        Assert.Equal("timedOut", response.Value.Outcome);
        Assert.Null(response.Value.StoppedAt);
        Assert.Equal(1, session.DebugExecutionCommands);
    }


    [Fact]
    public async Task ContinueWithZeroTimeoutReturnsAsSoonAsTheProgramRuns()
    {
        var session = new FakeVisualStudioSessionRpc("Program.cs")
        {
            DebugContinueState = Running,
            DebugStatusHandler = _ => throw new InvalidOperationException("Zero must not wait.")
        };

        var response = await Tools(session).DebugContinue(sessionId: "vs-1", timeoutSeconds: 0);

        Assert.True(response.Success, response.Message);
        Assert.Equal("running", response.Value!.Outcome);
    }


    [Theory]
    [InlineData(-1)]
    [InlineData(241)]
    public async Task ContinueRejectsTimeoutsOutsideItsRangeBeforeResuming(int timeoutSeconds)
    {
        var session = new FakeVisualStudioSessionRpc("Program.cs");

        var response = await Tools(session).DebugContinue(sessionId: "vs-1", timeoutSeconds: timeoutSeconds);

        Assert.False(response.Success);
        Assert.Contains("0-240", response.Message);
        Assert.Contains("debug_wait_for_break", response.Message);
        Assert.Equal(0, session.DebugExecutionCommands);
    }


    [Fact]
    public async Task CanceledContinueWaitStopsWaitingWithoutContinuingAgain()
    {
        using var cancellation = new CancellationTokenSource();
        var session = new FakeVisualStudioSessionRpc("Program.cs")
        {
            DebugContinueState = Running,
            DebugStatusHandler = _ =>
            {
                cancellation.Cancel();
                return Task.FromResult(Running);
            }
        };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            Tools(session).DebugContinue(sessionId: "vs-1", cancellationToken: cancellation.Token));

        Assert.Equal(1, session.DebugExecutionCommands);
    }


    [Fact]
    public async Task StepSaysWhereItStoppedOnceItsFramesCanBeRead()
    {
        var reads = 0;
        var session = new FakeVisualStudioSessionRpc("Program.cs")
        {
            DebugStepState = Stopped,
            FrameInspectionHandler = (_, _) => ++reads < 3
                ? throw new TypedRemoteFailure(VsRpcErrorCodes.InspectionUnavailable)
                : Task.FromResult(Inspection(Line32))
        };

        var response = await Tools(session).DebugStep(sessionId: "vs-1");

        Assert.True(response.Success, response.Message);
        Assert.Equal(Line32, response.Value!.StoppedAt);
        Assert.Equal(3, reads);
    }


    [Theory]
    [InlineData(VsRpcErrorCodes.StaleDebuggerContext)]
    [InlineData(VsRpcErrorCodes.InspectionUnavailable)]
    public async Task StepSucceedsWithoutALocationWhenItsFramesCannotBeRead(int errorCode)
    {
        var session = new FakeVisualStudioSessionRpc("Program.cs")
        {
            DebugStepState = Stopped,
            FrameInspectionHandler = (_, _) => throw new TypedRemoteFailure(errorCode)
        };

        var response = await Tools(session).DebugStep(sessionId: "vs-1");

        Assert.True(response.Success, response.Message);
        Assert.Equal("stopped", response.Value!.Outcome);
        Assert.Equal("next", response.Value.StopId);
        Assert.Null(response.Value.StoppedAt);
    }


    [Fact]
    public async Task AStopWithoutSourceReportsTheCallerThatVisualStudioSelected()
    {
        var framework = new CallStackFrameInfo("System.Number.ThrowFormatException", null, 0, 0, 1);
        var caller = new DebugInspectionContext("next", 1, 100, 7, 4, null, "App.Program.Main", @"C:\Repo\App\Program.cs", 40);
        var session = new FakeVisualStudioSessionRpc("Program.cs")
        {
            DebugContinueState = Stopped,
            FrameInspectionHandler = (_, _) => Task.FromResult(Inspection(framework, caller))
        };

        var response = await Tools(session).DebugContinue(sessionId: "vs-1");

        Assert.Equal(new CallStackFrameInfo("App.Program.Main", @"C:\Repo\App\Program.cs", 40, 0, 4), response.Value!.StoppedAt);
    }


    private static BrokerToolService Tools(FakeVisualStudioSessionRpc session)
    {
        var runtime = CreateRuntime();
        runtime.Sessions.Register(CreateRegistration("vs-1", "NetVsMcp"));
        runtime.Connections.AddOrUpdate("vs-1", session);
        return runtime.Tools;
    }

    private static DebugFrameInspectionResult Inspection(CallStackFrameInfo top, DebugInspectionContext? selected = null) =>
        new(Stopped, null, [], null, new CallStackResult(Stopped, [top], HasMore: true), Context: selected);
}
