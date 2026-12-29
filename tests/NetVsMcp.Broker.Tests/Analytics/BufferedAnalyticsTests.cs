using NetVsMcp.Broker.Analytics;
using NetVsMcp.Contracts.Analytics;
using NetVsMcp.Contracts.Tools;

namespace NetVsMcp.Broker.Tests.Analytics;

public sealed class BufferedAnalyticsTests
{
    private static ToolUsageRecord Record() => new(DateTimeOffset.UtcNow, "test", "document_read",
        BrokerToolCategory.Read, "/mcp", true, 1, 2, 1, 1, 2, 3);

    [Fact]
    public async Task RecordingDoesNotWaitForAnInProgressDiskCommit()
    {
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var store = new Store { BeforeWrite = () => { entered.Set(); release.Wait(); } };
        using var service = new BufferedToolUsageAnalyticsService(store, flushInterval: Timeout.InfiniteTimeSpan);
        service.Record(Record());
        // Threads of their own: on a slow computer, other tests can keep those of the pool busy for seconds.
        static Task Start(Action work) =>
            Task.Factory.StartNew(work, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        var read = Start(() => service.Query(new(), true, null));
        Task? recording = null;
        bool acceptedBeforeRelease;
        try
        {
            Assert.True(entered.Wait(TimeSpan.FromSeconds(5)));
            recording = Start(() => service.Record(Record()));
            acceptedBeforeRelease = await Task.WhenAny(recording, Task.Delay(1000)) == recording;
        }
        finally { release.Set(); }
        await read;
        if (recording is not null) await recording;
        Assert.True(acceptedBeforeRelease, "A disk commit must not block recording another tool's telemetry.");
        service.Query(new(), true, null);
        Assert.Equal(2, store.Committed.Count);
    }

    [Fact]
    public void FailedBatchRemainsAvailableForRetryWithoutDuplication()
    {
        var fail = true;
        var store = new Store { BeforeWrite = () => { if (fail) throw new IOException("disk unavailable"); } };
        using var service = new BufferedToolUsageAnalyticsService(store, flushInterval: Timeout.InfiniteTimeSpan);
        service.Record(Record()); service.Record(Record());
        Assert.Throws<IOException>(() => service.Query(new(), true, null));
        Assert.Empty(store.Committed);
        fail = false;
        service.Query(new(), true, null);
        service.Query(new(), true, null);
        Assert.Equal(2, store.Committed.Count);
    }

    [Fact]
    public void CapacityIsBoundedAndAcceptedRecordsArePreserved()
    {
        var store = new Store();
        using var service = new BufferedToolUsageAnalyticsService(store, capacity: 2, flushInterval: Timeout.InfiniteTimeSpan);
        service.Record(Record()); service.Record(Record());
        Assert.Throws<InvalidOperationException>(() => service.Record(Record()));
        service.Query(new(), true, null);
        Assert.Equal(2, store.Committed.Count);
        service.Record(Record());
        service.Query(new(), true, null);
        service.Dispose(); service.Dispose();
        Assert.Equal(3, store.Committed.Count);
        Assert.Throws<ObjectDisposedException>(() => service.Record(Record()));
    }

    [Fact]
    public void ReadingSavesAllAcceptedRecords()
    {
        var store = new Store();
        using var service = new BufferedToolUsageAnalyticsService(store, flushInterval: Timeout.InfiniteTimeSpan);
        for (var i = 0; i < 2500; i++) service.Record(Record());
        service.Query(new(), true, null);
        Assert.Equal(2500, store.Committed.Count);
    }

    [Fact]
    public async Task ShutdownDoesNotWaitForTheDisk()
    {
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var store = new Store { BeforeWrite = () => { entered.Set(); release.Wait(); } };
        var service = new BufferedToolUsageAnalyticsService(store, flushInterval: Timeout.InfiniteTimeSpan);
        service.Record(Record());
        static Task Start(Action work) =>
            Task.Factory.StartNew(work, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        var saving = Start(() => service.Query(new(), true, null));
        bool endedWhileSaving;
        try
        {
            Assert.True(entered.Wait(TimeSpan.FromSeconds(5)));
            var ending = Start(service.Dispose);
            endedWhileSaving = await Task.WhenAny(ending, Task.Delay(TimeSpan.FromSeconds(2))) == ending;
        }
        finally { release.Set(); }
        await saving;
        Assert.True(endedWhileSaving, "A slow disk must not hold up the router that stops.");
    }

    [Fact]
    public void TransientInitializationFailureCanBeRetried()
    {
        var attempts = 0;
        var store = new Store { OnInitialize = () => { if (++attempts == 1) throw new IOException("temporary"); } };
        using var service = new BufferedToolUsageAnalyticsService(store, flushInterval: Timeout.InfiniteTimeSpan);
        Assert.Throws<IOException>(() => service.Record(Record()));
        service.Record(Record());
        service.Query(new(), true, null);
        Assert.Single(store.Committed);
        Assert.Equal(2, attempts);
    }

    [Fact]
    public void SqliteBatchFailureRollsBackTheWholeBatch()
    {
        var store = new SqliteToolUsageAnalyticsService(Path.Combine(Path.GetTempPath(), "NetVsMcp.Broker.Tests", Guid.NewGuid().ToString("N"), "analytics.db"));
        Assert.ThrowsAny<Exception>(() => store.RecordBatch(new[] { Record(), Record() with { ToolName = null! } }));
        Assert.Empty(store.Query(new(), true, null).Rows);
    }

    private sealed class Store : IToolUsageBatchStore
    {
        public string DatabasePath => "test";
        public List<ToolUsageRecord> Committed { get; } = new();
        public Action BeforeWrite = () => { };
        public Action OnInitialize = () => { };
        public void Initialize() => OnInitialize();
        public void Record(ToolUsageRecord record) => throw new NotSupportedException();
        public void RecordBatch(IReadOnlyList<ToolUsageRecord> records) { BeforeWrite(); Committed.AddRange(records); }
        public ToolUsageSummaryResult Query(ToolUsageSummaryQuery query, bool enabled, int? retentionDays) =>
            new(enabled, retentionDays, false, DatabasePath, query.GroupBy, null, null, []);
        public int PruneOldBuckets(int days, DateTimeOffset? now = null) => 0;
    }
}
