namespace NetVsMcp.E2E.Infrastructure.Mcp;

/// <summary>One tool reply: whether the call succeeded, and its text without the guide the server may append.</summary>
internal sealed record ToolReply(bool Succeeded, string Text, long Milliseconds = 0)
{
    private const string GuideMarker = "\nNetVsMcp best-practices";

    public const string TransportPrefix = "TRANSPORT ";

    public static readonly ToolReply None = new(true, "null");

    public string Text { get; } = Text.Split(GuideMarker)[0];

    /// <summary>The parsed reply, or null when the text is not JSON.</summary>
    public object? Json => JsonValue.TryParse(Text, out var value) ? value : null;

    /// <summary>The parsed reply without its <c>value</c> wrapper.</summary>
    public object? Value => Json.Unwrap();

    public string? ErrorCode => Json.Get("metadata").GetString("error_code");

    /// <summary>The value of a call that has to succeed.</summary>
    public object? Require(string what) =>
        Succeeded ? Value : throw new InvalidOperationException($"{what}: {Short()}");

    public string Short(int length = 300) => Text.Length <= length ? Text : Text[..length];

    /// <summary>A modal dialog holds Visual Studio, or another change still runs.</summary>
    public bool IsBlocked =>
        Text.Contains("dbgModalBlock") || Text.Contains("dialog_blocked") || Text.Contains("mutation_conflict");

    /// <summary>Specifically a modal dialog. Dialogs are only ever answered for this one.</summary>
    public bool IsModal
    {
        get
        {
            if (Json is "dbgModalBlock" || Value is "dbgModalBlock")
            {
                return true;
            }

            return Json.Get("metadata").GetString("error_code") == "dialog_blocked"
                || Value.GetString("mode") == "dbgModalBlock"
                || Value.Get("state").GetString("mode") == "dbgModalBlock";
        }
    }

    public override string ToString() => $"[{(Succeeded ? "ok" : "ERR")} {Milliseconds}ms] {Short()}";
}
