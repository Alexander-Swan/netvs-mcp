using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using EnvDTE;
using EnvDTE80;
using Microsoft.VisualStudio.Shell;
using Microsoft.Win32.SafeHandles;
using NetVsMcp.Vsix.Capabilities.Build;
using NetVsMcp.Vsix.Capabilities.Shared;
using VsProcess = EnvDTE.Process;

namespace NetVsMcp.Vsix.Capabilities.Automation;

/// <summary>
/// Win32-console P/Invoke automation (attach/read/write to a debuggee's console buffer) plus
/// Visual Studio output-window reading. Extracted from the former monolithic
/// AutomationCapabilityService. Falls back to
/// SendKeys-based window automation via <see cref="UiAutomationCapabilityService"/> when a
/// process has no attachable console.
/// </summary>
internal sealed class ConsoleAutomationCapabilityService
{
    private readonly AsyncPackage package;
    private readonly UiAutomationCapabilityService ui;
    // A process has one console: every attach in this process takes the same lock.
    private static readonly object consoleLock = new();

    public ConsoleAutomationCapabilityService(AsyncPackage package, UiAutomationCapabilityService ui)
    {
        this.package = package;
        this.ui = ui;
    }

    public async Task<AutomationResult> ConsoleReadAsync(AutomationRequest request, CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        var dte = await GetDteAsync();
        var processId = ResolveConsoleProcessId(dte, request);
        if (processId is not null)
        {
            // A specific process was resolved: its console is the only valid evidence. Output panes hold other text
            // (build, tests, debugger messages), so a process without a console is a failure, not a pane read.
            return TryReadConsoleBuffer(processId.Value, out var consoleText, out var consoleMessage)
                ? AutomationSupport.Success(request, consoleText, ("backend", "windows-console"), ("source", "debuggee-console"), ("processId", processId.Value.ToString()))
                : AutomationSupport.Failure(request, NoConsoleMessage(processId.Value, consoleMessage),
                    ("backend", "windows-console"), ("reason", "no-console"), ("processId", processId.Value.ToString()), ("consoleMessage", consoleMessage ?? string.Empty));
        }

        // No debugged process matches: fall back to Visual Studio's output panes, labeled as such.
        var text = await ReadOutputPaneAsync(dte, request.Target, ["Debug", "Tests", "Build"], cancellationToken);
        return AutomationSupport.Success(request, text, ("backend", "visual-studio-output"), ("source", "output-window"));
    }

    public async Task<AutomationResult> DiagnosticsBindingErrorsAsync(AutomationRequest request, CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        var dte = await GetDteAsync();
        var text = await ReadOutputPaneAsync(dte, request.Target, ["Debug", "XAML Binding Failures", "XAML Diagnostics", "Output"], cancellationToken);
        var lines = text
            .Split(new[] { "\r\n", "\n" }, StringSplitOptions.None)
            .Where(line => line.IndexOf("binding", StringComparison.OrdinalIgnoreCase) >= 0 ||
                           line.IndexOf("System.Windows.Data Error", StringComparison.OrdinalIgnoreCase) >= 0)
            .ToArray();
        return AutomationSupport.Success(request, string.Join(Environment.NewLine, lines), ("backend", "visual-studio-output"), ("matches", lines.Length.ToString()));
    }

    public async Task<AutomationResult> ConsoleSendAsync(AutomationRequest request, CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        var dte = await GetDteAsync();
        var processId = ResolveConsoleProcessId(dte, request);
        string? consoleMessage = null;
        if (processId is not null && TryWriteConsoleInput(processId.Value, request.Text ?? string.Empty, out consoleMessage))
        {
            return AutomationSupport.Success(request, null, ("backend", "windows-console"), ("processId", processId.Value.ToString()));
        }

        var target = await ui.ResolveTargetWindowAsync(request, cancellationToken);
        if (target is null)
        {
            return AutomationSupport.Failure(request, "No target window was found for console input.", ("backend", "sendkeys"), ("consoleMessage", consoleMessage ?? string.Empty));
        }

        if (!UiAutomationCapabilityService.TrySetForegroundWindow(target.Value.WindowHandle))
        {
            return AutomationSupport.Failure(request, "Unable to activate target window for console input.", ("backend", "sendkeys"));
        }

        SendKeys.SendWait(request.Text ?? string.Empty);
        return AutomationSupport.Success(request, null, ("backend", "sendkeys"), ("windowHandle", target.Value.WindowHandle.ToString()), ("consoleMessage", consoleMessage ?? string.Empty));
    }

    public async Task<AutomationResult> ConsoleGetInfoAsync(AutomationRequest request, CancellationToken cancellationToken)
    {
        var windows = await ui.ResolveTargetWindowsAsync(request, cancellationToken);
        var text = UiAutomationCapabilityService.SerializeWindows(windows);
        if (windows.Count == 0)
        {
            // A console window belongs to its host (conhost, or Windows Terminal), not to the console process, so
            // enumerating the process's own windows finds none. Its console still names the window.
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
            var processId = ResolveConsoleProcessId(await GetDteAsync(), request);
            if (processId is not null && TryGetConsoleWindow(processId.Value, out var hwnd))
                return AutomationSupport.Success(request, ConsoleWindowLine(processId.Value, hwnd, ReadWindowTitle(hwnd)),
                    ("backend", "process-window-enumeration"), ("windowCount", "1"), ("consoleWindow", "attached-console"));
        }

        return AutomationSupport.Success(request, text, ("backend", "process-window-enumeration"), ("windowCount", windows.Count.ToString()));
    }

    internal static string ConsoleWindowLine(int processId, long hwnd, string title) =>
        $"pid={processId}; hwnd={hwnd}; title=\"{title}\"; console=true";

    internal static bool TryGetConsoleWindow(int processId, out long hwnd)
    {
        lock (consoleLock)
        {
            using var standardHandles = new ConsoleStandardHandles();
            hwnd = 0;
            FreeConsole();
            if (!AttachConsole(processId))
                return false;
            try
            {
                hwnd = GetConsoleWindow().ToInt64();
                return hwnd != 0;
            }
            finally
            {
                FreeConsole();
            }
        }
    }

    private static string ReadWindowTitle(long hwnd)
    {
        var builder = new StringBuilder(512);
        return GetWindowText(new IntPtr(hwnd), builder, builder.Capacity) > 0 ? builder.ToString() : string.Empty;
    }

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetConsoleWindow();

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hwnd, StringBuilder text, int maxCount);

    private async Task<DTE> GetDteAsync()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        return await package.GetServiceAsync(typeof(DTE)) as DTE
            ?? throw new InvalidOperationException("Visual Studio DTE service is unavailable.");
    }

    private static int? ResolveConsoleProcessId(DTE dte, AutomationRequest request)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        if (int.TryParse(request.Target, out var targetProcessId) && targetProcessId > 0)
        {
            return targetProcessId;
        }

        foreach (VsProcess process in dte.Debugger.DebuggedProcesses)
        {
            if (string.IsNullOrWhiteSpace(request.Target) ||
                process.Name.IndexOf(request.Target ?? string.Empty, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return process.ProcessID;
            }
        }

        return null;
    }

    private async Task<string> ReadOutputPaneAsync(DTE dte, string? paneName, IReadOnlyCollection<string> fallbackPaneNames, CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        var panes = (dte as DTE2)?.ToolWindows?.OutputWindow?.OutputWindowPanes;
        if (panes is null)
        {
            return string.Empty;
        }

        OutputWindowPane? first = null;
        OutputWindowPane? fallback = null;
        for (var index = 1; index <= panes.Count; index++)
        {
            OutputWindowPane pane;
            string currentPaneName;
            string? currentPaneId;
            try
            {
                pane = panes.Item(index);
                currentPaneName = pane.Name;
                currentPaneId = pane.Guid;
            }
            catch (COMException)
            {
                // Some panes (e.g. ones never activated) can throw when queried; skip them.
                continue;
            }

            first ??= pane;
            var matchesRequestedPane = !string.IsNullOrWhiteSpace(paneName) &&
                (currentPaneName.IndexOf(paneName, StringComparison.OrdinalIgnoreCase) >= 0 ||
                 VisualStudioWellKnownNames.SameId(currentPaneId, VisualStudioWellKnownNames.OutputPane(paneName)));
            var matchesFallbackPane = false;
            foreach (var fallbackPaneName in fallbackPaneNames)
            {
                if (string.Equals(fallbackPaneName, currentPaneName, StringComparison.OrdinalIgnoreCase) ||
                    VisualStudioWellKnownNames.SameId(currentPaneId, VisualStudioWellKnownNames.OutputPane(fallbackPaneName)))
                {
                    matchesFallbackPane = true;
                    break;
                }
            }

            if (matchesRequestedPane)
            {
                return AutomationSupport.Truncate(await OutputPaneTextReader.ReadAsync(package, pane, cancellationToken));
            }
            if (matchesFallbackPane) fallback ??= pane;
        }

        var selected = fallback ?? first;
        return selected is null ? string.Empty : AutomationSupport.Truncate(await OutputPaneTextReader.ReadAsync(package, selected, cancellationToken));
    }

    internal static string NoConsoleMessage(int processId, string? consoleMessage) =>
        $"Process {processId} has no console that can be read ({consoleMessage ?? "unknown error"}). A GUI process or one whose " +
        "output is redirected has no console buffer; read Visual Studio output panes with output_read instead.";

    private bool TryReadConsoleBuffer(int processId, out string text, out string? message)
    {
        lock (consoleLock)
        {
            using var standardHandles = new ConsoleStandardHandles();
            text = string.Empty;
            message = null;
            FreeConsole();
            if (!AttachConsole(processId))
            {
                message = $"AttachConsole failed: {Marshal.GetLastWin32Error()}";
                return false;
            }

            try
            {
                // Standard streams may remain redirected after AttachConsole.
                using var output = OpenConsoleBuffer("CONOUT$");
                if (output.IsInvalid)
                {
                    message = "The attached process does not expose a console output handle.";
                    return false;
                }

                if (!GetConsoleScreenBufferInfo(output, out var info))
                {
                    message = $"GetConsoleScreenBufferInfo failed: {Marshal.GetLastWin32Error()}";
                    return false;
                }

                var width = Math.Max(1, (int)info.Size.X);
                var height = Math.Max(1, (int)info.Size.Y);
                var startY = Math.Max(0, info.CursorPosition.Y - Math.Min(height, 200) + 1);
                var length = (uint)Math.Min(width * (info.CursorPosition.Y - startY + 1), AutomationSupport.MaxTextChars);
                var builder = new StringBuilder((int)length);
                if (!ReadConsoleOutputCharacter(output, builder, length, new ConsoleCoord(0, (short)startY), out var read))
                {
                    message = $"ReadConsoleOutputCharacter failed: {Marshal.GetLastWin32Error()}";
                    return false;
                }

                text = FormatConsoleBuffer(builder.ToString(0, (int)read), width);
                return true;
            }
            finally
            {
                FreeConsole();
            }
        }
    }

    private bool TryWriteConsoleInput(int processId, string text, out string? message)
    {
        lock (consoleLock)
        {
            using var standardHandles = new ConsoleStandardHandles();
            message = null;
            FreeConsole();
            if (!AttachConsole(processId))
            {
                message = $"AttachConsole failed: {Marshal.GetLastWin32Error()}";
                return false;
            }

            try
            {
                using var input = OpenConsoleBuffer("CONIN$");
                if (input.IsInvalid)
                {
                    message = "The attached process does not expose a console input handle.";
                    return false;
                }

                var records = BuildConsoleInputRecords(text);
                if (records.Length == 0)
                {
                    return true;
                }

                if (!WriteConsoleInput(input, records, (uint)records.Length, out var written) || written != records.Length)
                {
                    message = $"WriteConsoleInput failed: {Marshal.GetLastWin32Error()}";
                    return false;
                }

                return true;
            }
            finally
            {
                FreeConsole();
            }
        }
    }

    private static ConsoleInputRecord[] BuildConsoleInputRecords(string text)
    {
        var keys = ToConsoleKeys(text);
        var records = new List<ConsoleInputRecord>(keys.Count * 2);
        foreach (var key in keys)
        {
            records.Add(ConsoleInputRecord.Key(key.Character, key.VirtualKey, key.ScanCode, keyDown: true));
            records.Add(ConsoleInputRecord.Key(key.Character, key.VirtualKey, key.ScanCode, keyDown: false));
        }

        return records.ToArray();
    }

    private const ushort VirtualKeyReturn = 0x0D;
    private const ushort ScanCodeReturn = 0x1C;

    /// <summary>
    /// Keys to write for text. A console's line editor submits a line only on an Enter key event, whose character is
    /// a carriage return: \n, \r and \r\n each become one Enter, so "text\n" submits a line as callers expect.
    /// Other characters carry no virtual-key code, which console line input accepts.
    /// </summary>
    internal static IReadOnlyList<(char Character, ushort VirtualKey, ushort ScanCode)> ToConsoleKeys(string text)
    {
        var keys = new List<(char, ushort, ushort)>(text.Length);
        for (var index = 0; index < text.Length; index++)
        {
            var ch = text[index];
            if (ch == '\r' || ch == '\n')
            {
                if (ch == '\r' && index + 1 < text.Length && text[index + 1] == '\n')
                {
                    index++;
                }

                keys.Add(('\r', VirtualKeyReturn, ScanCodeReturn));
                continue;
            }

            keys.Add((ch, 0, 0));
        }

        return keys;
    }

    private static string FormatConsoleBuffer(string raw, int width)
    {
        var lines = new List<string>();
        for (var index = 0; index < raw.Length; index += width)
        {
            var length = Math.Min(width, raw.Length - index);
            lines.Add(raw.Substring(index, length).TrimEnd());
        }

        return AutomationSupport.Truncate(string.Join(Environment.NewLine, lines).TrimEnd());
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AttachConsole(int processId);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool FreeConsole();

    private static SafeFileHandle OpenConsoleBuffer(string name)
    {
        const uint genericReadWrite = 0xC0000000;
        const uint shareReadWrite = 3;
        const uint openExisting = 3;
        return CreateFile(name, genericReadWrite, shareReadWrite, IntPtr.Zero, openExisting, 0, IntPtr.Zero);
    }

    [DllImport("kernel32.dll", EntryPoint = "CreateFileW", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern SafeFileHandle CreateFile(string name, uint access, uint share,
        IntPtr securityAttributes, uint creationDisposition, uint flags, IntPtr template);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetConsoleScreenBufferInfo(SafeFileHandle consoleOutput, out ConsoleScreenBufferInfo consoleScreenBufferInfo);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool ReadConsoleOutputCharacter(
        SafeFileHandle consoleOutput,
        StringBuilder character,
        uint length,
        ConsoleCoord readCoordinate,
        out uint numberOfCharsRead);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool WriteConsoleInput(
        SafeFileHandle consoleInput,
        ConsoleInputRecord[] buffer,
        uint length,
        out uint numberOfEventsWritten);

    private const short KeyEvent = 0x0001;

    [StructLayout(LayoutKind.Sequential)]
    private struct ConsoleCoord
    {
        public ConsoleCoord(short x, short y)
        {
            X = x;
            Y = y;
        }

        public short X;
        public short Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ConsoleSmallRect
    {
        public short Left;
        public short Top;
        public short Right;
        public short Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ConsoleScreenBufferInfo
    {
        public ConsoleCoord Size;
        public ConsoleCoord CursorPosition;
        public short Attributes;
        public ConsoleSmallRect Window;
        public ConsoleCoord MaximumWindowSize;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ConsoleKeyEventRecord
    {
        [MarshalAs(UnmanagedType.Bool)]
        public bool KeyDown;
        public ushort RepeatCount;
        public ushort VirtualKeyCode;
        public ushort VirtualScanCode;
        public char UnicodeChar;
        public uint ControlKeyState;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ConsoleInputRecord
    {
        public short EventType;
        public ConsoleKeyEventRecord KeyEvent;

        public static ConsoleInputRecord Key(char character, ushort virtualKey, ushort scanCode, bool keyDown) =>
            new()
            {
                EventType = ConsoleAutomationCapabilityService.KeyEvent,
                KeyEvent = new ConsoleKeyEventRecord
                {
                    KeyDown = keyDown,
                    RepeatCount = 1,
                    VirtualKeyCode = virtualKey,
                    VirtualScanCode = scanCode,
                    UnicodeChar = character
                }
            };
    }
}
