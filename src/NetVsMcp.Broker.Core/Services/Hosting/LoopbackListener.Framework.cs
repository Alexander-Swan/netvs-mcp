#if NET472
using System.Net;

namespace NetVsMcp.Broker.Services;

/// <summary>Starts and stops EmbedIO listeners on 127.0.0.1, one at a time. EmbedIO keeps them in one table per process and
/// drops the entry of an address with its last listener; a listener that starts at that moment would be lost.</summary>
internal static class LoopbackListener
{
    private static readonly object Gate = new();

    public static EmbedIO.Net.HttpListener Start(int port)
    {
        var listener = new EmbedIO.Net.HttpListener();
        try
        {
            lock (Gate)
            {
                listener.AddPrefix($"http://127.0.0.1:{port}/");
                listener.Start();
                ListenerSocketInheritance.Disable(IPAddress.Loopback, port);
                return listener;
            }
        }
        catch (Exception ex)
        {
            Dispose(listener);
            if (HttpPortConflictException.IsAddressInUse(ex)) throw new HttpPortConflictException(port, ex);
            throw;
        }
    }

    public static void Stop(EmbedIO.Net.HttpListener listener)
    {
        lock (Gate) listener.Stop();
    }

    public static void Dispose(EmbedIO.Net.HttpListener listener)
    {
        lock (Gate) ((IDisposable)listener).Dispose();
    }
}
#endif
