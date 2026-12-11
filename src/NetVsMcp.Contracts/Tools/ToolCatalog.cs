using NetVsMcp.Contracts.Routing;
using NetVsMcp.Contracts.Sessions;

namespace NetVsMcp.Contracts.Tools;

/// <summary>Broad classification used to group tools in help listings and audit categorization.</summary>
public enum BrokerToolCategory
{
    /// <summary>Broker-only tool that doesn't route to a VS session (e.g. session selection).</summary>
    Broker,
    Read,
    /// <summary>Mutating tool that stages a change for explicit approval rather than applying it directly.</summary>
    EditPreview,
    /// <summary>Mutating tool that applies a change immediately, bypassing the preview/approve queue.</summary>
    EditDirect,
    Build,
    Debug,
    Test,
    Admin
}

/// <summary>
/// Hand-maintained metadata entry mirroring one <c>[McpServerTool]</c>-attributed method; nothing
/// currently enforces the two stay in sync.
/// </summary>
public sealed record BrokerToolDescriptor(
    string Name,
    string Description,
    /// <summary>False for tools that don't need a routed VS session (e.g. broker-only session management).</summary>
    bool RequiresVisualStudioSession,
    string? Title = null,
    bool ReadOnly = false,
    bool Destructive = true,
    bool Idempotent = false,
    bool OpenWorld = true,
    bool UseStructuredContent = false,
    string? IconSource = null,
    BrokerToolCategory Category = BrokerToolCategory.Read,
    string McpEndpointPath = McpEndpointRouting.DefaultEndpointPath);

public sealed record BrokerCapabilities(
    string McpEndpoint,
    IReadOnlyCollection<BrokerToolDescriptor> Tools,
    /// <summary>Union of capabilities across all currently registered sessions, not any single session's capabilities.</summary>
    IReadOnlyCollection<VsCapability> VisualStudioCapabilities);
