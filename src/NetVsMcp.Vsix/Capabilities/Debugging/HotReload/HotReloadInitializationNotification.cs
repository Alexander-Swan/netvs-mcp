using System;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.ComponentModelHost;
using Microsoft.VisualStudio.Shell;

namespace NetVsMcp.Vsix.Capabilities.Debugging.HotReload;

internal interface IHotReloadInitializationNotification : IDisposable
{
    Task<bool> Completed { get; }
    /// <summary>Whether this VS reports apply results, so that <see cref="Completed"/> can complete.</summary>
    bool CanConfirm { get; }
    /// <summary>Whether VS can accept an apply request now; null when this VS does not say.</summary>
    bool? IsReady { get; }
    /// <summary>Whether the user turned Hot Reload off for debugging; false when this VS does not say.</summary>
    Task<bool> IsTurnedOffAsync(CancellationToken cancellationToken);
    void Arm();
}

internal sealed class HotReloadInitializationSignal
{
    private readonly object gate = new();
    private TaskCompletionSource<bool> completed = NewSignal();
    private bool armed;
    private static TaskCompletionSource<bool> NewSignal() => new(TaskCreationOptions.RunContinuationsAsynchronously);
#pragma warning disable VSTHRD003 // The task is completed by an event observer, not by a joinable VS operation.
    internal Task<bool> Completed { get { lock (gate) return completed.Task; } }
#pragma warning restore VSTHRD003
    internal void Arm() { lock (gate) { completed = NewSignal(); armed = true; } }
    internal void Notify(string result)
    {
        lock (gate)
            if (armed) completed.TrySetResult(IsInitialized(result));
    }
    // HotReloadResult names, then the ApplyChangesOutcome names that replaced them.
    private static bool IsInitialized(string result) => result is "Applied" or "NoChanges" or "ChangesApplied" or "NoChangesFound";
    internal void Fail(Exception exception) { lock (gate) if (armed) completed.TrySetException(exception); }
}

// VS owns this public notification contract. Older SDK packages do not expose it;
// qualify the known public shape rather than shipping or privately binding VS binaries.
internal sealed class HotReloadInitializationNotification : IHotReloadInitializationNotification
{
    // VS registers this assembly's location by strong name and redirects every earlier version to its own.
    private const string HotReloadComponents =
        "Microsoft.VisualStudio.HotReload.Components, Version=17.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35";
    private readonly HotReloadInitializationSignal signal = new();
    private IDisposable? subscription;
    private Func<bool>? isActive;
    private Func<CancellationToken, ValueTask<bool>>? isEnabled;
    public bool CanConfirm => subscription is not null;
    public bool? IsReady => isActive?.Invoke();
    public Task<bool> Completed => signal.Completed;
    public void Arm() => signal.Arm();

    internal static async Task<IHotReloadInitializationNotification?> TrySubscribeAsync(CancellationToken cancellationToken, Action<string>? unavailable = null)
    {
        HotReloadInitializationNotification? result = null;
        IHotReloadInitializationNotification? Unavailable(string reason) { unavailable?.Invoke(reason); return null; }
        try
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
            var components = await AsyncServiceProvider.GlobalProvider.GetServiceAsync(typeof(SComponentModel)) as IComponentModel;
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
            if (components is null) return Unavailable("components");
            // Each capability is independent: losing one must not lose the others.
            result = new HotReloadInitializationNotification { isActive = FindActiveState(components), isEnabled = FindOption(components) };
            if (result.isActive is null) unavailable?.Invoke("activeState"); // Older VS: rely on command availability alone.
            if (result.isEnabled is null) unavailable?.Invoke("option");
            // VS 18.13 still defines the notification service but no longer exports it; its event source replaces it.
            var reason = await ReasonAsync(() => result.SubscribeToServiceAsync(components, cancellationToken));
            if (reason is not null && await ReasonAsync(() => Task.FromResult(result.SubscribeToEventSource(components))) is { } other)
                unavailable?.Invoke(reason + "." + other);
            return result;
        }
        catch (OperationCanceledException) { result?.Dispose(); throw; }
        catch (Exception ex) when (IsUnavailable(ex)) { result?.Dispose(); return Unavailable(ex.GetType().Name); }
    }

    private static bool IsUnavailable(Exception ex) => ex is ArgumentException or InvalidOperationException or System.IO.IOException or
        BadImageFormatException or System.Runtime.InteropServices.COMException or TargetInvocationException or TypeLoadException or MissingMemberException;

    private static async Task<string?> ReasonAsync(Func<Task<string?>> subscribe)
    {
        try { return await subscribe(); }
        catch (Exception ex) when (ex is not OperationCanceledException && IsUnavailable(ex))
        {
            System.Diagnostics.Trace.WriteLine("NetVsMcp: Hot Reload apply notification unavailable: " + ex.Message);
            return ex.GetType().Name;
        }
    }

    public async Task<bool> IsTurnedOffAsync(CancellationToken cancellationToken)
    {
        if (isEnabled is null) return false;
        try { return !await isEnabled(cancellationToken); }
        catch (Exception ex) when (ex is not OperationCanceledException && IsUnavailable(ex)) { return false; }
    }

    private static Func<CancellationToken, ValueTask<bool>>? FindOption(IComponentModel components)
    {
        try
        {
            var contract = Assembly.Load("Microsoft.VisualStudio.Debugger.Contracts")
                .GetType("Microsoft.VisualStudio.Debugger.UI.Interfaces.HotReload.IHotReloadOptionService");
            var method = contract?.GetMethod("IsHotReloadEnabledAsync", new[] { typeof(bool), typeof(CancellationToken) });
            if (contract?.IsPublic != true || method?.ReturnType != typeof(ValueTask<bool>)) return null;
            var service = GetExport(components, contract);
            return service is null ? null : ct => (ValueTask<bool>)method.Invoke(service, new object[] { true /* whileDebugging */, ct });
        }
        catch (Exception ex) when (IsUnavailable(ex))
        {
            System.Diagnostics.Trace.WriteLine("NetVsMcp: Hot Reload option unavailable: " + ex.Message);
            return null;
        }
    }

    // Both return null once subscribed, otherwise the reason this VS cannot provide the notification.
    private async Task<string?> SubscribeToServiceAsync(IComponentModel components, CancellationToken cancellationToken)
    {
        var assembly = Assembly.Load("Microsoft.VisualStudio.Debugger.Contracts");
        var contract = assembly.GetType("Microsoft.VisualStudio.Debugger.Contracts.HotReload.IHotReloadApplyChangesNotificationService");
        var notification = assembly.GetType("Microsoft.VisualStudio.Debugger.Contracts.HotReload.HotReloadApplyChangesResult");
        var resultProperty = notification?.GetProperty("Result");
        if (contract?.IsPublic != true || notification?.IsPublic != true || resultProperty?.PropertyType.IsEnum != true ||
            !Enum.GetNames(resultProperty.PropertyType).Contains("NoChanges") || !Enum.GetNames(resultProperty.PropertyType).Contains("Applied"))
            return "contractShape";
        var subscribe = contract.GetMethod("SubscribeAsync", new[] { typeof(IObserver<>).MakeGenericType(notification), typeof(CancellationToken) });
        if (subscribe?.ReturnType != typeof(ValueTask<IDisposable>)) return "subscriptionShape";
        var service = GetExport(components, contract);
        if (service is null) return "service";
        var observer = Activator.CreateInstance(typeof(Observer<>).MakeGenericType(notification), signal)!;
        subscription = await (ValueTask<IDisposable>)subscribe.Invoke(service, new[] { observer, (object)cancellationToken })!;
        return null;
    }

    private string? SubscribeToEventSource(IComponentModel components)
    {
        var assembly = Assembly.Load(HotReloadComponents);
        var contract = assembly.GetType("Microsoft.VisualStudio.HotReload.IHotReloadEventSource");
        var notification = assembly.GetType("Microsoft.VisualStudio.HotReload.ApplyChangesOperationResult");
        var outcome = notification?.GetProperty("Outcome");
        if (contract?.IsPublic != true || notification?.IsPublic != true || outcome?.PropertyType.IsEnum != true ||
            !Enum.GetNames(outcome.PropertyType).Contains("NoChangesFound") || !Enum.GetNames(outcome.PropertyType).Contains("ChangesApplied"))
            return "eventSourceShape";
        var handler = typeof(Func<,,>).MakeGenericType(notification, typeof(CancellationToken), typeof(ValueTask));
        var subscribe = contract.GetMethod("OnApplyChangesCompleted", new[] { handler });
        if (subscribe?.ReturnType != typeof(IDisposable)) return "eventSubscriptionShape";
        var source = GetExport(components, contract);
        if (source is null) return "eventSource";
        var target = Activator.CreateInstance(typeof(CompletedHandler<>).MakeGenericType(notification), signal)!;
        subscription = (IDisposable)subscribe.Invoke(source, new object[] { Delegate.CreateDelegate(handler, target, "OnCompletedAsync") })!;
        return null;
    }

    // GetService throws when nothing exports the contract.
    private static object? GetExport(IComponentModel components, Type contract)
    {
        try { return typeof(IComponentModel).GetMethod("GetService")!.MakeGenericMethod(contract).Invoke(components, null); }
        catch (TargetInvocationException ex)
        {
            System.Diagnostics.Trace.WriteLine($"NetVsMcp: {contract.Name} is not exported: {ex.InnerException?.Message}");
            return null;
        }
    }

    // Debug.ApplyCodeChanges is enabled as soon as the process runs, but until a code update provider has
    // registered for the session VS fails the request with a modal "Hot Reload has been disabled in this session"
    // error. IsActive reports exactly that precondition in versions that have the update provider contract;
    // before it, IsActive counted launch agents instead and says nothing about debugger sessions.
    private static Func<bool>? FindActiveState(IComponentModel components)
    {
        try
        {
            var assembly = Assembly.Load(HotReloadComponents);
            var contract = assembly.GetType("Microsoft.VisualStudio.HotReload.IHotReloadVolatileState");
            var property = contract?.GetProperty("IsActive");
            if (contract?.IsPublic != true || property?.PropertyType != typeof(bool) ||
                assembly.GetType("Microsoft.VisualStudio.HotReload.IManagedHotReloadUpdatesProvider")?.IsPublic != true) return null;
            var state = GetExport(components, contract);
            if (state is null) return null;
            return () =>
            {
                try { return (bool)property.GetValue(state); }
                catch (TargetInvocationException) { return false; } // Asking again is harmless; applying too early is not.
            };
        }
        catch (Exception ex) when (IsUnavailable(ex))
        {
            System.Diagnostics.Trace.WriteLine("NetVsMcp: Hot Reload active state unavailable: " + ex.Message);
            return null;
        }
    }

    public void Dispose()
    {
        try { subscription?.Dispose(); }
        catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("NetVsMcp: Hot Reload notification unsubscribe failed: {0}", ex.Message); }
        subscription = null;
        // MEF owns the service; only our observer subscription is disposed.
    }

    private sealed class CompletedHandler<T>(HotReloadInitializationSignal signal)
    {
        public ValueTask OnCompletedAsync(T value, CancellationToken cancellationToken)
        {
            signal.Notify(value?.GetType().GetProperty("Outcome")?.GetValue(value)?.ToString() ?? "Unavailable");
            return default;
        }
    }

    private sealed class Observer<T>(HotReloadInitializationSignal signal) : IObserver<T>
    {
        public void OnNext(T value) => signal.Notify(value?.GetType().GetProperty("Result")?.GetValue(value)?.ToString() ?? "Unavailable");
        public void OnError(Exception error) => signal.Fail(error);
        public void OnCompleted() => signal.Notify("Unavailable");
    }
}
