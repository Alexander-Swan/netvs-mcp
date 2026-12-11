using NetVsMcp.Contracts.Analytics;

namespace NetVsMcp.Broker.Analytics;

internal interface IToolUsageBatchStore : IToolUsageAnalyticsService
{
    void Initialize();
    void RecordBatch(IReadOnlyList<ToolUsageRecord> records);
}
