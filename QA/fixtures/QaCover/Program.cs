using System.Text;
using System.Text.Json;

namespace QaCover;

// QaCover <x> <y> <width> <height> [seconds] [normal]: a topmost window of another process placed over a screen rectangle,
// used by S17-004 to cover the FX-WPF CountButton. With `normal` it is an ordinary (not topmost) window, which the
// covered window can be brought in front of (REG-032). Counts clicks it receives in oracle-cover-<pid>.jsonl.
internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        var rect = args.Length >= 4 ? new Rectangle(int.Parse(args[0]), int.Parse(args[1]), int.Parse(args[2]), int.Parse(args[3])) : new Rectangle(0, 0, 200, 60);
        var seconds = args.Length >= 5 ? int.Parse(args[4]) : 120;
        var oracle = Path.Combine(Directory.GetCurrentDirectory(), $"oracle-cover-{Environment.ProcessId}.jsonl");
        var clicks = 0;
        var form = new Form
        {
            Text = "QA Cover", Name = "QaCover", FormBorderStyle = FormBorderStyle.None, TopMost = !args.Contains("normal"), ShowInTaskbar = false,
            StartPosition = FormStartPosition.Manual, Bounds = rect, BackColor = Color.DarkRed,
        };
        form.Click += (_, _) => File.AppendAllText(oracle, JsonSerializer.Serialize(new { kind = "cover-click", clicks = ++clicks }) + "\n", new UTF8Encoding(false));
        var timer = new System.Windows.Forms.Timer { Interval = seconds * 1000 };
        timer.Tick += (_, _) => form.Close();
        timer.Start();
        Application.Run(form);
    }
}
