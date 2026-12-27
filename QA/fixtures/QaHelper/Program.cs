using System.Text;
using System.Text.Json;

// QaHelper: owned helper process for console I/O, attach/detach and terminate cases.
// Echoes each stdin line as "echo: <line>" and records it in oracle-helper-<pid>.jsonl next to the executable's
// working directory. "exit" or end of input stops it. Runs at most 30 minutes.
var oracle = Path.Combine(Directory.GetCurrentDirectory(), $"oracle-helper-{Environment.ProcessId}.jsonl");
void Write(object o) => File.AppendAllText(oracle, JsonSerializer.Serialize(o) + "\n", new UTF8Encoding(false));
Write(new { kind = "start", pid = Environment.ProcessId });
Console.WriteLine($"QaHelper ready pid={Environment.ProcessId}");
var deadline = DateTime.UtcNow.AddMinutes(30);
var reader = Task.Run(() =>
{
    string? line;
    while ((line = Console.ReadLine()) is not null)
    {
        Write(new { kind = "input", line });
        if (line == "exit") break;
        Console.WriteLine($"echo: {line}");
    }
});
while (!reader.IsCompleted && DateTime.UtcNow < deadline)
{
    Thread.Sleep(100);
}
Write(new { kind = "exit" });
