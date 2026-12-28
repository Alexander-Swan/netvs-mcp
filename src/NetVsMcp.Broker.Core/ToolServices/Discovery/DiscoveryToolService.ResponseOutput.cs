using System.Text.Json;

namespace NetVsMcp.Broker.Core.ToolServices.Discovery;

internal sealed partial class DiscoveryToolService : BrokerToolServiceBase
{
    // Resolve the same session after dispatch; never guess a root from a document's directory.
    internal string? GetResponseSolutionPath(IEnumerable<KeyValuePair<string, JsonElement>>? arguments)
    {
        var args = arguments?.ToDictionary(p => p.Key, p => p.Value) ?? new();
        string? Get(string key) => args.TryGetValue(key, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
        // Tools with a single session selector route by it: their paths belong to that session, not the active one.
        if (Get("session") is { } selector && !string.IsNullOrWhiteSpace(selector))
            return _runtime.Sessions.ResolveSelector(selector).Session?.SolutionPath;
        var target = CreateTarget(Get("sessionId"), Get("solutionName"), Get("solutionPath"),
            workspacePath: GetInferredWorkspacePath(Get("documentPath") ?? Get("path"), Get("sessionId"), Get("solutionName"), Get("solutionPath")));
        return _runtime.Sessions.Resolve(target).Session?.SolutionPath;
    }

}
