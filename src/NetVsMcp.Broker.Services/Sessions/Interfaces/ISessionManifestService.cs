using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using NetVsMcp.Contracts;
using NetVsMcp.Contracts.Sessions;

namespace NetVsMcp.Broker.Services.Sessions.Interfaces;

public interface ISessionManifestService
{
    string SessionsDirectory { get; }
    void Sync(IReadOnlyCollection<VsSessionInfo> sessions);
    int CleanupStale(DateTimeOffset staleBeforeUtc);
}
