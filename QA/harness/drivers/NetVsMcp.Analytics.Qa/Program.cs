using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using NetVsMcp.Broker.Analytics;
using NetVsMcp.Broker.Analytics.Services.Interfaces;
using NetVsMcp.Contracts.Analytics;
using NetVsMcp.Contracts.Tools;

if (args.Length != 3 || args[1] is not ("delete" or "wal"))
    throw new ArgumentException("Supply a new output directory, delete/wal, and record count.");
var root = Path.GetFullPath(args[0]);
if (Directory.Exists(root)) throw new InvalidOperationException("Refusing to overwrite an existing run.");
Directory.CreateDirectory(root);
var database = Path.Combine(root, "analytics.db");
var services = new ServiceCollection();
services.AddNetVsMcpBrokerAnalytics(database);
using var provider = services.BuildServiceProvider();
var analytics = provider.GetRequiredService<IToolUsageAnalyticsService>();
var record = new ToolUsageRecord(DateTimeOffset.UtcNow, "qa", "document_read", BrokerToolCategory.Read,
    "/mcp", true, 100, 100, 25, 25, 50, 1);
analytics.Record(record);
using (var connection = new SqliteConnection($"Data Source={database}"))
{
    connection.Open();
    using var command = connection.CreateCommand();
    command.CommandText = "PRAGMA journal_mode=" + args[1] + ";";
    Console.WriteLine("Journal: " + command.ExecuteScalar());
}
var samples = new ConcurrentBag<double>();
var total = int.Parse(args[2]);
var next = 0;
var elapsed = Stopwatch.StartNew();
await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() =>
{
    while (Interlocked.Increment(ref next) <= total)
    {
        var clock = Stopwatch.StartNew();
        analytics.Record(record);
        samples.Add(clock.Elapsed.TotalMilliseconds);
    }
})));
var rows = samples.OrderBy(x => x).ToArray();
var count = analytics.Query(new ToolUsageSummaryQuery(GroupBy: "tool"), true, null).Rows.Single().CallCount;
var seconds = elapsed.Elapsed.TotalSeconds;
if (count != total + 1) throw new InvalidOperationException("Lost analytics records.");
var summary = new { journal = args[1], records = total, seconds, recordsPerSecond = total / seconds,
    p95Ms = rows[(int)(rows.Length * .95)], p99Ms = rows[(int)(rows.Length * .99)], maxMs = rows.Last(),
    overThreeSeconds = rows.Count(x => x > 3000) };
var json = JsonSerializer.Serialize(summary, new JsonSerializerOptions { WriteIndented = true });
File.WriteAllText(Path.Combine(root, "summary.json"), json);
Console.WriteLine(json);
