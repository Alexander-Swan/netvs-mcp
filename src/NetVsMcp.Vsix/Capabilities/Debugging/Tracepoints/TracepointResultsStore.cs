using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Text;
using NetVsMcp.Contracts.Debugging;

namespace NetVsMcp.Vsix.Capabilities.Debugging.Tracepoints;

internal sealed record TracepointSource(string Name, string? GroupName, string File, int Line, string Message, string? FilePath = null,
    int? Column = null);

internal sealed record TracepointDumpResult(string FilePath, int Records, long ThroughSequence);

// Only immutable values enter this store. No debugger/COM objects survive an event callback.
internal sealed class TracepointResultsStore
{
    private readonly object gate = new();
    private readonly Queue<TracepointRecord> records = new();
    private Dictionary<(string File, int Line), TracepointSource> sources = new();
    private long sequence, clearedThrough;
    private string? sourceError;
    private string? fileError;
    private readonly Dictionary<string, TracepointFileWriter> writers = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Task> drains = new(StringComparer.OrdinalIgnoreCase);
    private bool filesClosed;
    private readonly HashSet<string> dumpPaths = new(StringComparer.OrdinalIgnoreCase);
    private int hitFailures;
    private string? lastHitFailure;

    // The hit has no record, or an incomplete one. Readers learn it from collectionError.
    internal void ReportHitFailure(string error)
    {
        lock (gate)
        {
            hitFailures++;
            lastHitFailure = error;
        }
    }

    // Collection follows the debugging session: it starts with a run and returns to waiting when
    // the session ends. "unavailable" (collection detached) is never replaced here.
    internal void BeginCollection()
    {
        lock (gate)
        {
            filesClosed = false;
            if (ended)
            {
                hitFailures = 0;
                lastHitFailure = null;
            }
            ended = false;
            if (Status == WaitingForDebugger) Status = Collecting;
        }
    }

    internal void EndCollection()
    {
        lock (gate)
        {
            ended = true;
            if (Status == Collecting) Status = WaitingForDebugger;
        }
    }

    private static string NormalizeOutputPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathRooted(path) ||
            path.StartsWith("\\", StringComparison.Ordinal) && !path.StartsWith("\\\\", StringComparison.Ordinal) ||
            path.Length > 1 && path[1] == ':' && (path.Length < 3 || path[2] != '\\' && path[2] != '/'))
            throw new ArgumentException("filePath must be absolute.");
        return Path.GetFullPath(path);
    }

    internal string PrepareFile(string path)
    {
        path = NormalizeOutputPath(path);
        lock (gate)
            if (dumpPaths.Contains(path)) throw new InvalidOperationException("A data dump is writing this file.");
        using (new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite)) { }
        return path;
    }

    internal async Task<TracepointDumpResult> DumpAsync(IReadOnlyCollection<TracepointSource> memorySources,
        string path, CancellationToken cancellationToken)
    {
        path = NormalizeOutputPath(path);
        // VS names a point after its location, so points of other groups at the same line, removed
        // earlier but with retained records, share the name. The group tells their records apart.
        var selected = new HashSet<(string Name, string Group, string File, int Line)>(memorySources
            .Where(source => source.FilePath is null)
            .Select(source => (source.Name, NormalizeGroup(source.GroupName), NormalizePath(source.File), source.Line)));
        TracepointRecord[] snapshot;
        long through;
        lock (gate)
        {
            if (writers.ContainsKey(path) || sources.Values.Any(source => string.Equals(source.FilePath, path, StringComparison.OrdinalIgnoreCase)) ||
                drains.TryGetValue(path, out var drain) && !drain.IsCompleted || !dumpPaths.Add(path))
                throw new InvalidOperationException("Dump destination is in use by a tracepoint writer or another dump. Choose a separate file.");
            snapshot = records.Where(record => record.Name is not null && record.File is not null && record.Line.HasValue &&
                selected.Contains((record.Name, NormalizeGroup(record.GroupName), NormalizePath(record.File), record.Line.Value))).ToArray();
            through = sequence;
        }
        try
        {
            // Snapshot references only immutable records; disk work never holds the collection lock or VS UI thread.
            await Task.Run(async () =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                using var stream = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.Read);
                using var writer = new StreamWriter(stream, new UTF8Encoding(false));
                foreach (var record in snapshot)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    await writer.WriteLineAsync(TracepointFileWriter.ToJsonLine(record)).ConfigureAwait(false);
                }
                await writer.FlushAsync().ConfigureAwait(false);
            }, cancellationToken).ConfigureAwait(false);
            return new(path, snapshot.Length, through);
        }
        finally { lock (gate) dumpPaths.Remove(path); }
    }

    internal Task FlushFilesAsync()
    {
        lock (gate)
        {
            filesClosed = true;
            foreach (var pair in writers) drains[pair.Key] = pair.Value.CompleteAsync();
            writers.Clear();
            return Task.WhenAll(drains.Values);
        }
    }

    internal const string WaitingForDebugger = "waitingForDebugger";
    internal const string Collecting = "collecting";
    private bool ended;
    internal string Status { get; private set; } = WaitingForDebugger;

    private static string NormalizePath(string file) => file.Replace('\\', '/').ToUpperInvariant();
    // Groups match case-insensitively everywhere, as in tracepoint_remove and tracepoint_data.
    private static string NormalizeGroup(string? group) => (group ?? string.Empty).ToUpperInvariant();

    internal void SetSources(IEnumerable<TracepointSource> current, IEnumerable<(string File, int Line)> overlapping)
    {
        lock (gate)
        {
            var excluded = new HashSet<(string File, int Line)>(overlapping.Select(s => (NormalizePath(s.File), s.Line)));
            var groups = current.GroupBy(s => (NormalizePath(s.File), s.Line)).ToArray();
            sources = groups.Where(g => g.Count() == 1 && !excluded.Contains(g.Key))
                .ToDictionary(g => g.Key, g => g.Single());
            sourceError = groups.Any(g => g.Count() != 1 || excluded.Contains(g.Key))
                ? "Results cannot be collected for overlapping breakpoints at the same source line. Keep one breakpoint at each tracepoint location."
                : null;
        }
    }

    internal TracepointSource? FindSource(string file, int line)
    {
        lock (gate) return sources.TryGetValue((NormalizePath(file), line), out var source) ? source : null;
    }

    // A debugger notification that arrives after the session ended must not report collection again.
    internal void SetStatus(string status)
    {
        lock (gate)
            if (!(ended && status == Collecting)) Status = status;
    }

    internal void Capture(TracepointSource source, string message, long? generation, int? processId, uint? threadId,
        string? evaluationError = null)
    {
        lock (gate)
        {
            var record = new TracepointRecord(++sequence, generation, message, false, source.Name, source.GroupName,
                source.File, source.Line, DateTimeOffset.UtcNow, processId, threadId, evaluationError, source.Column);
            if (source.FilePath is null) records.Enqueue(record);
            else
            {
                if (dumpPaths.Contains(source.FilePath))
                {
                    Interlocked.Exchange(ref fileError, "A file hit conflicted with a data dump and was dropped. Capture is incomplete.");
                    return;
                }
                if (filesClosed)
                {
                    Interlocked.Exchange(ref fileError, "A file hit completed after debugger shutdown and was dropped. Capture is incomplete.");
                    return;
                }
                if (!writers.TryGetValue(source.FilePath, out var writer))
                {
                    // Await earlier drains for this store before reopening a destination after a debug restart.
                    var previous = drains.TryGetValue(source.FilePath, out var drain) ? drain : Task.CompletedTask;
                    writer = new TracepointFileWriter(source.FilePath,
                        error => Interlocked.Exchange(ref fileError, error), previous);
                    writers.Add(source.FilePath, writer);
                }
                writer.Enqueue(record);
            }
        }
    }

    private static bool Matches(TracepointRecord record, string? name, string? group, string? file, int? line) =>
        (name is null || string.Equals(name, record.Name, StringComparison.Ordinal)) &&
        (group is null || string.Equals(group, record.GroupName ?? string.Empty, StringComparison.OrdinalIgnoreCase)) &&
        (file is null || string.Equals(file, record.File, StringComparison.OrdinalIgnoreCase)) &&
        (!line.HasValue || line == record.Line);

    private string? CollectionError()
    {
        var hitError = hitFailures == 0 ? null
            : hitFailures + " breakpoint hit(s) could not be processed, so tracepoint records may be missing. Last error: " + lastHitFailure;
        var errors = new[] { sourceError, Volatile.Read(ref fileError), hitError }.Where(e => e is not null).ToArray();
        return errors.Length == 0 ? null : string.Join(" ", errors);
    }

    internal TracepointResultsClearResult Clear(TracepointResultsClearRequest request)
    {
        lock (gate)
        {
            var removed = 0;
            var count = records.Count;
            for (var i = 0; i < count; i++)
            {
                var item = records.Dequeue();
                if (request.All || Matches(item, request.Name, request.GroupName, request.DocumentPath, request.Line))
                { removed++; clearedThrough = Math.Max(clearedThrough, item.Sequence); }
                else records.Enqueue(item);
            }
            return new(removed, records.Count, sequence);
        }
    }

    internal TracepointResultsResult Read(TracepointResultsRequest request)
    {
        if (request.AfterSequence < 0 || request.MaxRecords < 1 || request.MaxRecords > 500)
            throw new ArgumentException("afterSequence must be nonnegative; maxRecords must be 1-500.");
        lock (gate)
        {
            if (request.AfterSequence > sequence) throw new ArgumentException("afterSequence is ahead of this VS instance's collection cursor.");
            var selected = records.Where(r => Matches(r, request.Name, request.GroupName, request.DocumentPath, request.Line)).ToArray();
            var matches = selected.Where(r => r.Sequence > request.AfterSequence).Take(request.MaxRecords + 1).ToArray();
            var page = matches.Take(request.MaxRecords).ToArray();
            var more = matches.Length > request.MaxRecords;
            return new(request.Name, Status, page, more ? page[page.Length - 1].Sequence : sequence, more,
                request.AfterSequence < clearedThrough,
                "Messages are collected when continuing source tracepoints hit. " +
                "Records retain their captured name, group and location after breakpoint removal. " +
                "Sequence numbers cover this VS instance; truncation conservatively reports session-wide cleanup. " +
                "Empty results do not prove no hits.",
                request.GroupName, records.Count, selected.Length, CollectionError: CollectionError());
        }
    }
}
