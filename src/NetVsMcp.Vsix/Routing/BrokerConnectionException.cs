using System;
using System.Collections.Generic;

namespace NetVsMcp.Vsix.Routing;

internal enum BrokerConnectivityIssue
{
    NotInstalled,
    NotRunning,
    UpdateRequired
}

internal sealed class BrokerConnectionException : Exception
{
    public BrokerConnectionException(
        BrokerConnectivityIssue issue,
        string message,
        Exception? innerException = null,
        IReadOnlyDictionary<string, string>? metadata = null)
        : base(message, innerException)
    {
        Issue = issue;
        Metadata = metadata;
    }

    public BrokerConnectivityIssue Issue { get; }

    public IReadOnlyDictionary<string, string>? Metadata { get; }
}
