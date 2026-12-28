using System;
using System.Diagnostics;
using NetVsMcp.Vsix.Capabilities.Automation;
using Xunit;

namespace NetVsMcp.Vsix.Tests.Automation;

[Collection("Console standard handles")]
public sealed class ConsoleWindowAttachTests
{
    [Fact]
    public void TryGetConsoleWindow_FindsTheWindowOfAProcessThatOwnsNone()
    {
        // A console process's window belongs to conhost, so window enumeration of the process itself finds nothing.
        using var console = Process.Start(new ProcessStartInfo("cmd.exe", "/c ping -n 30 127.0.0.1 >nul")
        {
            UseShellExecute = true,
            WindowStyle = ProcessWindowStyle.Hidden
        })!;
        try
        {
            var found = false;
            long hwnd = 0;
            for (var attempt = 0; attempt < 50 && !found; attempt++)
            {
                found = ConsoleAutomationCapabilityService.TryGetConsoleWindow(console.Id, out hwnd);
                if (!found) System.Threading.Thread.Sleep(100);
            }

            Assert.True(found);
            Assert.NotEqual(0, hwnd);
            Console.Out.Flush();  // the caller's standard handles survive the attach
        }
        finally
        {
            try { console.Kill(); } catch (InvalidOperationException) { }
        }
    }

    [Fact]
    public void TryGetConsoleWindow_FailsForAnExitedProcess()
    {
        using var exited = Process.Start(new ProcessStartInfo("cmd.exe", "/c exit 0") { UseShellExecute = false, CreateNoWindow = true })!;
        exited.WaitForExit();

        Assert.False(ConsoleAutomationCapabilityService.TryGetConsoleWindow(exited.Id, out var hwnd));
        Assert.Equal(0, hwnd);
    }
}
