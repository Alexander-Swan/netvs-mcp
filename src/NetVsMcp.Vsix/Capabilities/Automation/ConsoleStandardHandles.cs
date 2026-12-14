using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace NetVsMcp.Vsix.Capabilities.Automation;

/// <summary>Preserves the IDE's standard handles while temporarily attached to a debuggee console.</summary>
internal sealed class ConsoleStandardHandles : IDisposable
{
    private readonly IntPtr input = GetStdHandle(-10);
    private readonly IntPtr output = GetStdHandle(-11);
    private readonly IntPtr error = GetStdHandle(-12);
    private int restored;

    public void Dispose()
    {
        if (Interlocked.Exchange(ref restored, 1) != 0) return;
        Restore(-10, input); Restore(-11, output); Restore(-12, error);
    }

    private static void Restore(int kind, IntPtr handle)
    {
        if (!SetStdHandle(kind, handle))
            Trace.TraceWarning("Restoring IDE standard handle {0} failed: {1}", kind, Marshal.GetLastWin32Error());
    }

    [DllImport("kernel32.dll", SetLastError = true)] private static extern IntPtr GetStdHandle(int kind);
    [DllImport("kernel32.dll", SetLastError = true)] private static extern bool SetStdHandle(int kind, IntPtr handle);
}
