using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using NetVsMcp.Broker.Analytics;

namespace NetVsMcp.Broker.Services;

/// <summary>Owns the user/channel router lease on a dedicated thread for its entire lifetime.</summary>
public sealed class ExtensionRouterHost : IDisposable
{
    private readonly ManualResetEvent stop = new(false);
    private readonly AutoResetEvent reconfigure = new(false);
    // One for each turn as router: a request that comes while the turn ends must not end the next one.
    private volatile AutoResetEvent handoff = new(false);
    private readonly object changeGate = new();
    private BrokerSettings? rollbackSettings;
    private readonly string mutexName;
    private readonly Func<BrokerRuntime> createRuntime;
    private readonly Thread worker;
    private readonly TaskCompletionSource<bool> completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private volatile BrokerRuntime? runtime;
    private bool disposed;

    public ExtensionRouterHost() : this("Global\\" + BrokerOptions.DefaultPipeName + "-router", CreateRuntime) { }

    internal ExtensionRouterHost(string mutexName, Func<BrokerRuntime> createRuntime)
    {
        this.mutexName = mutexName;
        this.createRuntime = createRuntime;
        worker = new Thread(() =>
        {
            try { Run(); }
            catch (Exception ex) { LastError = ex.Message; Trace.TraceWarning("NetVsMcp ownership worker failed: {0}", ex); Notify(); }
            finally { completion.TrySetResult(true); }
        }) { IsBackground = true, Name = "NetVsMcp router ownership" };
    }

    /// <summary>How long a start or stop of the router may hold the lease once Visual Studio closes.</summary>
    internal TimeSpan ClosingLimit { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>How long the next router waits for this one to save its usage statistics, once nothing listens here.</summary>
    internal TimeSpan SavingLimit { get; set; } = TimeSpan.FromMilliseconds(500);

    public bool IsRouter => runtime?.IsHttpEndpointRunning == true;
    public Task Completion => completion.Task;
    public string? LastError { get; private set; }
    public HttpPortConflictException? PortConflict { get; private set; }
    public event EventHandler? StateChanged;
    public void Start() => worker.Start();

    /// <summary>
    /// Gives the lease up, and never takes it again, once Visual Studio begins to close. The package is disposed only
    /// late in the shutdown: an instance that took the lease before that served nobody and kept it until its process ended.
    /// </summary>
    public void StopWhen(CancellationToken closing) => closing.Register(Dispose);

    private static BrokerRuntime CreateRuntime()
    {
        var services = new ServiceCollection();
        var settings = new BrokerSettingsStore(BrokerOptions.DefaultSettingsFilePath).Load();
        services.AddNetVsMcpBrokerCore(BrokerOptions.LocalDefault.ApplyPersistedSettings(settings) with { RequireRetainedSessionState = true });
        services.AddNetVsMcpBrokerAnalytics(provider => provider.GetRequiredService<BrokerOptions>().AnalyticsDatabaseFilePath);
        // Runtime dependencies are owned by this provider until shutdown.
        var provider = services.BuildServiceProvider();
        try
        {
            var result = provider.GetRequiredService<BrokerRuntime>();
            result.Stopped += (_, _) => provider.Dispose();
            return result;
        }
        catch { provider.Dispose(); throw; }
    }

    private void Run()
    {
        using var mutex = new Mutex(false, mutexName);
        using var process = Process.GetCurrentProcess();
        var preference = new RouterOwnershipPreference(mutexName);
        string? configurationError = null;
        while (!stop.WaitOne(0))
        {
            var owns = false;
            BrokerRuntime? candidate = null;
            try
            {
                try { owns = WaitHandle.WaitAny([stop, mutex]) == 1; }
                catch (AbandonedMutexException) { owns = true; }
                if (!owns || stop.WaitOne(0)) break;
                if (!preference.Allows(process.Id))
                {
                    mutex.ReleaseMutex(); owns = false;
                    stop.WaitOne(100);
                    continue;
                }
                preference.Complete();
                handoff = new AutoResetEvent(false);
                BrokerSettings? rollback = null;
                string? settingsPath = null;
                while (!stop.WaitOne(0))
                {
                    try { candidate = StartRuntime(preference); }
                    catch (Exception ex) when (rollback is not null && settingsPath is not null && !stop.WaitOne(0))
                    {
                        configurationError = "Settings could not be applied; the previous port and directories were restored. " + ex.Message;
                        new BrokerSettingsStore(settingsPath).Update(current => current with
                        {
                            Port = rollback.Port, LogsDirectory = rollback.LogsDirectory, SessionsDirectory = rollback.SessionsDirectory
                        });
                        // Listener teardown can briefly race a same-port rollback.
                        var retryUntil = DateTime.UtcNow.AddSeconds(5);
                        while (true)
                        {
                            try { candidate = StartRuntime(preference); break; }
                            catch when (DateTime.UtcNow < retryUntil && !stop.WaitOne(100)) { }
                        }
                    }
                    rollback = null;
                    candidate.ConfigurationError = configurationError;
                    runtime = candidate;
                    LastError = configurationError;
                    PortConflict = null;
                    Notify();
                    var reason = WaitHandle.WaitAny([stop, reconfigure, handoff]);
                    settingsPath = candidate.Options.EffectiveSettingsFilePath;
                    lock (changeGate) { rollback = rollbackSettings; rollbackSettings = null; }
                    var stopping = candidate;
                    candidate = null;
                    StopRuntime(stopping);
                    runtime = null;
                    if (reason != 1) break;
                    configurationError = null;
                    // Keep the ownership mutex throughout a settings reconnect.
                }
            }
            catch (OperationCanceledException) when (stop.WaitOne(0)) { }
            catch (Exception ex)
            {
                LastError = ex.Message;
                PortConflict = ex as HttpPortConflictException;
                Trace.TraceWarning("NetVsMcp router startup failed: {0}", ex);
                Notify();
            }
            finally
            {
                // Release ownership only after the listener and requests have stopped.
                if (candidate is not null)
                {
                    try { StopRuntime(candidate); }
                    catch (Exception ex) { Trace.TraceWarning("NetVsMcp router shutdown failed: {0}", ex); }
                }
                runtime = null;
                if (owns) mutex.ReleaseMutex();
                Notify();
            }
            if (stop.WaitOne(TimeSpan.FromSeconds(2))) break;
        }
    }

    private BrokerRuntime StartRuntime(RouterOwnershipPreference preference)
    {
        var starting = Task.Run(() => CreateAndStart(preference));
        if (EndsUnlessClosing(starting)) return starting.GetAwaiter().GetResult();
        _ = starting.ContinueWith(late => late.Result.StopAsync(), CancellationToken.None,
            TaskContinuationOptions.OnlyOnRanToCompletion, TaskScheduler.Default);
        throw new OperationCanceledException("Visual Studio closed while the router was starting.");
    }

    private void StopRuntime(BrokerRuntime stopping)
    {
        var stopped = Task.Run(stopping.StopAsync);
        if (!EndsUnlessClosing(Task.WhenAny(stopped, SavingTakesTooLongAsync(stopping))))
            Trace.TraceWarning("NetVsMcp gave the router up before all of its requests ended, because Visual Studio closes.");
        else if (stopped.IsCompleted) stopped.GetAwaiter().GetResult();
        else
        {
            Trace.TraceInformation("NetVsMcp gave the router up while its usage statistics are still being saved.");
            _ = stopped.ContinueWith(late => Trace.TraceWarning("NetVsMcp router shutdown failed: {0}", late.Exception),
                CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted, TaskScheduler.Default);
        }
    }

    /// <summary>
    /// A slow disk or a locked database can hold the statistics up for seconds. The next router can work meanwhile:
    /// the database is shared between processes, and nothing else is written after the listeners stopped.
    /// </summary>
    private async Task SavingTakesTooLongAsync(BrokerRuntime stopping)
    {
        await stopping.ListenersStopped.ConfigureAwait(false);
        await Task.Delay(SavingLimit).ConfigureAwait(false);
    }

    /// <summary>
    /// Waits for the work, but only for a limited time once Visual Studio closes. The work can then depend on a UI
    /// thread that never answers again, and the next instance must not wait for that.
    /// </summary>
    private bool EndsUnlessClosing(Task work)
    {
        var ended = ((IAsyncResult)work).AsyncWaitHandle;
        return WaitHandle.WaitAny([ended, stop]) == 0 || ended.WaitOne(ClosingLimit);
    }

    private BrokerRuntime CreateAndStart(RouterOwnershipPreference preference)
    {
        var next = createRuntime();
        var handoffOfThisTurn = handoff;
        next.RestartRequested = previous =>
        {
            lock (changeGate) rollbackSettings ??= previous;
            SignalAfterReply(reconfigure);
        };
        next.HandoffRequested = target =>
        {
            if (stop.WaitOne(0)) return false;
            lock (changeGate) preference.Request(target);
            SignalAfterReply(handoffOfThisTurn);
            return true;
        };
        try { next.StartAsync(CancellationToken.None).GetAwaiter().GetResult(); return next; }
        catch
        {
            try { next.StopAsync().GetAwaiter().GetResult(); } catch (Exception ex) { Trace.TraceWarning("Router startup cleanup: {0}", ex); }
            throw;
        }
    }

    private void SignalAfterReply(EventWaitHandle signal)
    {
        // Let the management reply leave the pipe before closing that runtime.
        _ = Task.Run(async () => { await Task.Delay(250).ConfigureAwait(false); if (!stop.WaitOne(0)) signal.Set(); });
    }

    private void Notify()
    {
        try { StateChanged?.Invoke(this, EventArgs.Empty); }
        catch (Exception ex) { Trace.TraceWarning("NetVsMcp router observer failed: {0}", ex); }
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        stop.Set();
        // VS disposal must not wait for UI-thread operations dispatched by an active request.
        // The background owner retains the mutex until asynchronous cleanup finishes.
    }
}
