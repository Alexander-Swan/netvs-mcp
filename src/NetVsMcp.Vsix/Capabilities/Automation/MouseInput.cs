using System;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;

namespace NetVsMcp.Vsix.Capabilities.Automation;

/// <summary>
/// Sends clicks and drags so that a user who moves the mouse meanwhile cannot move them: every event has its own
/// position, and the pointer is held there until the button event is delivered. Without that, a move of the user can
/// still get between the position and the button.
/// </summary>
internal static class MouseInput
{
    [Flags]
    internal enum Events : uint
    {
        Move = 0x0001,
        LeftDown = 0x0002,
        LeftUp = 0x0004,
        RightDown = 0x0008,
        RightUp = 0x0010,
        VirtualDesk = 0x4000,
        Absolute = 0x8000
    }

    public static bool Click(int x, int y, bool right, int count) =>
        SendHeldAt(x, y, ClickBlock(x, y, right, count, VirtualScreen()));

    public static bool Drag(int fromX, int fromY, int toX, int toY)
    {
        var block = DragBlock(fromX, fromY, toX, toY, VirtualScreen());
        return SendHeldAt(fromX, fromY, block.Take(1).ToArray()) && SendHeldAt(toX, toY, block.Skip(1).ToArray());
    }

    internal static Input[] ClickBlock(int x, int y, bool right, int count, Rectangle screen)
    {
        var down = At(x, y, right ? Events.RightDown : Events.LeftDown, screen);
        var up = At(x, y, right ? Events.RightUp : Events.LeftUp, screen);
        return Enumerable.Range(0, count).SelectMany(_ => new[] { down, up }).ToArray();
    }

    internal static Input[] DragBlock(int fromX, int fromY, int toX, int toY, Rectangle screen) =>
    [
        At(fromX, fromY, Events.LeftDown, screen),
        At(toX, toY, default, screen),
        At(toX, toY, Events.LeftUp, screen)
    ];

    private static Input At(int x, int y, Events button, Rectangle screen) => new()
    {
        X = Scale(x - screen.Left, screen.Width),
        Y = Scale(y - screen.Top, screen.Height),
        Flags = Events.Move | Events.Absolute | Events.VirtualDesk | button
    };

    // Windows divides the desktop into 65536 steps and rounds down, so round up to come back to the same pixel.
    private static int Scale(int pixel, int size) => (int)(((long)pixel * 65536 + size - 1) / size);

    private static bool SendHeldAt(int x, int y, Input[] block)
    {
        var restore = GetClipCursor(out var before);
        var pixel = new Bounds { Left = x, Top = y, Right = x + 1, Bottom = y + 1 };
        ClipCursor(ref pixel);
        try
        {
            return SendInput((uint)block.Length, block, Marshal.SizeOf(typeof(Input))) == block.Length;
        }
        finally
        {
            if (restore) ClipCursor(ref before);
            else ClipCursor(IntPtr.Zero);
        }
    }

    private static Rectangle VirtualScreen() =>
        new(GetSystemMetrics(76), GetSystemMetrics(77), GetSystemMetrics(78), GetSystemMetrics(79));

    /// <summary>INPUT with its MOUSEINPUT part. Type 0 is the mouse.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct Input
    {
        public IntPtr Type;
        public int X;
        public int Y;
        public uint Data;
        public Events Flags;
        public uint Time;
        public IntPtr ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Bounds
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [DllImport("user32.dll")]
    private static extern bool GetClipCursor(out Bounds bounds);

    [DllImport("user32.dll")]
    private static extern bool ClipCursor(ref Bounds bounds);

    [DllImport("user32.dll")]
    private static extern bool ClipCursor(IntPtr none);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint count, Input[] inputs, int size);

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int index);
}
