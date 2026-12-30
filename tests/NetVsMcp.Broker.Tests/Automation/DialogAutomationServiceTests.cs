using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Threading;
using NetVsMcp.Broker.Services;

namespace NetVsMcp.Broker.Tests.Automation;

public sealed class DialogAutomationServiceTests
{
    /// <summary>Has the class name that UI Automation reports for Visual Studio's floating windows.</summary>
    private sealed class FloatingWindow : Window
    {
        protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

        private sealed class Peer(Window window) : WindowAutomationPeer(window)
        {
            protected override string GetClassNameCore() => "FloatingWindow";
        }
    }

    [Fact]
    public async Task HotReloadWorkflowIsDiscoverableWithoutNativeModalFlags()
    {
        var ready = new TaskCompletionSource<Window>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            // As in Visual Studio, the window belongs to a main window that stays enabled. The main window has the
            // same class name, but it is no dialog, whatever it contains. (ShowInTaskbar = false would give it a hidden owner.)
            var owner = new Window { Title = "Workflow owner", Width = 240, Height = 120 };
            owner.Content = WorkflowControls(owner);
            owner.Show();
            var window = new Window { Title = "Localized workflow", Width = 300, Height = 200, ShowInTaskbar = false, Owner = owner };
            window.Content = WorkflowControls(window);
            window.Loaded += (_, _) => ready.TrySetResult(window);
            window.Closed += (_, _) => Dispatcher.CurrentDispatcher.BeginInvokeShutdown(DispatcherPriority.Send);
            window.Show();
            Dispatcher.Run();
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        var window = await ready.Task.WaitAsync(TimeSpan.FromSeconds(10));
        try
        {
            await Task.Run(() =>
            {
                var service = new DialogAutomationService();
                var listed = service.List(Environment.ProcessId, default);
                Assert.DoesNotContain(listed, d => d.Title == "Workflow owner");
                var dialog = Assert.Single(listed, d => d.Title == "Localized workflow");
                var button = Assert.Single(dialog.Buttons, b => b.Name == "DisableButton");
                Assert.True(service.Respond(Environment.ProcessId, dialog.DialogId, button.ButtonId, default));
            }).WaitAsync(TimeSpan.FromSeconds(15));
        }
        finally
        {
            if (window.Dispatcher.HasShutdownStarted == false)
                await window.Dispatcher.InvokeAsync(window.Close, DispatcherPriority.Send);
        }
    }

    private static StackPanel WorkflowControls(Window window)
    {
        var panel = new StackPanel();
        var message = new TextBlock { Text = "Changes could not be applied" };
        AutomationProperties.SetAutomationId(message, "CommitErrorMessageTextBlock");
        panel.Children.Add(message);
        foreach (var id in new[] { "EditButton", "DisableButton", "StopButton" })
        {
            var button = new Button { Content = id };
            AutomationProperties.SetAutomationId(button, id);
            button.Click += (_, _) => window.Close();
            panel.Children.Add(button);
        }
        return panel;
    }

    [Theory]
    [InlineData("Save changes?", "Save changes?", false)]
    [InlineData("", "", false)]
    public void Message_KeepsShortTexts(string text, string expected, bool cut)
    {
        Assert.Equal(expected, DialogAutomationService.LimitMessage(text, out var truncated));
        Assert.Equal(cut, truncated);
    }

    [Fact]
    public void Message_IsCutAtItsLimit()
    {
        var limit = DialogAutomationService.MaxMessageLength;

        Assert.Equal(limit, DialogAutomationService.LimitMessage(new string('a', limit), out var truncated).Length);
        Assert.False(truncated);

        var cut = DialogAutomationService.LimitMessage(new string('a', limit + 1), out truncated);
        Assert.Equal(limit, cut.Length);
        Assert.EndsWith("…", cut);
        Assert.True(truncated);

        // A character of two code units is not split.
        cut = DialogAutomationService.LimitMessage(new string('a', limit - 2) + "😀😀", out _);
        Assert.False(char.IsHighSurrogate(cut[^2]));
    }

    [Fact]
    public async Task ModalDialog_ListsTextAndButtons_KeepsIdsAcrossListings_InvokesButtonOnce()
    {
        var ready = new TaskCompletionSource<Window>(TaskCreationOptions.RunContinuationsAsynchronously);
        var closed = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                var owner = new Window { Title = "Dialog test owner", Width = 240, Height = 120, ShowInTaskbar = false };
                var dialog = new Window { Title = "Modal dialog test", Width = 240, Height = 400, ShowInTaskbar = false };
                var panel = new StackPanel();
                panel.Children.Add(new TextBlock { Text = "Save test changes?" });
                // More rows than the search visits: the buttons behind the list have to be found all the same.
                var rows = new ListView { Height = 60, View = new GridView { Columns = { new GridViewColumn { Header = "Process" } } } };
                var plain = new ListBox { Height = 60 };
                var tree = new TreeView { Height = 60 };
                VirtualizingPanel.SetIsVirtualizing(rows, false);
                foreach (var row in Enumerable.Range(0, 600))
                    rows.Items.Add($"secret.exe --row {row}");
                plain.Items.Add("secret.exe --list");
                tree.Items.Add(new TreeViewItem { Header = "secret.exe --tree" });
                panel.Children.Add(rows);
                panel.Children.Add(plain);
                panel.Children.Add(tree);
                var button = new Button { Content = "Cancel" };
                button.Click += (_, _) => dialog.Close();
                panel.Children.Add(button);
                panel.Children.Add(new Button { Content = "Unavailable", IsEnabled = false });
                dialog.Content = panel;
                dialog.Loaded += (_, _) => ready.TrySetResult(dialog);
                owner.Show();
                dialog.Owner = owner;
                // A floating tool window: the dialog disables its owner, so it looks modal too.
                new FloatingWindow { Title = "Floating window test", Width = 200, Height = 100, ShowInTaskbar = false, Owner = owner }.Show();
                try { dialog.ShowDialog(); }
                finally { owner.Close(); }
                closed.TrySetResult(true);
            }
            catch (Exception ex) { ready.TrySetException(ex); closed.TrySetException(ex); }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Window? window = null;
        try
        {
            window = await ready.Task.WaitAsync(TimeSpan.FromSeconds(10));
            var service = new DialogAutomationService();
            await Task.Run(() =>
            {
                var listed = service.List(Environment.ProcessId, default);
                Assert.DoesNotContain(listed, d => d.Title == "Dialog test owner");
                Assert.DoesNotContain(listed, d => d.Title == "Floating window test");
                var first = Assert.Single(listed, d => d.Title == "Modal dialog test");
                Assert.Contains("Save test changes?", first.Message);
                Assert.DoesNotContain("secret.exe", first.Message);
                Assert.False(first.Truncated);
                Assert.False(Assert.Single(first.Buttons, b => b.Name == "Unavailable").IsEnabled);
                var firstButton = Assert.Single(first.Buttons, b => b.Name == "Cancel");
                Assert.True(firstButton.IsEnabled);
                Assert.Throws<KeyNotFoundException>(() => service.Respond(Environment.ProcessId + 1, first.DialogId, firstButton.ButtonId, default));
                // Listing again (as debug_status and blocked operations do) keeps the IDs of the same open dialog.
                var current = Assert.Single(service.List(Environment.ProcessId, default), d => d.Title == "Modal dialog test");
                var currentButton = Assert.Single(current.Buttons, b => b.Name == "Cancel");
                Assert.Equal(first.DialogId, current.DialogId);
                Assert.Equal(firstButton.ButtonId, currentButton.ButtonId);
                Assert.True(service.Respond(Environment.ProcessId, current.DialogId, currentButton.ButtonId, default));
                Assert.Throws<KeyNotFoundException>(() => service.Respond(Environment.ProcessId, current.DialogId, currentButton.ButtonId, default));
            }).WaitAsync(TimeSpan.FromSeconds(15));
            await closed.Task.WaitAsync(TimeSpan.FromSeconds(5));
        }
        finally
        {
            if (window is not null && !closed.Task.IsCompleted)
                await window.Dispatcher.InvokeAsync(window.Close, DispatcherPriority.Send);
        }
    }
}
