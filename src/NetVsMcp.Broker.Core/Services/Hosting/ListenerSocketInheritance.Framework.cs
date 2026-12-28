#if NET472
using System.Collections;
using System.ComponentModel;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.InteropServices;

namespace NetVsMcp.Broker.Services;

// .NET Framework creates sockets inheritable. Any process Visual Studio starts while the router listens
// (a debuggee console, WebView2, an instance from vs_launch_instance) receives a copy of the listening
// handle and keeps the port bound after the router stops: a handoff target or a restarted router then
// cannot listen, and clients connecting to the orphaned socket are never answered. EmbedIO creates the
// socket internally, so the flag is cleared on the socket its endpoint table holds.
internal static class ListenerSocketInheritance
{
    private const uint HandleFlagInherit = 1;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetHandleInformation(IntPtr handle, uint mask, uint flags);

    public static void Disable(IPAddress address, int port)
    {
        var table = typeof(EmbedIO.Net.EndPointManager).GetField("IPToEndpoints", BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null) as IDictionary
            ?? throw new InvalidOperationException("EmbedIO's endpoint table is unavailable.");
        var endpoints = table[address] as IDictionary ?? throw new InvalidOperationException($"EmbedIO has no endpoint for {address}.");
        var listener = endpoints[port] ?? throw new InvalidOperationException($"EmbedIO has no endpoint for port {port}.");
        var socket = listener.GetType().GetField("_sock", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(listener) as Socket
            ?? throw new InvalidOperationException("EmbedIO's listening socket is unavailable.");
        if (!SetHandleInformation(socket.Handle, HandleFlagInherit, 0)) throw new Win32Exception(Marshal.GetLastWin32Error());
    }
}
#endif
