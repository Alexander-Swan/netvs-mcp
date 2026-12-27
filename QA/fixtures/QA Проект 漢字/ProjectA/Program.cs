namespace ProjectA;

// FX-PATHS entry point: calls Unicode.Text 20 times, 200 ms apart, so a tracepoint in Файл_日本.cs is hit.
public static class Program
{
    public static void Main()
    {
        var path = Path.Combine(Directory.GetCurrentDirectory(), "oracle-paths.jsonl");
        void Record(object value) => File.AppendAllText(path, System.Text.Json.JsonSerializer.Serialize(value) + "\n");
        Record(new { kind = "start", pid = Environment.ProcessId });
        for (var i = 0; i < 20; i++)
        {
            var text = Unicode.Text(i) + " " + Shared.Name;
            Console.WriteLine(text);
            Record(new { kind = "visit", pid = Environment.ProcessId, i, text });
            Thread.Sleep(200);
        }
    }
}
