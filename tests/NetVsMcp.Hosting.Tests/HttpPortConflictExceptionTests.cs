using System.IO;
using System.Net.Sockets;
using NetVsMcp.Broker.Services;

namespace NetVsMcp.Hosting.Tests;

public sealed class HttpPortConflictExceptionTests
{
    [Theory]
    [InlineData(10048, true)]
    [InlineData(10013, false)]
    [InlineData(10061, false)]
    public void OnlyAddressInUseErrorsProducePortConflictWarnings(int nativeError, bool expected)
    {
        var error = new SocketException(nativeError);
        Assert.Equal(expected, HttpPortConflictException.IsAddressInUse(error));
        Assert.Equal(expected, HttpPortConflictException.IsAddressInUse(new IOException("Listener failed", error)));
        Assert.Equal(expected, HttpPortConflictException.IsAddressInUse(new AggregateException(error)));
    }
}
