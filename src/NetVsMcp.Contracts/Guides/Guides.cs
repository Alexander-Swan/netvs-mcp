using NetVsMcp.Contracts.Routing;

namespace NetVsMcp.Contracts.Guides;

public sealed record BestPracticeGuideFileInfo(
    string Path,
    string ResourceUri,
    string MimeType);

/// <summary>
/// Which MCP HTTP endpoint(s) the tools a guide covers are actually served from. Most guides
/// cover only default-endpoint tools ("*" -> "/mcp"); a guide can list more than one entry when
/// it spans tool families that live on different endpoints (see McpEndpointRouting), so an
/// agent reading the guide catalog can tell up front whether it needs a second MCP server
/// connection before any of the guide's tools will resolve.
/// </summary>
public sealed record BestPracticeGuideEndpointInfo(
    string ToolNamePattern,
    string McpEndpointPath);

public sealed record BestPracticeGuideInfo(
    string Name,
    string Description,
    string PrimaryResourceUri,
    IReadOnlyCollection<BestPracticeGuideFileInfo> Files,
    IReadOnlyCollection<BestPracticeGuideEndpointInfo> Endpoints);

public sealed record BestPracticeGuideContent(
    string Guide,
    string File,
    string ResourceUri,
    string MimeType,
    string Text);

public sealed record BestPracticeGuideToolResult(
    string Message,
    /// <summary>All guides when listing; only the selected guide's metadata when reading a file.</summary>
    IReadOnlyCollection<BestPracticeGuideInfo> Guides,
    /// <summary>The specific file's content when a single file was requested; null when listing guides/files only.</summary>
    BestPracticeGuideContent? Content,
    /// <summary>The installed NetVsMcp version, present when listing as well as reading guides.</summary>
    string? Version = null);
