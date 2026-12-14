using System;
using System.Threading;

namespace NetVsMcp.Vsix.Capabilities.Debugging.Tracepoints;

// Keep registration free of Concord types: the package also runs in debugger test hosts
// without the native engine. Only VS's component loader constructs the Concord observer.
internal static class TracepointCollectionBridge
{
    private static Registration? current;
    internal static Registration? Current => Volatile.Read(ref current);

    internal static IDisposable Attach(TracepointResultsStore store, Func<long?> generation)
    {
        var registration = new Registration(store, generation);
        Interlocked.Exchange(ref current, registration);
        return registration;
    }

    internal sealed class Registration(TracepointResultsStore store, Func<long?> generation) : IDisposable
    {
        internal TracepointResultsStore Store { get; } = store;
        internal Func<long?> Generation { get; } = generation;
        public void Dispose()
        {
            if (ReferenceEquals(Interlocked.CompareExchange(ref current, null, this), this))
            {
                Store.SetStatus("unavailable");
                _ = Store.FlushFilesAsync();
            }
        }
    }
}
