namespace NetVsMcp.E2E.Infrastructure.Steps;

/// <summary>One step as a case states it, before any placeholder is replaced.</summary>
internal sealed record StepSpec(
    string Tool,
    Dictionary<string, object?> Arguments,
    string Expect,
    string[]? Checks,
    string[] Captures)
{
    public const string Fixture = "@fixture";

    public Selection? Selection { get; init; }

    /// <summary>False for a call that has to arrive without the session route.</summary>
    public bool Route { get; init; } = true;

    /// <summary>
    /// A step that names the blocked state expects a dialog. In any other step a dialog is a stray one, also when an
    /// error is expected.
    /// </summary>
    public bool ExpectsDialog =>
        Checks?.Any(check => check.Contains("dialog_blocked") || check.Contains("dbgModalBlock")) == true;
}

/// <summary>
/// Takes a capture from the object whose property has a given value, for example one named code action.
/// </summary>
internal sealed record Selection(string Capture, string Property, string Value);

/// <summary>A tool call a case made, with the arguments really sent and the last reply.</summary>
internal sealed record CompletedCall(string Tool, Dictionary<string, object?> Arguments, ToolReply Reply);

/// <summary>What a fixture step saw. <see cref="Holds"/> is null for an action that proves nothing by itself.</summary>
internal sealed record Observation(object? Values, bool? Holds = null)
{
    public static readonly Observation Done = new(Values: null);
}

/// <summary>A step did not hold. The case fails and its remaining steps are not run.</summary>
internal sealed class StepFailedException(string message) : Exception(message);
