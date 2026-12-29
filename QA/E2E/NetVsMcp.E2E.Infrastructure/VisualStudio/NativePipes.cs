using System.ComponentModel;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace NetVsMcp.E2E.Infrastructure.VisualStudio;

/// <summary>What Windows knows about a named pipe.</summary>
internal static class NativePipes
{
    /// <summary>How many pipes of this name the server has open, with the connected ones.</summary>
    public static uint CountInstances(NamedPipeClientStream pipe) =>
        GetNamedPipeHandleState(pipe.SafePipeHandle, 0, out var instances, 0, 0, 0, 0)
            ? instances
            : throw new Win32Exception();

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetNamedPipeHandleState(
        SafePipeHandle pipe,
        nint state,
        out uint instances,
        nint collectionCount,
        nint collectTimeout,
        nint userName,
        uint userNameSize);
}
