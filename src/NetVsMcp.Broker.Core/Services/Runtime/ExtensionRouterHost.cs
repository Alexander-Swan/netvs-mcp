using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using NetVsMcp.Broker.Analytics;

namespace NetVsMcp.Broker.Services;

/// <summary>Owns the user/channel router lease on a dedicated thread for its entire lifetime.</summary>
public sealed class ExtensionRouterHost : IDisposable
{
    private readonly ManualResetEvent stop = new(false);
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

    public bool IsRouter => runtime?.IsHttpEndpointRunning == true;
    public Task Completion => completion.Task;
    public string? LastError { get; private set; }
    public event EventHandler? StateChanged;
    public void Start() => worker.Start();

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
        while (!stop.WaitOne(0))
        {
            var owns = false;
            BrokerRuntime? candidate = null;
            try
            {
                try { owns = WaitHandle.WaitAny([stop, mutex]) == 1; }
                catch (AbandonedMutexException) { owns = true; }
                if (!owns || stop.WaitOne(0)) break;
                candidate = createRuntime();
                candidate.StartAsync(CancellationToken.None).GetAwaiter().GetResult();
                runtime = candidate;
                LastError = null;
                Notify();
                stop.WaitOne();
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                Trace.TraceWarning("NetVsMcp router startup failed: {0}", ex);
                Notify();
            }
            finally
            {
                // Release ownership only after the listener, requests and persistence have stopped.
                if (candidate is not null)
                {
                    try { candidate.StopAsync().GetAwaiter().GetResult(); }
                    catch (Exception ex) { Trace.TraceWarning("NetVsMcp router shutdown failed: {0}", ex); }
                }
                runtime = null;
                if (owns) mutex.ReleaseMutex();
                Notify();
            }
            if (stop.WaitOne(TimeSpan.FromSeconds(2))) break;
        }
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
