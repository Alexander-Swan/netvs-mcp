using ModelContextProtocol.Protocol;
using System.Text.Json;

namespace NetVsMcp.Broker.Services;

internal interface IMcpResponseFormatter
{
    bool Handles(string? tool);

    void Apply(CallToolResult result, string tool, string? solutionPath,
        IEnumerable<KeyValuePair<string, JsonElement>>? arguments = null);
}
