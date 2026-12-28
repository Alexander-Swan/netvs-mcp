using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.Sdk.TestFramework;
using Microsoft.VisualStudio.Shell;
using NetVsMcp.Vsix.Capabilities.Debugging.HotReload;

namespace NetVsMcp.Vsix.Tests.Debugging;

[Collection(MockedVS.Collection)]
public sealed class HotReloadStartupIntegrationTests
{
    public HotReloadStartupIntegrationTests(GlobalServiceProvider services) => services.Reset();

    [Fact]
    public async Task StartDoesNotReturnBeforeHotReloadInitializationCompletes()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        var notification = new Notification();
        using var fixture = new DebuggerIntegrationFixture(true, notification);
        fixture.OnGo = fixture.HitTarget;
        var start = fixture.Service.StartAsync(CancellationToken.None);
        Assert.Equal(1, fixture.GoCalls);
        Assert.False(start.IsCompleted);
        notification.Signal.Notify("NoChanges");
        var result = await start;
        Assert.Equal("dbgBreakMode", result.Mode);
        Assert.Null(result.HotReload);
        Assert.Equal(1, fixture.GoCalls);
        Assert.True(notification.Disposed);
        Assert.Contains(fixture.Service.Events.Snapshot().Events, e => e.Kind == "hotReload.initialized");
    }

    [Fact]
    public async Task FastCompletionInsideTheInitialApplyIsRetained()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        var notification = new Notification();
        using var fixture = new DebuggerIntegrationFixture(true, notification);
        fixture.OnGo = fixture.HitTarget;
        fixture.OnBaselineApply = () => notification.Signal.Notify("NoChanges");
        await fixture.Service.StartAsync(CancellationToken.None);
        Assert.Equal(1, fixture.GoCalls);
        Assert.True(notification.Disposed);
    }

    [Fact]
    public async Task FailedApplyCannotBeReportedAsInitialized()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        var notification = new Notification();
        using var fixture = new DebuggerIntegrationFixture(true, notification);
        fixture.OnGo = fixture.HitTarget;
        fixture.OnBaselineApply = () => notification.Signal.Notify("ApplyUpdateFailure");
        await fixture.Service.StartAsync(CancellationToken.None);
        var apply = await fixture.Service.ApplyHotReloadAsync(CancellationToken.None);
        Assert.False(apply.Success);
        Assert.Contains("not confirmed", apply.Message);
        Assert.Contains(fixture.Service.Events.Snapshot().Events, e => e.Kind == "hotReload.unconfirmed");
        Assert.Equal(1, fixture.GoCalls);
    }

    [Fact]
    public async Task CancellationAfterGoCannotEnableUnconfirmedHotReload()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        var notification = new Notification();
        using var fixture = new DebuggerIntegrationFixture(true, notification);
        using var cancellation = new CancellationTokenSource();
        fixture.OnGo = fixture.HitTarget;
        var start = fixture.Service.StartAsync(cancellation.Token);
        Assert.False(start.IsCompleted);
        cancellation.Cancel();
#pragma warning disable VSTHRD003 // The assertion observes the locally started mocked operation after cancellation.
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => start);
#pragma warning restore VSTHRD003
        var apply = await fixture.Service.ApplyHotReloadAsync(CancellationToken.None);
        Assert.False(apply.Success);
        Assert.True(notification.Disposed);
        Assert.Equal(1, fixture.GoCalls);
    }

    [Fact]
    public async Task ChangedProcessCannotConfirmTheOriginalStartup()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        var notification = new Notification();
        using var fixture = new DebuggerIntegrationFixture(true, notification);
        fixture.OnGo = fixture.HitTarget;
        var start = fixture.Service.StartAsync(CancellationToken.None);
        fixture.ProcessId++;
        notification.Signal.Notify("NoChanges");
        await start;
        Assert.False((await fixture.Service.ApplyHotReloadAsync(CancellationToken.None)).Success);
        Assert.Equal(1, fixture.GoCalls);
    }

    [Fact]
    public async Task NotificationFailureCannotEnableUnconfirmedHotReload()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        var notification = new Notification();
        using var fixture = new DebuggerIntegrationFixture(true, notification);
        fixture.OnGo = fixture.HitTarget;
        var start = fixture.Service.StartAsync(CancellationToken.None);
        notification.Signal.Fail(new InvalidOperationException("Notification connection was lost"));
        await start;
        Assert.False((await fixture.Service.ApplyHotReloadAsync(CancellationToken.None)).Success);
        Assert.True(notification.Disposed);
        Assert.Equal(1, fixture.GoCalls);
    }

    [Fact]
    public async Task CancellationInsideTheInitialApplyKeepsInitializationUnconfirmed()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        var notification = new Notification();
        using var fixture = new DebuggerIntegrationFixture(true, notification);
        using var cancellation = new CancellationTokenSource();
        fixture.OnGo = fixture.HitTarget;
        fixture.OnBaselineApply = cancellation.Cancel;
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => fixture.Service.StartAsync(cancellation.Token));
        Assert.False((await fixture.Service.ApplyHotReloadAsync(CancellationToken.None)).Success);
        Assert.Equal(1, fixture.BaselineCalls);
    }

    [Fact]
    public async Task NotificationBeforeTheInitialApplyCannotCompleteItsWait()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        var notification = new Notification();
        using var fixture = new DebuggerIntegrationFixture(true, notification);
        fixture.OnGo = () => { fixture.HitTarget(); notification.Signal.Notify("NoChanges"); };
        var start = fixture.Service.StartAsync(CancellationToken.None);
        Assert.False(start.IsCompleted);
        notification.Signal.Notify("NoChanges");
        await start;
        Assert.Equal(1, fixture.BaselineCalls);
    }

    [Fact]
    public async Task StartWaitsForHotReloadToBecomeReadyBeforeTheInitialApply()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        var queries = 0;
        var notification = new Notification();
        using var fixture = new DebuggerIntegrationFixture(true, notification);
        notification.Ready = () =>
        {
            Assert.Equal(0, fixture.BaselineCalls);
            return ++queries >= 3;
        };
        fixture.OnGo = fixture.HitTarget;
        fixture.OnBaselineApply = () => notification.Signal.Notify("NoChanges");
        await fixture.Service.StartAsync(CancellationToken.None);
        Assert.Equal(3, queries);
        Assert.Equal(1, fixture.BaselineCalls);
        Assert.Contains(fixture.Service.Events.Snapshot().Events, e => e.Kind == "hotReload.initialized");
    }

    [Fact]
    public async Task SessionThatEndsBeforeHotReloadIsReadyReturnsWithoutApplyingOrWarning()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        var notification = new Notification();
        using var fixture = new DebuggerIntegrationFixture(true, notification);
        notification.Ready = () => { fixture.EndSession(); return false; };
        fixture.OnGo = fixture.HitTarget;
        var result = await fixture.Service.StartAsync(CancellationToken.None);
        Assert.Equal("dbgDesignMode", result.Mode);
        Assert.Null(result.HotReload);
        Assert.Equal(0, fixture.BaselineCalls);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task OnlyAFullyNativeStartSkipsTheReadinessWait(bool onlyNative)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        var queries = 0;
        var notification = new Notification { Ready = () => ++queries > 3 };
        using var fixture = new DebuggerIntegrationFixture(true, notification);
        fixture.StartupProjects = onlyNative ? new object[] { @"Native\Native.vcxproj" } : new object[] { @"Native\Native.vcxproj", @"App\App.csproj" };
        fixture.OnGo = fixture.HitTarget;
        fixture.OnBaselineApply = () => notification.Signal.Notify("NoChangesFound");
        var result = await fixture.Service.StartAsync(CancellationToken.None);
        Assert.Equal("dbgBreakMode", result.Mode);
        Assert.Null(result.HotReload);
        Assert.Equal(onlyNative ? 1 : 4, queries);
        Assert.Equal(onlyNative ? 0 : 1, fixture.BaselineCalls);
    }

    [Fact]
    public async Task TurnedOffHotReloadIsReportedWithoutWaitingOrApplying()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        var queries = 0;
        var notification = new Notification { TurnedOff = true, Ready = () => { queries++; return false; } };
        using var fixture = new DebuggerIntegrationFixture(true, notification);
        fixture.OnGo = fixture.HitTarget;
        var result = await fixture.Service.StartAsync(CancellationToken.None);
        Assert.Contains("turned off", result.HotReload);
        Assert.InRange(queries, 0, 1);
        Assert.Equal(0, fixture.BaselineCalls);
        var apply = await fixture.Service.ApplyHotReloadAsync(CancellationToken.None);
        Assert.False(apply.Success);
        Assert.Contains("turned off", apply.Message);
        // The next session reads the option again.
        fixture.EndSession();
        notification.TurnedOff = false;
        notification.Ready = () => true;
        fixture.OnBaselineApply = () => notification.Signal.Notify("NoChangesFound");
        Assert.Null((await fixture.Service.StartAsync(CancellationToken.None)).HotReload);
        Assert.Equal(1, fixture.BaselineCalls);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ReadinessIsStillRequiredWhenVisualStudioCannotConfirmTheApply(bool becomesReady)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        var queries = 0;
        var notification = new Notification { CanConfirm = false, Ready = () => ++queries >= 3 && becomesReady };
        using var fixture = new DebuggerIntegrationFixture(true, notification);
        fixture.OnGo = fixture.HitTarget;
        var elapsed = System.Diagnostics.Stopwatch.StartNew();
        var result = await fixture.Service.StartAsync(CancellationToken.None);
        Assert.True(elapsed.Elapsed < TimeSpan.FromSeconds(9), "Nothing can confirm the apply, so its 10 s result wait must be skipped.");
        Assert.True(queries >= 3);
        Assert.Equal(becomesReady ? 1 : 0, fixture.BaselineCalls);
        Assert.Equal(becomesReady, result.HotReload is null);
    }

    [Fact]
    public async Task StartNeverAppliesWhenHotReloadStaysUnready()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        var notification = new Notification { Ready = () => false };
        using var fixture = new DebuggerIntegrationFixture(true, notification);
        fixture.OnGo = fixture.HitTarget;
        var elapsed = System.Diagnostics.Stopwatch.StartNew();
        var result = await fixture.Service.StartAsync(CancellationToken.None);
        Assert.Equal("dbgBreakMode", result.Mode);
        Assert.Contains("restart", result.HotReload);
        Assert.Equal(0, fixture.BaselineCalls);
        Assert.True(elapsed.Elapsed < TimeSpan.FromSeconds(9), "No request was issued, so its 10 s result wait must be skipped.");
        Assert.Contains(fixture.Service.Events.Snapshot().Events, e => e.Kind == "hotReload.unconfirmed");
        var apply = await fixture.Service.ApplyHotReloadAsync(CancellationToken.None);
        Assert.False(apply.Success);
        Assert.Contains("not confirmed", apply.Message);
        Assert.Equal(0, fixture.BaselineCalls);
    }

    [Theory]
    [InlineData("Applied", true)]
    [InlineData("NoChanges", true)]
    [InlineData("ChangesApplied", true)]
    [InlineData("NoChangesFound", true)]
    [InlineData("UpdateFailed", false)]
    [InlineData("PersistentErrors", false)]
    [InlineData("Unavailable", false)]
    public async Task OnlySuccessfulOutcomesOfEitherContractConfirmInitialization(string outcome, bool initialized)
    {
        var signal = new HotReloadInitializationSignal();
        signal.Arm();
        signal.Notify(outcome);
        Assert.Equal(initialized, await HotReloadBaseline.WaitForInitializationAsync(signal.Completed, TimeSpan.FromSeconds(5), CancellationToken.None));
    }

    [Fact]
    public async Task MissingNotificationHasABoundedWait()
    {
        var pending = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        Assert.False(await HotReloadBaseline.WaitForInitializationAsync(pending.Task, TimeSpan.FromMilliseconds(1), CancellationToken.None));
        Assert.False(pending.Task.IsCompleted);
    }

    private sealed class Notification : IHotReloadInitializationNotification
    {
        internal readonly HotReloadInitializationSignal Signal = new();
        internal bool Disposed;
        internal Func<bool?> Ready = () => null;
        internal bool TurnedOff;
        public bool CanConfirm { get; set; } = true;
        public bool? IsReady => Ready();
        public Task<bool> IsTurnedOffAsync(CancellationToken cancellationToken) => Task.FromResult(TurnedOff);
        public Task<bool> Completed => Signal.Completed;
        public void Arm() => Signal.Arm();
        public void Dispose() => Disposed = true;
    }
}
