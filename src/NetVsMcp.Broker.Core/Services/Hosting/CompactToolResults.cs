using System.Text.Json.Serialization;

namespace NetVsMcp.Broker.Services;

internal sealed record DocumentReadOutput(
    [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] string? Path, string Text, string Source, int? StartLine, int? LineCount, int? TotalLines,
    bool? Truncated, int? StartColumn, int? NextLine, int? NextColumn);

internal sealed record ProcessListEntry(
    int Id, string? Name, string? UserName, string? Transport = null, bool? IsBeingDebugged = null);

internal sealed record WindowListEntry(
    string? Caption, string? Kind, string? ObjectKind, bool? IsActive, bool? IsVisible);

internal sealed record TestResultPageOutput(
    string? Outcome, IReadOnlyList<TestResultOutput>? Results = null,
    int? NextOffset = null, bool? ResultsTruncated = null);

internal sealed record TestResultOutput(
    string Name, string Outcome, string? Duration, string? Message, string? TestId,
    string? StackTrace, bool? EvidenceTruncated);
