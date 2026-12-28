using System;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using NetVsMcp.Vsix.Capabilities.Automation;

namespace NetVsMcp.Vsix.Tests.Automation;

public class MouseInputTests
{
    private const MouseInput.Events Position = MouseInput.Events.Move | MouseInput.Events.Absolute | MouseInput.Events.VirtualDesk;

    [Theory]
    [InlineData(false, 1, MouseInput.Events.LeftDown, MouseInput.Events.LeftUp)]
    [InlineData(false, 2, MouseInput.Events.LeftDown, MouseInput.Events.LeftUp)]
    [InlineData(true, 1, MouseInput.Events.RightDown, MouseInput.Events.RightUp)]
    public void EveryEventOfAClickCarriesItsPosition(bool right, int count, object down, object up)
    {
        var block = MouseInput.ClickBlock(188, 167, right, count, new Rectangle(0, 0, 1920, 1080));
        var pair = new[] { Position | (MouseInput.Events)down, Position | (MouseInput.Events)up };
        Assert.Equal(Enumerable.Repeat(pair, count).SelectMany(events => events), block.Select(input => input.Flags));
        Assert.Single(block.Select(input => (input.X, input.Y)).Distinct());
    }

    [Fact]
    public void ADragPressesAtTheStartAndReleasesAtTheEnd()
    {
        var screen = new Rectangle(0, 0, 1920, 1080);
        var block = MouseInput.DragBlock(10, 20, 300, 400, screen);
        Assert.Equal(new[] { Position | MouseInput.Events.LeftDown, Position, Position | MouseInput.Events.LeftUp }, block.Select(input => input.Flags));
        Assert.Equal(new[] { new Point(10, 20), new Point(300, 400), new Point(300, 400) }, block.Select(input => PixelOf(input, screen)));
    }

    [Theory]
    [InlineData(0, 0, 1920, 1080)]
    [InlineData(-2560, -300, 6400, 2160)]
    public void EveryPixelIsHitExactly(int left, int top, int width, int height)
    {
        var screen = new Rectangle(left, top, width, height);
        for (var step = 0; step < Math.Max(width, height); step++)
        {
            var pixel = new Point(left + Math.Min(step, width - 1), top + Math.Min(step, height - 1));
            Assert.Equal(pixel, PixelOf(MouseInput.ClickBlock(pixel.X, pixel.Y, false, 1, screen)[0], screen));
        }
    }

    [Fact]
    public void TheLayoutIsTheOneWindowsExpects() =>
        Assert.Equal(IntPtr.Size == 8 ? 40 : 28, Marshal.SizeOf(typeof(MouseInput.Input)));

    private static Point PixelOf(MouseInput.Input input, Rectangle screen) =>
        new((int)((long)input.X * screen.Width / 65536) + screen.Left, (int)((long)input.Y * screen.Height / 65536) + screen.Top);
}
