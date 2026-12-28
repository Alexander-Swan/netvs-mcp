using System;
using System.Threading.Tasks;
using NetVsMcp.Vsix.Capabilities.Build;

// Pure event-source tests: these tasks have no JoinableTaskFactory dependency.
#pragma warning disable VSTHRD003

namespace NetVsMcp.Vsix.Tests.Build;

public class BuildExecutionTrackerTests
{
    [Fact]
    public async Task OldCompletionCannotCompleteANewBuild()
    {
        var tracker = new BuildExecutionTracker();
        var ticket = tracker.Begin("Debug", "Any CPU", null, "solution", "build");
        tracker.ObserveDone("solution", "build", 9);
        Assert.False(ticket.Completion.Task.IsCompleted);
        tracker.ObserveBegin("solution", "build");
        tracker.ObserveDone("solution", "build", 2);
        Assert.Equal(2, await ticket.Completion.Task);
        Assert.Equal(ticket.Id, tracker.Current!.Id);
        Assert.Equal("Debug", ticket.Configuration);
        Assert.NotNull(ticket.Completed);
    }

    [Fact]
    public void InFlightBuildRejectsDuplicateCommands()
    {
        var tracker = new BuildExecutionTracker();
        var ticket = tracker.Begin("Debug", "Any CPU", "project", "project", "build");
        Assert.Throws<InvalidOperationException>(() => tracker.Begin("Release", "x64", null, "solution", "build"));
        tracker.Abort(ticket);
        Assert.True(ticket.Completion.Task.IsCanceled);
        tracker.Begin("Release", "x64", null, "solution", "build");
    }

    [Fact]
    public async Task InterferingBuildDoesNotBorrowTheRequestedIdentity()
    {
        var tracker = new BuildExecutionTracker();
        var ticket = tracker.Begin("Debug", "Any CPU", null, "solution", "build");
        tracker.ObserveBegin("solution", "clean");
        await Assert.ThrowsAsync<InvalidOperationException>(() => ticket.Completion.Task);
        Assert.Null(tracker.Current);
    }

    [Fact]
    public async Task BuildThatNeverBeganCompletesOnceVsIsIdlePastTheStartGrace()
    {
        // VS accepted the build but raised neither event (nothing to build, or canceled in restore).
        var tracker = new BuildExecutionTracker();
        var t0 = DateTimeOffset.UtcNow;
        var ticket = tracker.Begin("Debug", "Any CPU", null, "solution", "build", t0);
        Assert.False(tracker.Reconcile(false, 0, t0 + TimeSpan.FromSeconds(1)));
        Assert.Equal("accepted", ticket.Outcome);
        Assert.True(tracker.Reconcile(false, 0, t0 + BuildExecutionTracker.StartGrace));
        Assert.Equal(0, await ticket.Completion.Task);
        Assert.Equal("completed", ticket.Outcome);
        Assert.Same(ticket, tracker.Current);
        tracker.Begin("Debug", "Any CPU", null, "solution", "build"); // no longer "still active"
    }

    [Fact]
    public void BuildInProgressIsNeverCompletedByReconcile()
    {
        var tracker = new BuildExecutionTracker();
        var t0 = DateTimeOffset.UtcNow;
        var ticket = tracker.Begin("Debug", "Any CPU", null, "solution", "build", t0);
        tracker.ObserveBegin("solution", "build");
        Assert.False(tracker.Reconcile(true, 0, t0 + TimeSpan.FromMinutes(10)));
        Assert.False(tracker.Reconcile(true, 0, t0 + TimeSpan.FromMinutes(10), force: true));
        Assert.Equal("running", ticket.Outcome);
    }

    [Fact]
    public async Task BegunBuildWithAMissedDoneEventCompletesAfterVsStaysIdle()
    {
        var tracker = new BuildExecutionTracker();
        var t0 = DateTimeOffset.UtcNow;
        var ticket = tracker.Begin("Debug", "Any CPU", null, "solution", "build", t0);
        tracker.ObserveBegin("solution", "build");
        Assert.False(tracker.Reconcile(false, 3, t0 + TimeSpan.FromSeconds(10)));
        Assert.False(tracker.Reconcile(true, 3, t0 + TimeSpan.FromSeconds(10.5))); // busy again: idle restarts
        Assert.False(tracker.Reconcile(false, 3, t0 + TimeSpan.FromSeconds(11)));
        Assert.True(tracker.Reconcile(false, 3, t0 + TimeSpan.FromSeconds(11) + BuildExecutionTracker.DoneGrace));
        Assert.Equal(3, await ticket.Completion.Task);
        Assert.Equal("failed", ticket.Outcome);
    }

    [Fact]
    public async Task ForcedReconcileCompletesAsSoonAsVsIsIdle()
    {
        var tracker = new BuildExecutionTracker();
        var t0 = DateTimeOffset.UtcNow;
        var ticket = tracker.Begin("Debug", "Any CPU", null, "solution", "build", t0);
        Assert.True(tracker.Reconcile(false, 0, t0, force: true));
        Assert.Equal(0, await ticket.Completion.Task);
    }

    [Fact]
    public void CanceledBuildReportsCanceledWhetherItsEventsArriveOrNot()
    {
        var tracker = new BuildExecutionTracker();
        var withEvents = tracker.Begin("Debug", "Any CPU", null, "solution", "build");
        tracker.ObserveBegin("solution", "build");
        tracker.RequestCancel();
        Assert.Equal("running", withEvents.Outcome);
        tracker.ObserveDone("solution", "build", 1);
        Assert.Equal("canceled", withEvents.Outcome);

        var t0 = DateTimeOffset.UtcNow;
        var silent = tracker.Begin("Debug", "Any CPU", null, "solution", "build", t0);
        tracker.RequestCancel();
        Assert.True(tracker.Reconcile(false, 0, t0 + BuildExecutionTracker.StartGrace));
        Assert.Equal("canceled", silent.Outcome);
    }

    [Fact]
    public void CancelWithoutAnActiveBuildChangesNothing()
    {
        var tracker = new BuildExecutionTracker();
        var ticket = tracker.Begin("Debug", "Any CPU", null, "solution", "build");
        tracker.ObserveBegin("solution", "build");
        tracker.ObserveDone("solution", "build", 0);
        tracker.RequestCancel();
        Assert.Equal("completed", ticket.Outcome);
    }

    [Fact]
    public void DeveloperBuildInvalidatesAnEarlierCompletedStatusIdentity()
    {
        var tracker = new BuildExecutionTracker();
        tracker.Begin("Debug", "Any CPU", null, "solution", "build");
        tracker.ObserveBegin("solution", "build");
        tracker.ObserveDone("solution", "build", 0);
        Assert.NotNull(tracker.Current);
        tracker.ObserveBegin("solution", "build");
        Assert.Null(tracker.Current);
    }
}
