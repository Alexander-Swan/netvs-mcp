using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;

namespace NetVsMcp.E2E.Infrastructure.VisualStudio;

internal sealed record DesktopWindow(nint Handle, string Title, int Left, int Top, int Right, int Bottom, bool Visible)
{
    public bool Contains(long x, long y) => Left <= x && x < Right && Top <= y && y < Bottom;
}

/// <summary>Top-level windows as Windows reports them.</summary>
internal static partial class NativeWindows
{
    private const int Show = 5;
    private const int RestoreWithoutActivating = 4;
    private const uint NoMoveNoSizeNoActivate = 0x13;
    private const uint NoMoveNoOrderNoActivate = 0x16;

    public static IReadOnlyList<DesktopWindow> Of(int pid)
    {
        var found = new List<DesktopWindow>();

        EnumWindows((handle, _) =>
        {
            GetWindowThreadProcessId(handle, out var owner);

            if (owner == pid)
            {
                var title = new char[1024];
                var length = GetWindowText(handle, title, title.Length);

                GetWindowRect(handle, out var rectangle);

                found.Add(
                    new DesktopWindow(
                        handle,
                        new string(title, 0, length),
                        rectangle.Left,
                        rectangle.Top,
                        rectangle.Right,
                        rectangle.Bottom,
                        IsWindowVisible(handle)));
            }

            return true;
        }, 0);

        return found;
    }

    public static void MakeVisible(DesktopWindow window) => ShowWindowAsync(window.Handle, Show);

    public static void MakeTopmost(DesktopWindow window) =>
        SetWindowPos(window.Handle, -1, 0, 0, 0, 0, NoMoveNoSizeNoActivate);

    /// <summary>
    /// Restores a minimized window and puts it above all ordinary ones, without leaving it topmost or giving it the
    /// keyboard.
    /// </summary>
    public static void Raise(DesktopWindow window)
    {
        if (IsIconic(window.Handle))
        {
            ShowWindow(window.Handle, RestoreWithoutActivating);
        }

        MakeTopmost(window);
        SetWindowPos(window.Handle, -2, 0, 0, 0, 0, NoMoveNoSizeNoActivate);
    }

    /// <summary>
    /// Makes a window the active one, also while the user works in another. Windows allows that only to a thread that
    /// shares its input with the active window's thread.
    /// </summary>
    public static bool Activate(DesktopWindow window)
    {
        Raise(window);

        var current = GetCurrentThreadId();
        var active = GetWindowThreadProcessId(GetForegroundWindow(), out _);
        var attached = active != current && AttachThreadInput(current, active, true);

        try
        {
            return SetForegroundWindow(window.Handle);
        }
        finally
        {
            if (attached)
            {
                AttachThreadInput(current, active, false);
            }
        }
    }

    /// <summary>
    /// Makes a process the active one. While someone uses the computer, Windows keeps their window active and in front.
    /// Clicks and keys then miss the process, and it never notices that it loses the focus.
    /// </summary>
    public static async Task ActivateAsync(int process, string name)
    {
        var active = await Wait.UntilAsync(() =>
        {
            if (ForegroundProcess() != process && Of(process).FirstOrDefault(window => window.Visible) is { } window)
            {
                Activate(window);
            }

            return ForegroundProcess() == process;
        }, TimeSpan.FromSeconds(5));

        if (!active)
        {
            throw new BlockedException($"{name} did not become the active window; process {ForegroundProcess()} has "
                + "the focus. Leave the computer alone during desktop tests.");
        }
    }

    /// <summary>The process that owns the window a click at this point would reach.</summary>
    public static int ProcessAt(int x, int y)
    {
        GetWindowThreadProcessId(WindowFromPoint(new Point { X = x, Y = y }), out var pid);

        return pid;
    }

    /// <summary>The process whose window has the foreground, or 0.</summary>
    public static int ForegroundProcess()
    {
        GetWindowThreadProcessId(GetForegroundWindow(), out var pid);

        return pid;
    }

    public static void Resize(
        nint window,
        int width,
        int height) => SetWindowPos(window, 0, 0, 0, width, height, NoMoveNoOrderNoActivate);

    public static void PressSpace(nint window)
    {
        PostMessage(window, 0x100, 0x20, 0x390001);
        PostMessage(window, 0x101, 0x20, unchecked((nint)0xC0390001L));
    }

    /// <summary>A picture of one window, also where other windows cover it.</summary>
    public static void SavePicture(nint window, string path)
    {
        GetWindowRect(window, out var rectangle);

        Save(
            path,
            rectangle.Right - rectangle.Left,
            rectangle.Bottom - rectangle.Top,
            (target, _) => PrintWindow(window, target, 2));
    }

    /// <summary>A picture of the screen in the area of a window.</summary>
    public static void SaveScreen(DesktopWindow area, string path)
    {
        var (width, height) = (area.Right - area.Left, area.Bottom - area.Top);

        Save(
            path,
            width,
            height,
            (target, screen) => BitBlt(target, 0, 0, width, height, screen, area.Left, area.Top, 0xCC0020));
    }

    internal static void Save(string path, int width, int height, Func<nint, nint, bool> draw)
    {
        var screen = GetDC(0);
        var target = CreateCompatibleDC(screen);
        var bitmap = CreateCompatibleBitmap(screen, width, height);
        var previous = SelectObject(target, bitmap);

        try
        {
            if (!draw(target, screen))
            {
                throw new InvalidOperationException($"No picture could be taken for {path}.");
            }

            SelectObject(target, previous);

            var encoder = new PngBitmapEncoder { Frames = { BitmapFrame.Create(
                Imaging.CreateBitmapSourceFromHBitmap(
                    bitmap,
                    0,
                    Int32Rect.Empty,
                    BitmapSizeOptions.FromEmptyOptions())) } };

            using var file = File.Create(path);
            encoder.Save(file);
        }
        finally
        {
            DeleteDC(target);
            DeleteObject(bitmap);
            ReleaseDC(0, screen);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Rectangle { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct Point { public int X, Y; }

    [return: MarshalAs(UnmanagedType.Bool)]
    private delegate bool WindowCallback(nint window, nint parameter);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool EnumWindows(WindowCallback callback, nint parameter);

    [LibraryImport("user32.dll")]
    private static partial uint GetWindowThreadProcessId(nint window, out int processId);

    [LibraryImport("user32.dll", EntryPoint = "GetWindowTextW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int GetWindowText(nint window, [Out] char[] text, int length);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetWindowRect(nint window, out Rectangle rectangle);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsWindowVisible(nint window);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ShowWindowAsync(nint window, int command);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);

    [LibraryImport("user32.dll")]
    private static partial nint WindowFromPoint(Point point);

    [LibraryImport("user32.dll", EntryPoint = "PostMessageW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool PostMessage(nint window, uint message, nint first, nint second);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool PrintWindow(nint window, nint target, uint flags);

    [LibraryImport("user32.dll")]
    private static partial nint GetForegroundWindow();

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetForegroundWindow(nint window);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AttachThreadInput(uint thread, uint to, [MarshalAs(UnmanagedType.Bool)] bool attach);

    [LibraryImport("kernel32.dll")]
    private static partial uint GetCurrentThreadId();

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsIconic(nint window);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ShowWindow(nint window, int command);

    [LibraryImport("user32.dll")]
    private static partial nint GetDC(nint window);

    [LibraryImport("user32.dll")]
    private static partial int ReleaseDC(nint window, nint context);

    [LibraryImport("gdi32.dll")]
    private static partial nint CreateCompatibleDC(nint context);

    [LibraryImport("gdi32.dll")]
    private static partial nint CreateCompatibleBitmap(nint context, int width, int height);

    [LibraryImport("gdi32.dll")]
    private static partial nint SelectObject(nint context, nint item);

    [LibraryImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool BitBlt(
        nint target,
        int x,
        int y,
        int width,
        int height,
        nint source,
        int left,
        int top,
        uint operation);

    [LibraryImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DeleteDC(nint context);

    [LibraryImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DeleteObject(nint item);
}
