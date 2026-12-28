#if NET472
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;

namespace NetVsMcp.Broker.Analytics;

// devenv.exe is not beside the extension. Load the packaged native library from
// an absolute path without changing the process-wide DLL search path.
internal static class FrameworkSqliteNative
{
    private static readonly Lazy<IntPtr> Library = new(() =>
    {
        var codeBase = new Uri(typeof(FrameworkSqliteNative).Assembly.CodeBase).LocalPath;
        var path = Path.Combine(Path.GetDirectoryName(codeBase)!, "e_sqlite3.dll");
        var handle = LoadLibraryEx(path, IntPtr.Zero, 0x00000100 | 0x00001000);
        if (handle == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not load packaged SQLite library: " + path);
        EnsureProvider();
        return handle;
    });

    public static void EnsureLoaded() => _ = Library.Value;

    // Microsoft.Data.Sqlite looks its provider up by short assembly name, which devenv's codeBase entries do not
    // resolve, and then silently goes without. A provider another component already set stays: its connections use it.
    private static void EnsureProvider()
    {
        try { _ = SQLitePCL.raw.sqlite3_libversion_number(); }
        catch (Exception) { SQLitePCL.Batteries_V2.Init(); }
    }

    [DllImport("kernel32.dll", EntryPoint = "LoadLibraryExW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr LoadLibraryEx(string path, IntPtr file, uint flags);
}
#endif
