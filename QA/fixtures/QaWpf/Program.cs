using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;

namespace QaWpf;

// FX-WPF. AutomationIds: CountButton, CoveredButton (under the sibling Overlay), DisabledButton, LateButton (appears after
// 2 s), RemovedLater (removed after 3 s), OpenDialog (same-process modal), BigView (non-virtualized items: 5,000, or --rows <n>), BoundText
// (deliberately broken binding). Events go to oracle-wpf-<pid>.jsonl; "ready" records the CountButton screen rectangle
// that QaCover uses to cover it. --selftest exits after 4 s.
internal static class Program
{
    private static readonly string Oracle = Path.Combine(Directory.GetCurrentDirectory(), $"oracle-wpf-{Environment.ProcessId}.jsonl");
    private static int clicks, coveredClicks, overlayClicks, dialogs;

    [STAThread]
    private static int Main(string[] args)
    {
        var app = new Application();
        var window = new Window { Title = "QA WPF Fixture", Width = 640, Height = 520, Left = 700, Top = 100, WindowStartupLocation = WindowStartupLocation.Manual };
        AutomationProperties.SetAutomationId(window, "QaWpfFixture");
        var root = new StackPanel { Margin = new Thickness(16) };

        var count = Button("CountButton", "Count");
        count.Click += (_, _) => Record("click", ++clicks);
        root.Children.Add(count);

        // CoveredButton and Overlay share one grid cell; the overlay is drawn on top and receives the input.
        var cell = new Grid { Height = 40, Margin = new Thickness(0, 8, 0, 0) };
        var covered = Button("CoveredButton", "Covered");
        covered.Click += (_, _) => Record("covered-click", ++coveredClicks);
        var overlay = new Border { Background = new SolidColorBrush(Color.FromArgb(200, 40, 40, 40)), Child = new TextBlock { Text = "Overlay", Foreground = Brushes.White } };
        AutomationProperties.SetAutomationId(overlay, "Overlay");
        overlay.MouseLeftButtonDown += (_, _) => Record("overlay-click", ++overlayClicks);
        cell.Children.Add(covered);
        cell.Children.Add(overlay);
        root.Children.Add(cell);

        var disabled = Button("DisabledButton", "Disabled");
        disabled.IsEnabled = false;
        root.Children.Add(disabled);

        var removed = new TextBlock { Text = "Removed later", Margin = new Thickness(0, 8, 0, 0) };
        AutomationProperties.SetAutomationId(removed, "RemovedLater");
        root.Children.Add(removed);

        var dialog = Button("OpenDialog", "Open dialog");
        dialog.Click += (_, _) => Record("dialog", ++dialogs, MessageBox.Show(window, "QA modal dialog", "QA Dialog", MessageBoxButton.OKCancel).ToString());
        root.Children.Add(dialog);

        var bound = new TextBlock { Margin = new Thickness(0, 8, 0, 0) };
        AutomationProperties.SetAutomationId(bound, "BoundText");
        bound.DataContext = new { Existing = "ok" };
        bound.SetBinding(TextBlock.TextProperty, new Binding("DoesNotExist")); // deliberately broken binding
        root.Children.Add(bound);

        var big = new ListBox { Height = 120, Margin = new Thickness(0, 8, 0, 0) };
        AutomationProperties.SetAutomationId(big, "BigView");
        VirtualizingPanel.SetIsVirtualizing(big, false);
        var rowsAt = Array.IndexOf(args, "--rows");
        var rows = rowsAt < 0 ? 5000 : int.Parse(args[rowsAt + 1]);
        for (var i = 0; i < rows; i++)
        {
            var item = new ListBoxItem { Content = "Row " + i };
            AutomationProperties.SetAutomationId(item, "Row" + i);
            big.Items.Add(item);
        }
        root.Children.Add(big);

        window.Content = root;
        window.ContentRendered += (_, _) =>
        {
            var topLeft = count.PointToScreen(new Point(0, 0));
            var bottomRight = count.PointToScreen(new Point(count.ActualWidth, count.ActualHeight));
            Record("ready", 0, null, new { countButton = new { x = (int)topLeft.X, y = (int)topLeft.Y, width = (int)(bottomRight.X - topLeft.X), height = (int)(bottomRight.Y - topLeft.Y) }, bigViewItems = rows });
            After(2000, () =>
            {
                var late = Button("LateButton", "Late");
                root.Children.Insert(1, late);
                Record("late-shown", 1);
            });
            After(3000, () =>
            {
                root.Children.Remove(removed);
                Record("removed", 1);
            });
            if (args.Contains("--disable-on-activate"))
            {
                // REG-032: once the window has lost activation, the next activation disables CountButton inside the
                // Activated handler, i.e. while a tool is activating the window to reach a covered button.
                var armed = false;
                window.Deactivated += (_, _) => armed = true;
                window.Activated += (_, _) =>
                {
                    if (!armed || !count.IsEnabled) return;
                    count.IsEnabled = false;
                    Record("disabled-on-activate", 1);
                };
            }
            if (args.Contains("--selftest")) After(4000, () => window.Close());
        };
        return app.Run(window);
    }

    private static Button Button(string id, string text)
    {
        var button = new Button { Content = text, Margin = new Thickness(0, 8, 0, 0), Height = 32 };
        AutomationProperties.SetAutomationId(button, id);
        return button;
    }

    private static void After(int milliseconds, Action action)
    {
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(milliseconds) };
        timer.Tick += (_, _) => { timer.Stop(); action(); };
        timer.Start();
    }

    private static void Record(string kind, int value, string? text = null, object? extra = null)
    {
        var line = JsonSerializer.Serialize(new { kind, value, text, extra, clicks, coveredClicks, overlayClicks, dialogs, utc = DateTimeOffset.UtcNow.ToString("O") });
        File.AppendAllText(Oracle, line + "\n", new UTF8Encoding(false));
    }
}
