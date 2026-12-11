using NetVsMcp.Contracts;
using NetVsMcp.Contracts.Tools;

namespace NetVsMcp.Broker.Analytics;

public sealed record ToolUsageRecord(
    DateTimeOffset TimestampUtc,
    string AppVersion,
    string ToolName,
    BrokerToolCategory Category,
    string Endpoint,
    bool Success,
    long RequestChars,
    long ResponseChars,
    long EstimatedRequestTokens,
    long EstimatedResponseTokens,
    long EstimatedTotalTokens,
    long DurationMs);
