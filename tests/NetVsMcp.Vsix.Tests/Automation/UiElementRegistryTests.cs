using System;
using NetVsMcp.Vsix.Capabilities.Automation;

namespace NetVsMcp.Vsix.Tests.Automation;

public class UiElementRegistryTests
{
    private sealed class FakeElement
    {
        public bool Alive { get; set; } = true;
    }

    [Fact]
    public void WindowlessElement_ResolvesToTheRegisteredElement()
    {
        var stored = new FakeElement();

        var resolved = UiAutomationCapabilityService.ResolveRegisteredElement(stored, 0, e => e.Alive,
            _ => throw new ArgumentException("hwnd cannot be IntPtr.Zero"));

        Assert.Same(stored, resolved);
    }

    [Fact]
    public void LiveElementWithWindow_IsNotLookedUpAgain()
    {
        var stored = new FakeElement();
        var lookups = 0;

        var resolved = UiAutomationCapabilityService.ResolveRegisteredElement(stored, 42, e => e.Alive,
            _ => { lookups++; return new FakeElement(); });

        Assert.Same(stored, resolved);
        Assert.Equal(0, lookups);
    }

    [Fact]
    public void GoneElementWithWindow_IsFoundAgainFromItsWindow()
    {
        var fresh = new FakeElement();

        var resolved = UiAutomationCapabilityService.ResolveRegisteredElement(new FakeElement { Alive = false }, 42,
            e => e.Alive, hwnd => hwnd == 42 ? fresh : null);

        Assert.Same(fresh, resolved);
    }

    [Fact]
    public void GoneWindowlessElement_NoLongerResolves()
    {
        var resolved = UiAutomationCapabilityService.ResolveRegisteredElement(new FakeElement { Alive = false }, 0,
            e => e.Alive, _ => throw new ArgumentException("hwnd cannot be IntPtr.Zero"));

        Assert.Null(resolved);
    }

    [Fact]
    public void ClosedWindow_NoLongerResolves()
    {
        var resolved = UiAutomationCapabilityService.ResolveRegisteredElement(new FakeElement { Alive = false }, 42,
            e => e.Alive, _ => throw new System.Windows.Automation.ElementNotAvailableException());

        Assert.Null(resolved);
    }
}
