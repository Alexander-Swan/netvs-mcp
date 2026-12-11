namespace NetVsMcp.Contracts.Ide;

public sealed class ExecuteCommandRequest
{
    /// <summary>DTE command name, e.g. "Edit.Format" or "File.SaveAll".</summary>
    public string CommandName { get; set; } = string.Empty;

    public string? Arguments { get; set; }
}

public sealed record ExecuteCommandResult(
    bool Success,
    string CommandName,
    string? Arguments,
    string? Message);

public sealed record WindowInfo(
    string? Caption,
    string? Kind,
    string? ObjectKind,
    bool IsActive,
    bool IsVisible);

public sealed record WindowListResult(
    IReadOnlyCollection<WindowInfo> Windows);

public sealed class WindowActivateRequest
{
    public string? Caption { get; set; }

    public string? ObjectKind { get; set; }
}

public sealed record WindowActivateResult(
    bool Success,
    string? Message,
    WindowInfo? Window);

public sealed class ToolWindowRequest
{
    public string? Caption { get; set; }

    public string? ObjectKind { get; set; }
}

public sealed record ToolWindowResult(
    bool Success,
    string? Message,
    WindowInfo? Window);
