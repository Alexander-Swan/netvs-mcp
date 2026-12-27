namespace NetVsMcp.E2E.Infrastructure.Mcp;

internal sealed record ToolInfo(
    string Name,
    bool IsWeb,
    bool ReadOnly,
    IReadOnlySet<string> Parameters,
    string Description);

/// <summary>The tools both endpoints advertise, read from the server under test.</summary>
internal sealed class ToolInventory(IEnumerable<ToolInfo> tools)
{
    public IReadOnlyDictionary<string, ToolInfo> Tools { get; } = tools.ToDictionary(tool => tool.Name);

    public bool IsWeb(string tool) =>
        Tools.TryGetValue(tool, out var info) ? info.IsWeb : tool.StartsWith("ui_") || tool.StartsWith("web_");

    public bool IsReadOnly(string tool) => Tools.TryGetValue(tool, out var info) && info.ReadOnly;

    /// <summary>The parameter that selects a Visual Studio session, or null when the tool has none.</summary>
    public string? RouteParameter(string tool) => Tools.TryGetValue(tool, out var info)
        ? new[] { "sessionId", "session" }.FirstOrDefault(info.Parameters.Contains)
        : null;
}
