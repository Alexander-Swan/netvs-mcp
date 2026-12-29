using System;
using System.Linq;
using System.Threading.Tasks;
using NetVsMcp.Vsix.Capabilities.Debugging.Tracepoints;

namespace NetVsMcp.Vsix.Tests;

public sealed class TracepointResultsStoreTests
{
    private static TracepointSource A => new("a", "pricing", "C:/App/Order.cs", 10, "price={price}");
    private static TracepointSource B => new("b", "shipping", "C:/App/Order.cs", 20, "same");
    private static TracepointResultsStore Fixture()
    {
        var store = new TracepointResultsStore();
        store.SetSources(new[] { A, B }, Array.Empty<(string, int)>());
        return store;
    }

    [Fact]
    public void CapturesCompleteMessagesAndOriginalMetadataWithoutMarkers()
    {
        var store = Fixture();
        store.Capture(A, "price=42\nsecond line", 1, 42, 7);
        var record = Assert.Single(store.Read(new()).Records);
        Assert.Equal("price=42\nsecond line", record.Message);
        Assert.Equal("a", record.Name); Assert.Equal("pricing", record.GroupName);
        Assert.Equal("C:/App/Order.cs", record.File); Assert.Equal(10, record.Line);
        Assert.Equal(42, record.ProcessId); Assert.Equal(7u, record.ThreadId);
        Assert.NotNull(record.ReceivedAt); Assert.Equal(1, record.Generation);
        Assert.False(record.MessageTruncated);
        store.SetSources(Array.Empty<TracepointSource>(), Array.Empty<(string, int)>());
        Assert.Equal(record, Assert.Single(store.Read(new()).Records));
    }

    [Fact]
    public void IndexedSourceLookupRejectsOverlapsWithoutGuessing()
    {
        var store = Fixture();
        Assert.Equal(A, store.FindSource("c:\\app\\order.cs", 10));
        store.SetSources(new[] { A, B }, new[] { (A.File, A.Line) });
        Assert.Null(store.FindSource(A.File, A.Line));
        Assert.Contains("overlapping", store.Read(new()).CollectionError);
        Assert.Equal(B, store.FindSource(B.File, B.Line));
        store.SetSources(new[] { A, A with { Name = "other", GroupName = "other" } }, Array.Empty<(string, int)>());
        Assert.Null(store.FindSource(A.File, A.Line));
    }

    [Fact]
    public void ConcurrentHitsKeepTheirOwnThreadMessageAndGeneration()
    {
        var store = Fixture();
        Parallel.For(0, 1000, i => store.Capture(i % 2 == 0 ? A : B, "thread=" + i, 2, 42, (uint)i));
        var page = store.Read(new(MaxRecords: 500));
        Assert.True(page.HasMore); Assert.Equal(1000, page.RetainedRecords);
        var records = page.Records.Concat(store.Read(new(AfterSequence: page.NextSequence, MaxRecords: 500)).Records).ToArray();
        Assert.Equal(1000, records.Select(r => r.Sequence).Distinct().Count());
        Assert.All(records, r => { Assert.Equal("thread=" + r.ThreadId, r.Message); Assert.Equal(2, r.Generation); });
    }

    [Fact]
    public void FiltersGroupsLocationsAndPaginatesWithoutLosingInterleavedRecords()
    {
        var store = Fixture();
        store.Capture(A, "first", 1, 42, 7); store.Capture(B, "other", 1, 42, 8); store.Capture(A, "second", 1, 42, 7);
        var page = store.Read(new(GroupName: "PRICING", MaxRecords: 1));
        Assert.True(page.HasMore); Assert.Equal(1, page.NextSequence); Assert.Equal(2, page.MatchingRecords);
        Assert.Equal("second", Assert.Single(store.Read(new(Name: "a", AfterSequence: page.NextSequence)).Records).Message);
        Assert.Equal(3, store.Read(new(DocumentPath: "c:/app/order.cs", Line: 10)).NextSequence);
        Assert.Equal("b", Assert.Single(store.Read(new(GroupName: "shipping")).Records).Name);
        Assert.Equal(2, store.Clear(new(GroupName: "pricing")).Removed);
        Assert.Equal("b", Assert.Single(store.Read(new()).Records).Name);
    }

    [Fact]
    public void CleanupPreservesMonotonicCursorsAndHistoricalMetadata()
    {
        var store = Fixture();
        store.Capture(A, "one", 1, 42, 7); store.Capture(B, "two", 1, 42, 8);
        Assert.Equal(1, store.Clear(new(Name: "a")).Removed);
        Assert.True(store.Read(new()).Truncated); Assert.False(store.Read(new(AfterSequence: 1)).Truncated);
        var cleared = store.Clear(new(All: true));
        Assert.Equal(1, cleared.Removed); Assert.Equal(2, cleared.NextSequence);
        store.Capture(A with { GroupName = "updated" }, "new run", 2, 43, 9);
        var record = Assert.Single(store.Read(new(AfterSequence: cleared.NextSequence)).Records);
        Assert.Equal(3, record.Sequence); Assert.Equal(2, record.Generation); Assert.Equal("updated", record.GroupName);
    }

    [Fact]
    public void PreservesFullTextAndReportsEvaluationFailures()
    {
        var store = Fixture();
        store.Capture(A, new string('x', 500000), 1, 42, 7);
        Assert.Equal(500000, Assert.Single(store.Read(new()).Records).Message.Length);
        store.Capture(A, "<error: unknown variable>", 1, 42, 7, "unknown variable");
        Assert.Equal("unknown variable", store.Read(new()).Records.Last().EvaluationError);
    }

    [Fact]
    public void RetainsRecordsUntilExplicitCleanupAndRejectsInvalidCursors()
    {
        var store = Fixture();
        for (var i = 0; i < 10001; i++) store.Capture(A, "hit", 1, 42, 7);
        Assert.Equal(10001, store.Read(new(MaxRecords: 1)).RetainedRecords);
        Assert.False(store.Read(new(MaxRecords: 1)).Truncated);
        Assert.Throws<ArgumentException>(() => store.Read(new(AfterSequence: -1)));
        Assert.Throws<ArgumentException>(() => store.Read(new(AfterSequence: 10002)));
        Assert.Throws<ArgumentException>(() => store.Read(new(MaxRecords: 501)));
        Assert.Equal(10001, store.Clear(new(All: true)).Removed);
    }
    [Fact]
    public async System.Threading.Tasks.Task ConcurrentFileHitsAreGroupedAndNotRetained()
    {
        var first = System.IO.Path.GetTempFileName();
        var second = System.IO.Path.GetTempFileName();
        try
        {
            var store = new TracepointResultsStore();
            var a = A with { FilePath = store.PrepareFile(first) };
            var b = B with { FilePath = store.PrepareFile(second) };
            System.Threading.Tasks.Parallel.For(0, 1000, i =>
                store.Capture(i % 2 == 0 ? a : b, "hit=" + i, 1, 123, (uint)i));
            await store.FlushFilesAsync();
            Assert.Empty(store.Read(new()).Records);
            var all = new System.Collections.Generic.List<long>();
            foreach (var entry in new[] { (first, "a"), (second, "b") })
            {
                var lines = System.IO.File.ReadAllLines(entry.Item1);
                Assert.Equal(500, lines.Length);
                long previous = 0;
                foreach (var line in lines)
                {
                    var record = System.Text.Json.JsonSerializer.Deserialize<NetVsMcp.Contracts.Debugging.TracepointRecord>(line,
                        new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web))!;
                    Assert.Equal(entry.Item2, record.Name);
                    // The name carries the location; the absolute source path is not written.
                    Assert.DoesNotContain("Order.cs", line);
                    Assert.DoesNotContain("\"file\"", line);
                    Assert.Contains("\"message\"", line);
                    Assert.Equal(entry.Item2 == "a" ? 10 : 20, record.Line);
                    Assert.True(record.Sequence > previous);
                    previous = record.Sequence;
                    all.Add(record.Sequence);
                }
            }
            Assert.Equal(1000, all.Distinct().Count());
            store.BeginCollection();
            store.Capture(a, "restart", 2, 123, 1);
            await store.FlushFilesAsync();
            Assert.Equal(501, System.IO.File.ReadAllLines(first).Length);
        }
        finally { System.IO.File.Delete(first); System.IO.File.Delete(second); }
    }

    [Fact]
    public async System.Threading.Tasks.Task FileCanBeTailedAndFailuresAreReported()
    {
        var path = System.IO.Path.GetTempFileName();
        try
        {
            var store = new TracepointResultsStore();
            using (var reader = new System.IO.FileStream(path, System.IO.FileMode.Open, System.IO.FileAccess.Read, System.IO.FileShare.ReadWrite))
            {
                store.Capture(A with { FilePath = path }, "readable", 1, 1, 1);
                await store.FlushFilesAsync();
                Assert.True(reader.Length > 0);
            }
            store.BeginCollection();
            store.Capture(A with { FilePath = System.IO.Path.Combine(path, "missing.jsonl") }, "fail", 1, 1, 1);
            await store.FlushFilesAsync();
            Assert.Contains("incomplete", store.Read(new()).CollectionError);
        }
        finally { System.IO.File.Delete(path); }
    }
    [Fact]
    public async Task QueueOverflowReportsIncompleteFileWithoutBlockingProducer()
    {
        var path = System.IO.Path.GetTempFileName();
        var ready = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        string? error = null;
        var writer = new TracepointFileWriter(path, value => error = value, ready.Task);
        try
        {
            for (var i = 0; i < 4097; i++)
                writer.Enqueue(new(i + 1, 1, "message", false));
            Assert.Contains("overflow", error);
            ready.SetResult(true);
            await writer.CompleteAsync();
            Assert.Equal(4096, System.IO.File.ReadAllLines(path).Length);
        }
        finally
        {
            ready.TrySetResult(true);
            await writer.CompleteAsync();
            System.IO.File.Delete(path);
        }
    }
    [Fact]
    public async Task DumpAppendsSelectedDataWithoutConsumingItAndRejectsCaptureDestination()
    {
        var path = System.IO.Path.GetTempFileName();
        try
        {
            var store = new TracepointResultsStore();
            store.Capture(A, "selected", 1, 1, 1);
            store.Capture(B, "unrelated", 1, 1, 2);
            var first = await store.DumpAsync(new[] { A }, path, default);
            Assert.Equal(1, first.Records);
            Assert.Equal(2, first.ThroughSequence);
            await store.DumpAsync(new[] { A }, path, default);
            Assert.Equal(2, System.IO.File.ReadAllLines(path).Length);
            Assert.All(System.IO.File.ReadAllLines(path), line => Assert.DoesNotContain("Order.cs", line));
            Assert.Equal(2, store.Read(new()).RetainedRecords);
            // Retained in-memory records keep the path for documentPath filtering.
            Assert.All(store.Read(new()).Records, record => Assert.Equal("C:/App/Order.cs", record.File));
            store.SetSources(new[] { B with { FilePath = path } }, Array.Empty<(string, int)>());
            await Assert.ThrowsAsync<InvalidOperationException>(() => store.DumpAsync(new[] { A }, path, default));
            Assert.Equal(2, System.IO.File.ReadAllLines(path).Length);
        }
        finally { System.IO.File.Delete(path); }
    }

    // Regression: records showed "Program.cs:119:0" while the breakpoint list said column 9, and
    // JSONL files used PascalCase keys while tracepoint_data uses camelCase.
    [Fact]
    public void RecordsKeepTheTracepointColumnAndFilesUseCamelCaseKeys()
    {
        var store = new TracepointResultsStore();
        store.Capture(A with { Column = 9 }, "hit", 1, 1, 1);
        var record = Assert.Single(store.Read(new()).Records);
        Assert.Equal(9, record.Column);
        var line = TracepointFileWriter.ToJsonLine(record);
        Assert.StartsWith("{\"sequence\":1,", line);
        Assert.Contains("\"column\":9", line);
        Assert.Contains("\"groupName\":\"pricing\"", line);
        Assert.DoesNotContain("\"Message\"", line);
    }

    // Regression (review): a retained "pricing" record was not dumped for the "PRICING" source,
    // although tracepoint_remove and tracepoint_data match groups case-insensitively.
    [Fact]
    public async Task DumpMatchesGroupsCaseInsensitively()
    {
        var path = System.IO.Path.GetTempFileName();
        try
        {
            var store = new TracepointResultsStore();
            store.Capture(A, "retained", 1, 1, 1);
            Assert.Equal(1, (await store.DumpAsync(new[] { A with { GroupName = "PRICING" } }, path, default)).Records);
        }
        finally { System.IO.File.Delete(path); }
    }

    // Regression: removing one group with a dump exported every retained record whose point had
    // the same VS name ("Program.cs, line 119 character 9"), including other groups' records.
    [Fact]
    public async Task DumpExportsOnlyTheRemovedGroupsRecordsAtASharedName()
    {
        var path = System.IO.Path.GetTempFileName();
        try
        {
            var store = new TracepointResultsStore();
            var earlier = A with { GroupName = "earlier" };
            var ungrouped = A with { GroupName = null };
            store.Capture(earlier, "earlier", 1, 1, 1);
            store.Capture(ungrouped, "ungrouped", 1, 1, 1);
            store.Capture(A, "removed", 1, 1, 1);
            var dump = await store.DumpAsync(new[] { A }, path, default);
            Assert.Equal(1, dump.Records);
            Assert.Contains("\"removed\"", Assert.Single(System.IO.File.ReadAllLines(path)));
            System.IO.File.WriteAllText(path, string.Empty);
            Assert.Equal(1, (await store.DumpAsync(new[] { ungrouped }, path, default)).Records);
            Assert.Contains("\"ungrouped\"", Assert.Single(System.IO.File.ReadAllLines(path)));
            Assert.Equal(3, store.Read(new()).RetainedRecords);
        }
        finally { System.IO.File.Delete(path); }
    }

    // A dump is a snapshot: hits that arrive while it is written stay in memory and are named by ThroughSequence.
    [Fact]
    public async Task DumpDuringHitsWritesExactlyTheRecordsUpToItsCutoff()
    {
        var path = System.IO.Path.GetTempFileName();
        try
        {
            var store = new TracepointResultsStore();
            for (var i = 0; i < 5_000; i++) store.Capture(A, i.ToString(), 1, 1, 1);
            using var stop = new System.Threading.CancellationTokenSource();
            var hits = Task.Run(() => { for (var i = 5_000; !stop.IsCancellationRequested && i < 200_000; i++) store.Capture(A, i.ToString(), 1, 1, 1); });
            var dump = await store.DumpAsync(new[] { A }, path, default);
            stop.Cancel();
            await hits;
            Assert.Equal(dump.ThroughSequence, dump.Records);
            Assert.Equal(Enumerable.Range(0, dump.Records).Select(i => i.ToString()), Messages(path));
            Assert.True(store.Read(new()).RetainedRecords >= dump.Records);
        }
        finally { System.IO.File.Delete(path); }
    }

    // Cancelling keeps every record in memory, leaves only whole lines, and frees the destination.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CancelledDumpKeepsRecordsAndLeavesNoPartialLine(bool beforeStart)
    {
        var path = System.IO.Path.GetTempFileName();
        try
        {
            var store = new TracepointResultsStore();
            for (var i = 0; i < 50_000; i++) store.Capture(A, i.ToString(), 1, 1, 1);
            Task<TracepointDumpResult> dump;
            var attempts = 0;
            do
            {
                // On a busy computer the whole dump can end before this thread cancels it; then try again.
                System.IO.File.WriteAllText(path, string.Empty);
                using var cancel = new System.Threading.CancellationTokenSource();
                if (beforeStart) cancel.Cancel();
                dump = store.DumpAsync(new[] { A }, path, cancel.Token);
                if (!beforeStart)
                {
                    System.Threading.SpinWait.SpinUntil(() => new System.IO.FileInfo(path).Length > 0, 10_000);
                    cancel.Cancel();
                }
                await Task.WhenAny(dump);
            }
            while (!beforeStart && !dump.IsCanceled && ++attempts < 20);
            Assert.True(dump.IsCanceled);
            var lines = Messages(path);
            Assert.Equal(beforeStart, lines.Length == 0);
            Assert.True(lines.Length < 50_000);
            Assert.Equal(Enumerable.Range(0, lines.Length).Select(i => i.ToString()), lines);
            Assert.Equal(50_000, store.Read(new()).RetainedRecords);
            Assert.Equal(50_000, (await store.DumpAsync(new[] { A }, path, default)).Records);
        }
        finally { System.IO.File.Delete(path); }
    }

    // Regression: after the debugger stopped, collectionStatus still reported "collecting".
    [Fact]
    public void StatusFollowsTheDebuggingSessionAndKeepsUnavailable()
    {
        var store = Fixture();
        Assert.Equal("waitingForDebugger", store.Read(new()).CollectionStatus);
        store.SetStatus("collecting");
        Assert.Equal("collecting", store.Read(new()).CollectionStatus);
        store.EndCollection();
        Assert.Equal("waitingForDebugger", store.Read(new()).CollectionStatus);
        // A late hit or process notification after the end does not report collection again.
        store.SetStatus("collecting");
        Assert.Equal("waitingForDebugger", store.Read(new()).CollectionStatus);
        store.BeginCollection();
        Assert.Equal("collecting", store.Read(new()).CollectionStatus);
        store.SetStatus("unavailable");
        store.EndCollection();
        store.BeginCollection();
        Assert.Equal("unavailable", store.Read(new()).CollectionStatus);
    }

    [Fact]
    public void HitFailuresAreReportedUntilTheNextSession()
    {
        var store = new TracepointResultsStore();
        store.BeginCollection();
        Assert.Null(store.Read(new()).CollectionError);
        store.ReportHitFailure("first");
        store.ReportHitFailure("second");
        store.BeginCollection();
        store.EndCollection();
        Assert.StartsWith("2 breakpoint hit(s)", store.Read(new()).CollectionError);
        Assert.EndsWith("Last error: second", store.Read(new()).CollectionError);
        store.BeginCollection();
        Assert.Null(store.Read(new()).CollectionError);
    }

    // A write that fails in the middle of a run (here a byte-range lock, the same IOException path as a full disk)
    // is reported, keeps draining, and does not affect the next debugging run.
    [Fact]
    public async Task WriteFailureMidRunIsReportedAndTheNextRunWritesAgain()
    {
        var path = System.IO.Path.GetTempFileName();
        try
        {
            var store = new TracepointResultsStore();
            var source = A with { FilePath = path };
            store.Capture(source, "before", 1, 1, 1);
            var end = DateTime.UtcNow.AddSeconds(10);
            while (new System.IO.FileInfo(path).Length == 0 && DateTime.UtcNow < end) await Task.Delay(10);
            var written = new System.IO.FileInfo(path).Length;
            Assert.True(written > 0);
            using (var locker = new System.IO.FileStream(path, System.IO.FileMode.Open, System.IO.FileAccess.ReadWrite, System.IO.FileShare.ReadWrite))
            {
                locker.Lock(written, 1_000_000);
                for (var i = 0; i < 10_000; i++) store.Capture(source, "locked" + i, 1, 1, 1);
                var flush = store.FlushFilesAsync();
                Assert.Same(flush, await Task.WhenAny(flush, Task.Delay(10_000)));
                locker.Unlock(written, 1_000_000);
            }
            Assert.Contains("incomplete", store.Read(new()).CollectionError);
            Assert.Single(System.IO.File.ReadAllLines(path));
            store.BeginCollection();
            store.Capture(source, "after", 2, 1, 1);
            await store.FlushFilesAsync();
            Assert.Equal(new[] { "before", "after" }, Messages(path));
        }
        finally { System.IO.File.Delete(path); }
    }

    // Hits, flushes and restarts at the same time neither deadlock nor lose a hit without saying so.
    [Fact]
    public async Task ConcurrentHitsFlushesAndRestartsDoNotDeadlockOrLoseHitsSilently()
    {
        var path = System.IO.Path.GetTempFileName();
        try
        {
            var store = new TracepointResultsStore();
            var source = A with { FilePath = path };
            var hits = Enumerable.Range(0, 4).Select(t => Task.Run(() =>
            {
                for (var i = 0; i < 500; i++) store.Capture(source, t + "-" + i, 1, 1, (uint)t);
            })).ToArray();
            var restarts = Task.Run(async () =>
            {
                for (var i = 0; i < 20; i++) { await store.FlushFilesAsync(); store.BeginCollection(); }
            });
            var all = Task.WhenAll(hits.Append(restarts));
            Assert.Same(all, await Task.WhenAny(all, Task.Delay(30_000)));
            await store.FlushFilesAsync();
            var lines = Messages(path);
            Assert.Equal(lines.Length, lines.Distinct().Count());
            if (lines.Length < 2000) Assert.Contains("incomplete", store.Read(new()).CollectionError);
        }
        finally { System.IO.File.Delete(path); }
    }

    // Regression: every line was forced to the physical disk (about 4 ms), so a run of fast hits overflowed the queue.
    [Fact]
    public async Task FileOutputKeepsUpWithFastHits()
    {
        var path = System.IO.Path.GetTempFileName();
        try
        {
            var store = new TracepointResultsStore();
            for (var i = 0; i < 20_000; i++)
            {
                store.Capture(A with { FilePath = path }, i.ToString(), 1, 1, 1);
                if (i % 1000 == 0) await Task.Delay(20);
            }
            await store.FlushFilesAsync();
            Assert.Null(store.Read(new()).CollectionError);
            Assert.Equal(20_000, Messages(path).Length);
        }
        finally { System.IO.File.Delete(path); }
    }

    // S14-G04: the caller can correct both, so neither is a server fault.
    [Fact]
    public async Task AFolderOrAMissingFolderIsARequestError()
    {
        var store = new TracepointResultsStore();
        var folder = System.IO.Path.GetTempPath();
        var missing = System.IO.Path.Combine(folder, Guid.NewGuid().ToString("N"), "trace.jsonl");

        foreach (var path in new[] { folder, folder.TrimEnd('\\'), missing })
        {
            Assert.Contains("filePath", Assert.Throws<ArgumentException>(() => store.PrepareFile(path)).Message);
            var error = await Assert.ThrowsAsync<ArgumentException>(() => store.DumpAsync(new[] { A }, path, default));
            Assert.Contains("filePath", error.Message);
        }
    }

    private static string[] Messages(string path) => System.IO.File.ReadAllLines(path)
        .Select(line => System.Text.Json.JsonDocument.Parse(line).RootElement.GetProperty("message").GetString()!).ToArray();
}
