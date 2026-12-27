using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace QaTp;

// FX-TP: tracepoint fixture. Commands are appended to gate-<tag>.txt in the working directory:
//   run <n>             one batch of n visits on the main thread (Visit, Visit2)
//   threads <t> <n>     t named worker threads, n visits each (ThreadVisit)
//   culture             write culture-formatted reference values
//   noise on|off        write a Debug.WriteLine line just before every tpLine hit (unrelated debugger output)
//   flood on|off        flood the debugger output: 4 threads write without a pause, and the main thread writes 50 lines
//                       just before every tpLine hit. The counter floodLines says how many lines were written
//   exit                write final counters and exit (ExitSite)
// Lines already in the gate file at startup are ignored, so commands from an earlier run never replay. Append commands
// only after the `ready` record: lines appended between `start` and `ready` may be counted as pre-existing.
// After every batch the program appends its counters to oracle-<tag>-<pid>.jsonl.
// Every visit record carries both thread ids: tid (managed) and osTid (Win32 thread id, the id the debugger and
// tracepoint records report). Each worker also writes a thread-start record mapping its name to both ids. Tracepoint results are
// compared with these counters and per-visit tokens, never with the collector's own records.

public enum Color { Red, Green, Blue }

public sealed class Plain { public int X = 7; }
public sealed class Custom { public int X = 8; public override string ToString() => "Custom<" + X + ">"; }
[DebuggerDisplay("Disp X={X}")] public sealed class Displayed { public int X = 9; }
public sealed class WithProp { public string Prop = "prop-value"; }
public sealed class ThrowingToString { public override string ToString() => throw new InvalidOperationException("ToString boom"); }
public sealed class MutatingToString { public static int Calls; public override string ToString() { Calls++; return "Mut#" + Calls; } }

public static class Program
{
    // Mutated only by tracepoint side-effect expressions ({count++}, {total += 2}, {items[idx++]}).
    public static int count;
    public static int total;
    public static int idx;
    public static int getterCalls;
    public static int methodCalls;
    public static readonly string[] items = Enumerable.Range(0, 100_000).Select(n => "item" + n).ToArray();
    // Objects the debugger can only display as their type name ({QaTp.Plain}): no ToString override, no DebuggerDisplay.
    // {plains[idx++]} exercises a side effect on a value that takes the type-name display path.
    public static readonly Plain[] plains = Enumerable.Range(0, 100_000).Select(_ => new Plain()).ToArray();
    public static readonly string big64k = new('x', 65_536);
    public static int Counted { get { getterCalls++; return getterCalls; } }
    public static int Bump() => ++methodCalls; // QA:tpBumpLine

    private static readonly object oracleLock = new();
    private static StreamWriter oracle;
    private static int generation;
    private static string tag = "P1";
    private static bool noise;
    private static volatile bool flood;
    private static long floodLines;
    private static readonly List<Thread> flooders = new();

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    public static int Main(string[] args)
    {
        tag = args.Length > 0 ? args[0] : "P1";
        if (args.Length > 1) CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo(args[1]);
        var dir = Directory.GetCurrentDirectory();
        oracle = new StreamWriter(new FileStream(Path.Combine(dir, $"oracle-{tag}-{Environment.ProcessId}.jsonl"),
            FileMode.Append, FileAccess.Write, FileShare.ReadWrite), new UTF8Encoding(false)) { AutoFlush = true };
        Emit(new { kind = "start", pid = Environment.ProcessId, tag, culture = CultureInfo.CurrentCulture.Name });
        var gate = Path.Combine(dir, $"gate-{tag}.txt");
        var seen = 0;
        try { seen = File.Exists(gate) ? File.ReadAllLines(gate).Length : 0; } catch (IOException) { }
        Emit(new { kind = "gate", path = gate, ignoredLines = seen });
        // Readiness comes only after the gate's existing lines are counted: a command appended after `ready` is never
        // mistaken for a pre-existing line. Callers wait for `ready`, not `start`.
        Emit(new { kind = "ready", pid = Environment.ProcessId, ignoredLines = seen });
        while (true)
        {
            string[] lines;
            try { lines = File.Exists(gate) ? File.ReadAllLines(gate) : Array.Empty<string>(); }
            catch (IOException) { Thread.Sleep(50); continue; }
            for (; seen < lines.Length; seen++)
            {
                var cmd = lines[seen].Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (cmd.Length == 0) continue;
                switch (cmd[0])
                {
                    case "run": Batch(1, int.Parse(cmd[1])); break;
                    case "threads": Batch(int.Parse(cmd[1]), int.Parse(cmd[2])); break;
                    case "culture": Culture(); break;
                    case "noise": noise = cmd.Length > 1 && cmd[1] == "on"; Emit(new { kind = "noise", noise }); break;
                    case "flood": Flood(cmd.Length > 1 && cmd[1] == "on"); break;
                    case "exit": return ExitSite();
                }
            }
            Thread.Sleep(50);
        }
    }

    private static object Counters(string kind) => new
    {
        kind, tag, generation, pid = Environment.ProcessId, count, total, idx, getterCalls, methodCalls,
        mutCalls = MutatingToString.Calls, floodLines = Interlocked.Read(ref floodLines),
    };

    private static void Flood(bool on)
    {
        flood = false;
        flooders.ForEach(f => f.Join());
        flooders.Clear();
        flood = on;
        for (var t = 0; on && t < 4; t++)
        {
            var flooder = new Thread(() => { while (flood) FloodLine(); }) { Name = $"tp-flooder-{t}", IsBackground = true };
            flooders.Add(flooder);
            flooder.Start();
        }
        Emit(new { kind = "flood", on, floodLines = Interlocked.Read(ref floodLines) });
    }

    // Looks exactly like the text of a tracepoint with the message "{token} {whenOff}".
    private static void FloodLine() =>
        Debug.WriteLine($"\"qa-flood-{Interlocked.Increment(ref floodLines)}\" {{12/31/2026 11:59:58 PM +03:00}}");

    private static void Batch(int threads, int n)
    {
        generation++;
        Emit(Counters("batch-begin"));
        if (threads == 1)
        {
            for (var i = 0; i < n; i++) Visit(i, $"{tag}-g{generation}-main-i{i}");
        }
        else
        {
            var workers = Enumerable.Range(0, threads).Select(t => new Thread(() =>
            {
                Emit(new { kind = "thread-start", thread = Thread.CurrentThread.Name, tid = Environment.CurrentManagedThreadId, osTid = GetCurrentThreadId() });
                for (var i = 0; i < n; i++) ThreadVisit(i, $"{tag}-g{generation}-t{t}-i{i}");
            }) { Name = $"tp-worker-{t}" }).ToList();
            workers.ForEach(w => w.Start());
            workers.ForEach(w => w.Join());
        }
        while (evaluated.TryDequeue(out var e)) Emit(new { kind = "evaluated", value = e });
        Emit(Counters("batch-end"));
    }

    public static void Visit(int i, string token)
    {
        byte byteMax = byte.MaxValue; double dbl = i + 0.5; bool flag = i % 2 == 0; char ch = 'Ж';
        Color en = (Color)(i % 3); string nul = null; string nullRef = null;
        int[] arr = { i, i + 1, i + 2 }; var list = new List<string> { "a", token };
        var obj = new WithProp(); var plain = new Plain(); var custom = new Custom(); var display = new Displayed();
        var throwing = new ThrowingToString(); var mut = new MutatingToString();
        var when = new DateTime(2026, 12, 31, 23, 59, 58, DateTimeKind.Utc);
        var whenOff = new DateTimeOffset(2026, 12, 31, 23, 59, 58, TimeSpan.FromHours(3));
        object value = (i % 5) switch { 0 => null, 1 => i, 2 => whenOff, 3 => custom, _ => "text" + i };
        string unicodeText = "日本語 中文 Türkçe İı \"q\" \\ {brace} 😀";
        if (noise) Debug.WriteLine("qa-noise " + token);
        for (var line = 0; flood && line < 50; line++) FloodLine();
        Emit(new { kind = "visit", token, i, tid = Environment.CurrentManagedThreadId, osTid = GetCurrentThreadId() }); // QA:tpLine
        Emit(new { kind = "visit2", token, i }); // QA:tpLine2
        GC.KeepAlive(new object[] { byteMax, dbl, flag, ch, en, nul, nullRef, arr, list, obj, plain, custom, display, throwing, mut, when, whenOff, value, unicodeText });
    }

    public static void ThreadVisit(int i, string token)
    {
        var whenOff = new DateTimeOffset(2026, 12, 31, 23, 59, 58, TimeSpan.FromHours(3));
        var thread = Thread.CurrentThread.Name;
        Emit(new { kind = "thread-visit", token, i, thread, tid = Environment.CurrentManagedThreadId, osTid = GetCurrentThreadId() }); // QA:tpThreadLine
        GC.KeepAlive(whenOff);
    }

    private static int ExitSite()
    {
        var whenOff = new DateTimeOffset(2026, 12, 31, 23, 59, 58, TimeSpan.FromHours(3));
        Emit(Counters("exit")); // QA:tpExitLine
        oracle.Dispose();
        GC.KeepAlive(whenOff);
        return 0;
    }

    private static void Culture()
    {
        double dbl = 0.5; decimal m = 1234.5m;
        var when = new DateTime(2026, 12, 31, 23, 59, 58, DateTimeKind.Utc);
        var whenOff = new DateTimeOffset(2026, 12, 31, 23, 59, 58, TimeSpan.FromHours(3));
        Emit(new { kind = "culture", culture = CultureInfo.CurrentCulture.Name, dbl = dbl.ToString(), m = m.ToString(),
            when = when.ToString(), whenOff = whenOff.ToString(), upper = "istanbul".ToUpper() });
    }

    private static void Emit(object o)
    {
        var line = JsonSerializer.Serialize(o);
        lock (oracleLock) oracle.WriteLine(line);
    }

    // For a tracepoint message: records which hit the debugger evaluated. Takes no lock another stopped thread can hold.
    private static readonly System.Collections.Concurrent.ConcurrentQueue<string> evaluated = new();
    public static int Evaluated(int i, string thread) { evaluated.Enqueue(i + " " + thread); return i; }
}
