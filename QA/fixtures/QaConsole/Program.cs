using System.Collections.Specialized;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;

namespace QaConsole;

// FX-CONSOLE: deterministic debugger fixture. Writes oracle-console.jsonl in the working directory.
public static class Program
{
    public static int WorkerCount;

    public static int Main(string[] args) // QA:mainLine
    {
        var oracle = new Oracle(Path.Combine(Directory.GetCurrentDirectory(), "oracle-console.jsonl"));
        var worker = new Thread(Worker) { Name = "qa-worker", IsBackground = true };
        worker.Start();

        int counter = 0;
        string name = "qa-fixture";
        var items = new List<int> { 1, 2, 3, 4, 5 };
        var nested = new Outer();
        var bigList = Enumerable.Range(0, 10_000).ToList();
        double dbl = 1234.5;
        int hot = 1;
        oracle.Write(new { kind = "start", pid = Environment.ProcessId, culture = System.Globalization.CultureInfo.CurrentCulture.Name });

        for (int i = 0; i < 20; i++)
        {
            counter += /*QA:callLine,callColumn*/Double(i); // QA:debugLine
            name = name.Length > 0 ? name : "empty"; // QA:debugLine2
            hot = 1; // QA:hotLine
            // QA:editLine
            oracle.Write(new { kind = "visit", i, counter, hot, items = items.Count, dbl }); // QA:tpLine
            Thread.Sleep(100);
        }

        try
        {
            throw new InvalidOperationException("qa-throw"); // QA:throwLine
        }
        catch (InvalidOperationException ex)
        {
            oracle.Write(new { kind = "caught", ex.Message });
        }

        var shapes = new IShape[] { new Circle(1), new Square(2) };
        oracle.Write(new { kind = "end", counter, area = shapes.Sum(s => s.Area()), worker = WorkerCount, nested = nested.Inner.Value, big = bigList.Count });
        return 0;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int /*QA:declLine,declColumn*/Double(int value)
    {
        int doubled = value * 2; // QA:innerLine
        return doubled;
    }

    private static void Worker()
    {
        var workerOracle = new Oracle(Path.Combine(Directory.GetCurrentDirectory(), "oracle-worker.jsonl"));
        while (true)
        {
            var count = Interlocked.Increment(ref WorkerCount);
            workerOracle.Write(new { kind = "worker", pid = Environment.ProcessId, count });
            Thread.Sleep(50); // QA:workerLine
        }
    }
}

public sealed class Outer
{
    public Inner Inner = new();
}

public sealed class Inner
{
    public int Value = 5;
    public string Label = "inner";
}

public sealed class Oracle(string path)
{
    private readonly object gate = new();

    public void Write(object value)
    {
        var line = JsonSerializer.Serialize(value) + "\n";
        lock (gate) File.AppendAllText(path, line, new UTF8Encoding(false));
    }
}
