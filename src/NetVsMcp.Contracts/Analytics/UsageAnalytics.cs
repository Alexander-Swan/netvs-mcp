namespace NetVsMcp.Contracts.Analytics;

public sealed record ToolUsageSummaryQuery(
    string? FromDate = null,
    string? ToDate = null,
    string GroupBy = "day",
    string? ToolName = null,
    string? Category = null,
    string? AppVersion = null,
    bool IncludeFailures = true);

public sealed record ToolUsageSummaryResult(
    bool AnalyticsEnabled,
    int? RetentionDays,
    bool PruningEnabled,
    string DatabasePath,
    string GroupBy,
    string? FromDate,
    string? ToDate,
    IReadOnlyCollection<ToolUsageSummaryRow> Rows,
    /// <summary>The toolName filter applied, echoed like fromDate/toDate; null when every tool was counted.</summary>
    string? ToolName = null,
    /// <summary>The category filter applied; null when unfiltered.</summary>
    string? Category = null,
    /// <summary>The appVersion filter applied; null when unfiltered.</summary>
    string? AppVersion = null);

public sealed record ToolUsageSummaryRow(
    string? Bucket,
    string? AppVersion,
    string? ToolName,
    string? Category,
    long CallCount,
    long SuccessCount,
    long FailureCount,
    long RequestCharsTotal,
    long ResponseCharsTotal,
    long EstimatedRequestTokensTotal,
    long EstimatedResponseTokensTotal,
    long EstimatedTotalTokensTotal,
    long DurationMsTotal,
    long DurationMsMax,
    double AverageRequestChars,
    double AverageResponseChars,
    double AverageEstimatedRequestTokens,
    double AverageEstimatedResponseTokens,
    double AverageEstimatedTotalTokens,
    double AverageDurationMs);
