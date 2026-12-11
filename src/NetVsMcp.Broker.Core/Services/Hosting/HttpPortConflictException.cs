using System.Net;
using System.Net.Sockets;

namespace NetVsMcp.Broker.Services;

/// <summary>A listener could not bind because another process already owns its port.</summary>
public sealed class HttpPortConflictException(int port, Exception innerException) : IOException(
    $"NetVsMcp cannot listen on HTTP port {port} because it is already in use. " +
    "Stop the standalone NetVsMcp broker if it is running, or free the port used by another application. " +
    "NetVsMcp will retry automatically; restarting Visual Studio is not required.", innerException)
{
    public int Port { get; } = port;

    internal static bool IsAddressInUse(Exception error)
    {
        if (error is AggregateException aggregate)
            return aggregate.InnerExceptions.Any(IsAddressInUse);
        return error is SocketException { SocketErrorCode: SocketError.AddressAlreadyInUse } ||
            error is HttpListenerException { NativeErrorCode: 183 or 10048 } ||
            error.InnerException is { } inner && IsAddressInUse(inner);
    }
}
