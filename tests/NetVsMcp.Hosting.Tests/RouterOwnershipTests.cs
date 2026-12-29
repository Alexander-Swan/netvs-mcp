using System.IO.Pipes;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using Microsoft.Extensions.DependencyInjection;
using NetVsMcp.Broker.Services;
using NetVsMcp.Contracts.Debugging;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Sessions;
using StreamJsonRpc;

namespace NetVsMcp.Hosting.Tests;

public sealed class RouterOwnershipTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ExtensionRouterRequiresRetainedStateBeforeRegistering(bool supportsState)
    {
        var options = CreateOptions() with { RequireRetainedSessionState = true };
        var runtime = new BrokerRuntime(options, new SessionRegistry());
        await runtime.StartAsync(default);
        try
        {
            using var pipe = new NamedPipeClientStream(".", options.PipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
            await pipe.ConnectAsync(5000);
            using var rpc = new JsonRpc(pipe);
            if (supportsState) rpc.AddLocalRpcTarget(new RetainedTarget());
            rpc.StartListening();
            var registration = new NetVsMcp.Contracts.Sessions.VsSessionRegistration("test-session", 1234, "18.0", "Community",
                null, null, null, NetVsMcp.Contracts.Debugging.DebuggerMode.Design, false, []);
            var result = await rpc.InvokeAsync<NetVsMcp.Contracts.Protocol.ToolResponse>("RegisterAsync", registration);
            Assert.Equal(supportsState, result.Success);
            Assert.Equal(supportsState ? 1 : 0, runtime.Sessions.ListSessions().Count);
        }
        finally { await runtime.StopAsync(); }
    }

    private sealed class RetainedTarget
    {
        public Task<NetVsMcp.Contracts.Sessions.SessionAutomationControl> SessionAutomationControlAsync(bool? paused, CancellationToken token) =>
            Task.FromResult(new NetVsMcp.Contracts.Sessions.SessionAutomationControl("test-session", paused ?? false, null));
    }

    [Fact]
    public async Task ManagementSettingsRoundTripThroughOwnerPipe()
    {
        var options = CreateOptions();
        var runtime = new BrokerRuntime(options, new SessionRegistry());
        await runtime.StartAsync(default);
        try
        {
            using var pipe = new NamedPipeClientStream(".", options.PipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
            await pipe.ConnectAsync(5000);
            using var rpc = new JsonRpc(pipe);
            var owner = rpc.Attach<IRouterManagementRpc>();
            rpc.StartListening();
            var original = await owner.GetRouterManagementAsync(default);
            Assert.Equal(options.EffectiveLogsDirectory, original.CurrentLogsDirectory);
            Assert.Equal(options.EffectiveSessionsDirectory, original.CurrentSessionsDirectory);
            var updated = await owner.UpdateRouterSettingsAsync(original.Generation, original.Revision,
                original.Settings with { UsageAnalyticsEnabled = true, LogsDirectory = Path.Combine(options.EffectiveLogsDirectory, "pending") }, default);
            Assert.True(updated.Settings.UsageAnalyticsEnabled);
            Assert.Equal(original.CurrentLogsDirectory, updated.CurrentLogsDirectory);
            Assert.NotEqual(updated.Settings.LogsDirectory, updated.CurrentLogsDirectory);
            Assert.Equal(original.Revision + 1, updated.Revision);
            var status = await owner.GetRouterStatusAsync(default);
            Assert.Equal(options.McpEndpoint, status.McpEndpoint);
            await Assert.ThrowsAnyAsync<RemoteRpcException>(() => owner.UpdateRouterSettingsAsync(original.Generation,
                original.Revision, original.Settings, default));
        }
        finally { await runtime.StopAsync(); }
    }

    [Fact]
    public async Task OnlyOneHostWritesSharedStateAndFollowerTakesOverOnSameEndpoint()
    {
        var options = CreateOptions();
        var mutex = "Local\\netvs-test-" + Guid.NewGuid().ToString("N");
        var creations = 0;
        BrokerRuntime Create() { Interlocked.Increment(ref creations); return new(options, new SessionRegistry()); }
        using var first = new ExtensionRouterHost(mutex, Create);
        using var second = new ExtensionRouterHost(mutex, Create);
        first.Start();
        await UntilAsync(() => first.IsRouter);
        var attemptsBeforeFollower = Volatile.Read(ref creations);
        second.Start();
        await Task.Delay(100);
        Assert.False(second.IsRouter);
        Assert.Equal(attemptsBeforeFollower, Volatile.Read(ref creations));
        first.Dispose();
        await UntilAsync(() => second.IsRouter);
        Assert.False(first.IsRouter);
        Assert.True(Volatile.Read(ref creations) > attemptsBeforeFollower);
        second.Dispose();
        await UntilAsync(() => !second.IsRouter);
    }

    [Fact]
    public async Task AClosingFollowerLeavesTheRouterToTheNextInstance()
    {
        var options = CreateOptions();
        var mutex = "Local\\netvs-test-" + Guid.NewGuid().ToString("N");
        BrokerRuntime Create() => new(options, new SessionRegistry());
        using var closing = new CancellationTokenSource();
        using var router = new ExtensionRouterHost(mutex, Create);
        using var follower = new ExtensionRouterHost(mutex, Create);
        using var next = new ExtensionRouterHost(mutex, Create);
        var followerWasRouter = false;
        follower.StateChanged += (_, _) => followerWasRouter |= follower.IsRouter;
        follower.StopWhen(closing.Token);
        router.Start();
        await UntilAsync(() => router.IsRouter);
        follower.Start();
        next.Start();

        closing.Cancel();
        await UntilAsync(() => follower.Completion.IsCompleted);
        router.Dispose();

        await UntilAsync(() => next.IsRouter);
        Assert.False(followerWasRouter);
    }

    [Fact]
    public async Task ARouterThatBeginsToCloseHandsOver()
    {
        var options = CreateOptions();
        var mutex = "Local\\netvs-test-" + Guid.NewGuid().ToString("N");
        BrokerRuntime Create() => new(options, new SessionRegistry());
        using var closing = new CancellationTokenSource();
        using var router = new ExtensionRouterHost(mutex, Create);
        using var next = new ExtensionRouterHost(mutex, Create);
        router.StopWhen(closing.Token);
        router.Start();
        await UntilAsync(() => router.IsRouter);
        next.Start();

        closing.Cancel();

        await UntilAsync(() => next.IsRouter);
        Assert.False(router.IsRouter);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AClosingInstanceGivesTheRouterUpEvenWhenItsWorkHangs(bool hangsInStart)
    {
        var options = CreateOptions();
        var mutex = "Local\\netvs-test-" + Guid.NewGuid().ToString("N");
        using var release = new ManualResetEventSlim();
        using var entered = new ManualResetEventSlim();
        void Hang() { entered.Set(); release.Wait(); }
        BrokerRuntime CreateHanging()
        {
            if (hangsInStart) Hang();
            var runtime = new BrokerRuntime(options, new SessionRegistry());
            runtime.Stopped += (_, _) => { if (!hangsInStart) Hang(); };
            return runtime;
        }
        using var closing = new ExtensionRouterHost(mutex, CreateHanging) { ClosingLimit = TimeSpan.FromMilliseconds(200) };
        using var next = new ExtensionRouterHost(mutex, () => new(options, new SessionRegistry()));
        closing.Start();
        await UntilAsync(() => hangsInStart ? entered.IsSet : closing.IsRouter);
        next.Start();

        closing.Dispose();

        try { await UntilAsync(() => next.IsRouter); }
        finally { release.Set(); }
        Assert.False(closing.IsRouter);
    }

    [Fact]
    public async Task AbandonedMutexDoesNotPreventRouterRecovery()
    {
        var options = CreateOptions();
        var name = "Local\\netvs-test-" + Guid.NewGuid().ToString("N");
        using var lease = new Mutex(false, name);
        var crashed = new Thread(() => lease.WaitOne());
        crashed.Start();
        crashed.Join();
        using var host = new ExtensionRouterHost(name, () => new(options, new SessionRegistry()));
        host.Start();
        await UntilAsync(() => host.IsRouter);
        host.Dispose();
        await UntilAsync(() => !host.IsRouter);
    }

    [Fact]
    public async Task SettingsRejectUpdatesFromEarlierRouterGeneration()
    {
        var options = CreateOptions();
        var store = new BrokerSettingsStore(options.EffectiveSettingsFilePath);
        var runtime = new BrokerRuntime(options, new SessionRegistry());
        var first = new RouterManagementService(runtime, store);
        var original = await first.GetRouterManagementAsync(default);
        await first.UpdateRouterSettingsAsync(original.Generation, original.Revision, original.Settings with { UsageAnalyticsEnabled = true }, default);
        await Assert.ThrowsAsync<InvalidOperationException>(() => first.UpdateRouterSettingsAsync(original.Generation, original.Revision, original.Settings, default));
        var successor = new RouterManagementService(runtime, store);
        await Assert.ThrowsAsync<InvalidOperationException>(() => successor.UpdateRouterSettingsAsync(original.Generation, original.Revision, original.Settings, default));
        Assert.True(store.Load().UsageAnalyticsEnabled);
    }

    [Fact]
    public async Task FirstInstallClaimHasOneWinnerAndPersistsOnlyAfterWindowWasShown()
    {
        var options = CreateOptions();
        var store = new BrokerSettingsStore(options.EffectiveSettingsFilePath);
        var runtime = new BrokerRuntime(options, new SessionRegistry());
        var service = new RouterManagementService(runtime, store);
        var before = await service.GetRouterManagementAsync(default);
        var claims = await Task.WhenAll(Enumerable.Range(0, 5).Select(i => Task.Run(async () =>
            (Id: i.ToString(), Claim: await service.TryBeginRouterOnboardingAsync(i.ToString(), default)))));
        var winner = Assert.Single(claims, claim => claim.Claim == RouterOnboardingClaim.Claimed);
        Assert.Equal(4, claims.Count(claim => claim.Claim == RouterOnboardingClaim.Busy));
        Assert.False(store.Load().HasOnboarded);
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CompleteRouterOnboardingAsync("other", true, default));
        await service.CompleteRouterOnboardingAsync(winner.Id, false, default);
        Assert.Equal(RouterOnboardingClaim.Claimed, await service.TryBeginRouterOnboardingAsync("retry", default));
        await service.CompleteRouterOnboardingAsync("retry", true, default);
        Assert.True(store.Load().HasOnboarded);
        var successor = new RouterManagementService(runtime, store);
        Assert.Equal(RouterOnboardingClaim.Completed, await successor.TryBeginRouterOnboardingAsync("restart", default));
        await service.UpdateRouterSettingsAsync(before.Generation, before.Revision, before.Settings, default);
        Assert.True(store.Load().HasOnboarded); // An older form cannot reset the internal flag.
    }

    [Fact]
    public async Task RouterTakeoverReleasesUnfinishedOnboardingClaim()
    {
        var options = CreateOptions();
        var store = new BrokerSettingsStore(options.EffectiveSettingsFilePath);
        var runtime = new BrokerRuntime(options, new SessionRegistry());
        var first = new RouterManagementService(runtime, store);
        Assert.Equal(RouterOnboardingClaim.Claimed, await first.TryBeginRouterOnboardingAsync("departing", default));
        var successor = new RouterManagementService(runtime, store);
        Assert.Equal(RouterOnboardingClaim.Claimed, await successor.TryBeginRouterOnboardingAsync("survivor", default));
    }

    [Fact]
    public async Task LiveSettingsReconnectWithoutLosingOwnershipAndRejectOrRollbackInvalidChanges()
    {
        var options = CreateOptions();
        var store = new BrokerSettingsStore(options.EffectiveSettingsFilePath);
        BrokerRuntime? current = null;
        var failPort = 0;
        using var host = new ExtensionRouterHost("Local\\live-settings-" + Guid.NewGuid().ToString("N"), () =>
        {
            var configured = options.ApplyPersistedSettings(store.Load());
            if (configured.Port == failPort) throw new InvalidOperationException("Simulated listener startup failure.");
            return current = new BrokerRuntime(configured, new SessionRegistry());
        });
        host.Start();
        await UntilAsync(() => host.IsRouter);
        try
        {
            var service = new RouterManagementService(current!, store);
            var original = await service.GetRouterManagementAsync(default);
            var port = CreateOptions().Port;
            var settings = original.Settings with
            {
                Port = port, LogsDirectory = Path.Combine(options.EffectiveLogsDirectory, "live-logs"),
                SessionsDirectory = Path.Combine(options.EffectiveLogsDirectory, "live-sessions")
            };
            var reply = await service.UpdateRouterSettingsAsync(original.Generation, original.Revision, settings, default);
            Assert.True(reply.ApplyingSettings);
            await UntilAsync(() => host.IsRouter && current!.CurrentPort == port && !current.ApplyingSettings);
            Assert.Equal(settings.LogsDirectory, current!.CurrentLogsDirectory);
            Assert.Equal(settings.SessionsDirectory, current.CurrentSessionsDirectory);
            service = new RouterManagementService(current, store);
            var running = await service.GetRouterManagementAsync(default);
            var busy = new TcpListener(IPAddress.Loopback, 0); busy.Start();
            try
            {
                await Assert.ThrowsAsync<SocketException>(() => service.UpdateRouterSettingsAsync(running.Generation, running.Revision,
                    running.Settings with { Port = ((IPEndPoint)busy.LocalEndpoint).Port }, default));
            }
            finally { busy.Stop(); }
            Assert.Equal(port, store.Load().Port);
            failPort = CreateOptions().Port;
            await service.UpdateRouterSettingsAsync(running.Generation, running.Revision, running.Settings with { Port = failPort }, default);
            try { await UntilAsync(() => host.IsRouter && current!.ConfigurationError is not null); }
            catch (Exception ex) { throw new InvalidOperationException($"Rollback failed: {host.LastError}; stored={store.Load().Port}; current={current!.CurrentPort}", ex); }
            Assert.Equal(port, current!.CurrentPort);
            Assert.Equal(port, store.Load().Port);
            Assert.Contains("restored", current.ConfigurationError);
        }
        finally { host.Dispose(); await host.Completion; }
    }

    [Fact]
    public async Task OccupiedPortReportsActionableFailureAndRecoversWithoutRestart()
    {
        var options = CreateOptions();
        var blocker = new TcpListener(IPAddress.Loopback, options.Port);
        blocker.Start();
        using var host = new ExtensionRouterHost("Local\\netvs-port-test-" + Guid.NewGuid().ToString("N"),
            () => new BrokerRuntime(options, new SessionRegistry()));
        try
        {
            host.Start();
            await UntilAsync(() => host.PortConflict is not null);
            Assert.False(host.IsRouter);
            Assert.Equal(options.Port, host.PortConflict!.Port);
            Assert.Contains("standalone NetVsMcp broker", host.LastError);
            Assert.Contains("retry automatically", host.LastError);
            blocker.Stop();
            await UntilAsync(() => host.IsRouter);
            Assert.Null(host.PortConflict);
            Assert.Null(host.LastError);
            using var client = new HttpClient();
            Assert.Contains("running", await client.GetStringAsync($"http://127.0.0.1:{options.Port}/health"));
        }
        finally { blocker.Stop(); host.Dispose(); await host.Completion; }
    }

    [Fact]
    public async Task AHandoffDoesNotWaitForTheUsageStatistics()
    {
        var options = CreateOptions();
        new BrokerSettingsStore(options.EffectiveSettingsFilePath).Update(settings =>
            settings with { UsageAnalyticsEnabled = true, UsageAnalyticsRetentionDays = 30 });
        var mutex = "Local\\netvs-test-" + Guid.NewGuid().ToString("N");
        using var statistics = new BlockedStatistics();
        BrokerRuntime? current = null;
        BrokerRuntime CreateWithBlockedStatistics()
        {
            var services = new ServiceCollection();
            services.AddNetVsMcpBrokerCore(options);
            services.AddSingleton<IToolUsageAnalyticsService>(statistics);
            return current = services.BuildServiceProvider().GetRequiredService<BrokerRuntime>();
        }
        using var previous = new ExtensionRouterHost(mutex, CreateWithBlockedStatistics);
        using var next = new ExtensionRouterHost(mutex, () => new(options, new SessionRegistry()));
        previous.Start();
        await UntilAsync(() => previous.IsRouter && statistics.Entered.IsSet);
        next.Start();
        using var process = System.Diagnostics.Process.GetCurrentProcess();

        Assert.True(current!.HandoffRequested!(process.Id));

        try { await UntilAsync(() => next.IsRouter); }
        finally { statistics.Release.Set(); }
        Assert.False(previous.IsRouter);
    }

    /// <summary>A database that another program has locked.</summary>
    private sealed class BlockedStatistics : IToolUsageAnalyticsService, IDisposable
    {
        public ManualResetEventSlim Entered { get; } = new();
        public ManualResetEventSlim Release { get; } = new();
        public string DatabasePath => "test";
        public void Record(ToolUsageRecord record) { }
        public NetVsMcp.Contracts.Analytics.ToolUsageSummaryResult Query(
            NetVsMcp.Contracts.Analytics.ToolUsageSummaryQuery query, bool analyticsEnabled, int? retentionDays) =>
            throw new NotSupportedException();
        public int PruneOldBuckets(int retentionDays, DateTimeOffset? now = null)
        {
            Entered.Set();
            Release.Wait();
            return 0;
        }
        // The waiting cleanup may still use the events.
        public void Dispose() => Release.Set();
    }

    [Fact]
    public async Task ASecondHandoffRequestDoesNotEndTheNextTurnAsRouter()
    {
        var options = CreateOptions();
        var mutex = "Local\\netvs-test-" + Guid.NewGuid().ToString("N");
        var starts = 0;
        BrokerRuntime? current = null;
        BrokerRuntime CountStarts()
        {
            starts++;
            return current = new BrokerRuntime(options, new SessionRegistry());
        }
        using var first = new ExtensionRouterHost(mutex, CountStarts);
        using var second = new ExtensionRouterHost(mutex, () => new(options, new SessionRegistry()));
        first.Start();
        await UntilAsync(() => first.IsRouter);
        second.Start();
        using var process = System.Diagnostics.Process.GetCurrentProcess();

        // The second request takes effect when the first one has already ended the router.
        Assert.True(current!.HandoffRequested!(process.Id));
        await Task.Delay(100);
        Assert.True(current.HandoffRequested!(process.Id));
        await UntilAsync(() => second.IsRouter);
        second.Dispose();
        await second.Completion;
        await UntilAsync(() => first.IsRouter);
        await Task.Delay(500);

        Assert.True(first.IsRouter);
        Assert.Equal(2, starts);
    }

    [Fact]
    public async Task InstancesThatWaitForTheNextRouterAllConnectWhenItStarts()
    {
        var options = CreateOptions();
        using var stop = new CancellationTokenSource();
        var pipes = Enumerable.Range(0, 6)
            .Select(_ => new NamedPipeClientStream(".", options.PipeName, PipeDirection.InOut, PipeOptions.Asynchronous))
            .ToArray();
        // With a token that can be canceled, .NET Framework gives up on a pipe that stays busy for 50 ms.
        var connecting = pipes.Select(pipe => pipe.ConnectAsync(10_000, stop.Token)).ToArray();
        var runtime = new BrokerRuntime(options, new SessionRegistry());
        await runtime.StartAsync(default);
        try { await Task.WhenAll(connecting); }
        finally
        {
            foreach (var pipe in pipes) pipe.Dispose();
            await runtime.StopAsync();
        }
    }

    [Fact]
    public async Task ConnectionsThatAreDroppedAtOnceDoNotEndRegistration()
    {
        var options = CreateOptions();
        var runtime = new BrokerRuntime(options, new SessionRegistry());
        await runtime.StartAsync(default);
        try
        {
            // Some of them leave before the router begins to wait on the pipe they connected to.
            await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Task.Run(() =>
            {
                for (var i = 0; i < 250; i++)
                {
                    using var dropped = new NamedPipeClientStream(".", options.PipeName, PipeDirection.InOut);
                    dropped.Connect(5000);
                }
            })));

            using var pipe = new NamedPipeClientStream(".", options.PipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
            await pipe.ConnectAsync(5000);
            using var rpc = new JsonRpc(pipe);
            var owner = rpc.Attach<IRouterManagementRpc>();
            rpc.StartListening();
            Assert.NotNull(await owner.GetRouterManagementAsync(default));
        }
        finally { await runtime.StopAsync(); }
    }

    [Fact]
    public async Task SeveralRegistrationPipesAreOpenAtOnce()
    {
        var options = CreateOptions();
        var runtime = new BrokerRuntime(options, new SessionRegistry());
        await runtime.StartAsync(default);
        try
        {
            using var pipe = new NamedPipeClientStream(".", options.PipeName, PipeDirection.InOut);
            pipe.Connect(5000);
            Assert.True(GetNamedPipeHandleState(pipe.SafePipeHandle, IntPtr.Zero, out var open, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 0));
            // With only one, instances that connect at the same moment find it busy, and .NET Framework gives up after 50 ms.
            Assert.True(open > 6, $"{open} pipes are open.");
        }
        finally { await runtime.StopAsync(); }
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetNamedPipeHandleState(Microsoft.Win32.SafeHandles.SafePipeHandle pipe, IntPtr state,
        out uint instances, IntPtr collectionCount, IntPtr collectTimeout, IntPtr userName, uint userNameSize);

    private static BrokerOptions CreateOptions()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        var root = Path.Combine(Path.GetTempPath(), "NetVsMcp.Hosting.Tests", Guid.NewGuid().ToString("N"));
        return new($"http://127.0.0.1:{port}/mcp", "netvs-test-" + Guid.NewGuid().ToString("N"),
            LogsDirectory: root, SessionsDirectory: Path.Combine(root, "Sessions"), SettingsFilePath: Path.Combine(root, "settings.json"));
    }

    private static async Task UntilAsync(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(15);
        while (!condition())
        { Assert.True(DateTime.UtcNow < deadline, "Router did not reach the expected state."); await Task.Delay(25); }
    }
}
