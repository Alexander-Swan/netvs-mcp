using System.Text;
using System.Text.Json;

namespace QaWinForms;

// FX-WINFORMS. UIA AutomationIds equal the control Names: CountButton, NameBox, List, DragSource, DropTarget.
// Every event is appended to oracle-winforms-<pid>.jsonl in the working directory, with running counters.
// --tool-window: also show an owned window, which lies above the main one without being active.
// --selftest: write "ready" with control screen rectangles, then exit after 1 s.
internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new FixtureForm(args.Contains("--selftest"), args.Contains("--tool-window")));
    }
}

internal sealed class FixtureForm : Form
{
    private readonly string oracle = Path.Combine(Directory.GetCurrentDirectory(), $"oracle-winforms-{Environment.ProcessId}.jsonl");
    private int clicks, doubleClicks, rightClicks, drops, textChanges;

    public FixtureForm(bool selfTest, bool toolWindow)
    {
        Text = "QA WinForms Fixture";
        Name = "QaWinFormsFixture";
        ClientSize = new Size(520, 360);
        StartPosition = FormStartPosition.Manual;
        Location = new Point(100, 100);

        var count = new Button { Name = "CountButton", Text = "Count", AccessibleName = "Count", Bounds = new Rectangle(20, 20, 120, 32) };
        count.Click += (_, _) => Record("click", ++clicks);
        var nameBox = new TextBox { Name = "NameBox", AccessibleName = "Name", Bounds = new Rectangle(160, 24, 200, 24) };
        nameBox.TextChanged += (_, _) => Record("text", ++textChanges, nameBox.Text);
        var list = new ListBox { Name = "List", AccessibleName = "List", Bounds = new Rectangle(20, 70, 200, 120) };
        list.Items.AddRange(new object[] { "alpha", "beta", "gamma" });
        list.DoubleClick += (_, _) => Record("double-click", ++doubleClicks);
        var menu = new ContextMenuStrip { Name = "ListMenu" };
        menu.Items.Add("Inspect").Name = "InspectItem";
        menu.Opening += (_, _) => Record("right-click", ++rightClicks);
        list.ContextMenuStrip = menu;
        var source = new Label { Name = "DragSource", Text = "Drag me", AccessibleName = "Drag source", BorderStyle = BorderStyle.FixedSingle, Bounds = new Rectangle(260, 80, 100, 30) };
        source.MouseDown += (_, _) => source.DoDragDrop("qa-payload", DragDropEffects.Copy);
        var target = new Panel { Name = "DropTarget", AccessibleName = "Drop target", BorderStyle = BorderStyle.FixedSingle, AllowDrop = true, Bounds = new Rectangle(260, 150, 200, 120) };
        target.DragEnter += (_, e) => e.Effect = DragDropEffects.Copy;
        target.DragDrop += (_, e) => Record("drop", ++drops, e.Data?.GetData(typeof(string)) as string);
        Controls.AddRange(new Control[] { count, nameBox, list, source, target });

        Shown += (_, _) =>
        {
            if (toolWindow)
            {
                ShowToolWindow();
            }

            var rect = target.RectangleToScreen(target.ClientRectangle);
            Record("ready", 0, null, new { dropX = rect.Left + rect.Width / 2, dropY = rect.Top + rect.Height / 2 });
            if (selfTest)
            {
                var timer = new System.Windows.Forms.Timer { Interval = 1000 };
                timer.Tick += (_, _) => Close();
                timer.Start();
            }
        };
    }

    private void ShowToolWindow()
    {
        var window = new Form { Text = "QA Tool Window", ClientSize = new Size(260, 80), StartPosition = FormStartPosition.Manual, Location = new Point(700, 100) };
        var box = new TextBox { Name = "ToolBox", Bounds = new Rectangle(20, 20, 200, 24) };
        box.TextChanged += (_, _) => Record("tool-text", 0, box.Text);
        window.Controls.Add(box);
        window.Show(this);
        Activate();
    }

    private void Record(string kind, int value, string? text = null, object? extra = null)
    {
        var line = JsonSerializer.Serialize(new { kind, value, text, extra, clicks, doubleClicks, rightClicks, drops, textChanges });
        File.AppendAllText(oracle, line + "\n", new UTF8Encoding(false));
    }
}
