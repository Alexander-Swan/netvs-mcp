using NetVsMcp.Contracts;
using NetVsMcp.Contracts.Interfaces;

namespace NetVsMcp.Broker.Services;

internal sealed class VsSessionConnectionMap : IVsSessionConnectionMap
{
    private readonly object _gate = new();
    private readonly Dictionary<string, IVisualStudioSessionRpc> _connections = new(StringComparer.OrdinalIgnoreCase);

    public void AddOrUpdate(string sessionId, IVisualStudioSessionRpc connection)
    {
        if (string.IsNullOrWhiteSpace(sessionId)) throw new ArgumentException("Value cannot be blank.", nameof(sessionId));
        if (connection is null) throw new ArgumentNullException(nameof(connection));

        lock (_gate)
        {
            _connections[sessionId] = connection;
        }
    }

    public bool TryGet(string sessionId, out IVisualStudioSessionRpc connection)
    {
        lock (_gate)
        {
            return _connections.TryGetValue(sessionId, out connection!);
        }
    }

    public bool Remove(string sessionId)
    {
        lock (_gate)
        {
            return _connections.Remove(sessionId);
        }
    }
}
