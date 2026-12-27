namespace NetVsMcp.E2E.Infrastructure.Running;

internal static class CaseStatus
{
    public const string Passed = "passed";
    public const string Failed = "failed";
    public const string Blocked = "blocked";
    public const string NotRun = "not-run";

    /// <summary>A performance case went wrong in another way than being too slow or too large.</summary>
    public const string Invalid = "invalid";
}

internal sealed record StepResult(int Step, string Tool, string Status, string Details);

internal sealed record CaseResult(string CaseId, string Area, string Suite, string Status, string? FirstFailure,
    IReadOnlyList<StepResult> Steps, string Cleanup, TimeSpan Duration, string Log)
{
    /// <summary>
    /// Tools with a successful call in this case. The name is older than its meaning: the step's own checks held, but
    /// a tool can be here without its effect having been looked at.
    /// </summary>
    public IReadOnlyCollection<string> ProvenTools { get; init; } = [];

    /// <summary>Parts of the procedure the case left out.</summary>
    public IReadOnlyCollection<string> NotCovered { get; init; } = [];

    /// <summary>Unexpected dialogs that were answered while the case ran.</summary>
    public IReadOnlyCollection<string> Dialogs { get; init; } = [];

    /// <summary>How far the case went over its time limit and why. Null when it kept to it.</summary>
    public string? TooSlow { get; init; }

    /// <summary>What a performance case measured, see <see cref="PerformanceResult.ToRecord"/>.</summary>
    public object? Performance { get; init; }
}

/// <summary>
/// Append-only record of every attempt. A rerun gets the next attempt number and never replaces an earlier failure.
/// </summary>
internal sealed class CaseLedger(Evidence evidence)
{
    public const string FileName = "case-ledger.jsonl";

    private readonly Dictionary<string, int> _attempts = [];

    public int Record(CaseResult result)
    {
        var attempt = _attempts[result.CaseId] = _attempts.GetValueOrDefault(result.CaseId) + 1;
        var suffix = attempt == 1 ? "" : $"-attempt-{attempt}";
        var log = evidence.WriteNew($"logs/{result.CaseId}{suffix}.txt", result.Log);

        evidence.Append(FileName, new
        {
            caseId = result.CaseId,
            area = result.Area,
            suite = result.Suite,
            status = result.Status,
            firstFailure = result.FirstFailure,
            steps = result.Steps.Select(step =>
                new { step = step.Step, tool = step.Tool, status = step.Status, details = step.Details }),
            provenTools = result.ProvenTools,
            notCovered = result.NotCovered,
            dialogs = result.Dialogs,
            cleanup = result.Cleanup,
            durationMs = (long)result.Duration.TotalMilliseconds,
            recordedAt = DateTime.UtcNow.ToString("O"),
            tooSlow = result.TooSlow,
            performance = result.Performance,
            attempt,
            evidencePaths = new[] { log },
        });

        return attempt;
    }
}
