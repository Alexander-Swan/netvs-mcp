using System;
using System.Collections.Concurrent;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using NetVsMcp.Contracts.Debugging;

namespace NetVsMcp.Vsix.Capabilities.Debugging.Tracepoints;

// One queue/consumer per destination; callbacks never perform disk I/O.
// These tasks run entirely on the thread pool and never depend on the VS UI context.
#pragma warning disable VSTHRD003
internal sealed class TracepointFileWriter
{
    // Keys use the same camelCase names as tracepoint_data records.
    private static readonly JsonSerializerOptions LineOptions = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    // JSONL shape for live capture and removal dumps. The exact name already carries the
    // source file name and line, so the absolute source path is omitted; unset fields are skipped.
    internal static string ToJsonLine(TracepointRecord record) =>
        JsonSerializer.Serialize(record with { File = null }, LineOptions);

    private readonly BlockingCollection<TracepointRecord> queue = new(4096);
    private readonly Action<string> report;
    private readonly Task worker;
    private readonly string path;

    internal TracepointFileWriter(string path, Action<string> report, Task previous)
    {
        this.report = report;
        this.path = path;
        worker = Task.Run(async () =>
        {
            try
            {
                await previous.ConfigureAwait(false);
                WriteQueue();
            }
            catch (Exception ex)
            {
                report("File output failed for '" + path + "': " + ex.Message + ". Capture is incomplete.");
                // Continue draining so producers cannot accumulate records after a write failure.
                foreach (var record in queue.GetConsumingEnumerable()) { }
            }
        });
    }

    // Runs on the writer's own pool thread. Each line reaches the file at once, so it can be tailed. On .NET Framework the
    // asynchronous calls would also force every line to the physical disk (about 4 ms each) and overflow the queue.
    private void WriteQueue()
    {
        using var stream = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
        using var writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true };
        foreach (var record in queue.GetConsumingEnumerable()) writer.WriteLine(ToJsonLine(record));
    }

    internal void Enqueue(TracepointRecord record)
    {
        if (!queue.TryAdd(record)) report("File output queue overflow for '" + path + "': records were dropped. Capture is incomplete.");
    }

    internal Task CompleteAsync()
    {
        queue.CompleteAdding();
        return worker;
    }
}
