using System.Diagnostics;
using NetVsMcp.Contracts.Analytics;

namespace NetVsMcp.Broker.Analytics;

/// <summary>Queues aggregate-only telemetry; readers drain completed calls, shutdown drops the last ones.</summary>
internal sealed class BufferedToolUsageAnalyticsService : IToolUsageAnalyticsService, IDisposable
{
    private const int BatchSize = 1000;
    private readonly IToolUsageBatchStore store;
    private readonly object queueGate = new();
    private readonly object flushGate = new();
    private readonly Queue<ToolUsageRecord> pending = new();
    private readonly object initializeGate = new();
    private bool initialized;
    private readonly Timer timer;
    private readonly int capacity;
    private bool disposed;

    internal BufferedToolUsageAnalyticsService(IToolUsageBatchStore store, int capacity = 65536,
        TimeSpan? flushInterval = null)
    {
        this.store = store;
        this.capacity = capacity > 0 ? capacity : throw new ArgumentOutOfRangeException(nameof(capacity));
        var interval = flushInterval ?? TimeSpan.FromMilliseconds(200);
        timer = new Timer(_ => FlushBackground(), null, interval, interval);
    }

    public string DatabasePath => store.DatabasePath;

    public void Record(ToolUsageRecord record)
    {
        SqliteToolUsageAnalyticsService.ValidateRecord(record);
        lock (queueGate)
            if (disposed) throw new ObjectDisposedException(nameof(BufferedToolUsageAnalyticsService));
        if (!Volatile.Read(ref initialized))
        {
            lock (initializeGate)
            {
                if (!initialized) { store.Initialize(); Volatile.Write(ref initialized, true); }
            }
        }
        lock (queueGate)
        {
            if (disposed) throw new ObjectDisposedException(nameof(BufferedToolUsageAnalyticsService));
            if (pending.Count >= capacity)
                throw new InvalidOperationException("The analytics buffer is full; persistence is not keeping up. The record was not accepted.");
            pending.Enqueue(record);
        }
    }

    public ToolUsageSummaryResult Query(ToolUsageSummaryQuery query, bool analyticsEnabled, int? retentionDays)
    {
        lock (flushGate)
        {
            FlushSnapshot();
            return store.Query(query, analyticsEnabled, retentionDays);
        }
    }

    public int PruneOldBuckets(int retentionDays, DateTimeOffset? now = null)
    {
        lock (flushGate)
        {
            FlushSnapshot();
            return store.PruneOldBuckets(retentionDays, now);
        }
    }

    private void FlushSnapshot()
    {
        int count;
        lock (queueGate) count = pending.Count;
        while (count > 0) count -= FlushBatch(Math.Min(count, BatchSize));
    }

    private int FlushBatch(int count)
    {
        ToolUsageRecord[] batch;
        lock (queueGate) batch = pending.Take(count).ToArray();
        if (batch.Length == 0) return 0;
        // Leave records queued until their transaction commits, so failures can retry.
        store.RecordBatch(batch);
        lock (queueGate)
            for (var i = 0; i < batch.Length; i++) pending.Dequeue();
        return batch.Length;
    }

    private void FlushBackground()
    {
        // A slow disk must not accumulate blocked timer callbacks on the thread pool.
        if (!Monitor.TryEnter(flushGate)) return;
        try
        {
            lock (queueGate) { if (disposed) return; }
            FlushBatch(BatchSize);
        }
        catch (Exception ex) { Trace.TraceWarning("Analytics batch persistence failed; pending records retained: {0}", ex); }
        finally { Monitor.Exit(flushGate); }
    }

    /// <summary>
    /// Does not save the records that are still queued. The statistics need not be exact, and saving them can take
    /// seconds, for which the next router would have to wait.
    /// </summary>
    public void Dispose()
    {
        lock (queueGate)
        {
            if (disposed) return;
            disposed = true;
        }
        timer.Dispose();
    }
}
