using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using NetVsMcp.Vsix.Capabilities.Automation;
using NetVsMcp.Vsix.Capabilities.WebDebugging;

namespace NetVsMcp.Vsix.Tests.Automation;

/// <summary>
/// Covers pure helper logic used by the web-debug/console automation capability services
/// (endpoint parsing, CDP target selection, console buffer formatting) that has no VS/COM/network
/// dependency. The former monolithic
/// AutomationCapabilityService, moving <c>CdpClient</c>/<c>CdpTarget</c> to top-level internal
/// types (CdpClient.cs) and <c>ResolveCdpEndpoint</c> to an internal static method on
/// WebDebugCapabilityService, both visible here via InternalsVisibleTo; FormatConsoleBuffer
/// remains private on ConsoleAutomationCapabilityService, so it's still invoked via reflection.
/// </summary>
public class AutomationCapabilityServiceHelperTests
{
    private static readonly Type ConsoleServiceType = typeof(ConsoleAutomationCapabilityService);

    private static Uri? ResolveCdpEndpoint(string? target) =>
        WebDebugCapabilityService.ResolveCdpEndpoint(target);

    private static string FormatConsoleBuffer(string raw, int width)
    {
        var method = ConsoleServiceType.GetMethod("FormatConsoleBuffer", BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException("FormatConsoleBuffer method not found.");
        return (string)method.Invoke(null, new object?[] { raw, width })!;
    }

    private static CdpTarget CreateCdpTarget(string? url, string? title, string? type, Uri webSocketUri) =>
        new(url, title, type, webSocketUri);

    private static CdpTarget? SelectTarget(IReadOnlyList<CdpTarget> targets, string? requestedUrl) =>
        CdpClient.SelectTarget(targets, requestedUrl);

    private static string? GetUrl(CdpTarget cdpTarget) => cdpTarget.Url;

    [Theory]
    [InlineData("9222", "http://127.0.0.1:9222/")]
    [InlineData("  9222  ", "http://127.0.0.1:9222/")]
    public void ResolveCdpEndpoint_BarePort_ResolvesToLocalhost(string input, string expected)
    {
        var result = ResolveCdpEndpoint(input);
        Assert.Equal(new Uri(expected), result);
    }

    [Fact]
    public void ResolveCdpEndpoint_HostAndPort_ResolvesToHttp()
    {
        var result = ResolveCdpEndpoint("example.com:9222");
        Assert.Equal(new Uri("http://example.com:9222"), result);
    }

    [Fact]
    public void ResolveCdpEndpoint_FullHttpUrl_PassesThrough()
    {
        var result = ResolveCdpEndpoint("http://localhost:9222/devtools");
        Assert.Equal(new Uri("http://localhost:9222/devtools"), result);
    }

    [Fact]
    public void ResolveCdpEndpoint_FullHttpsUrl_PassesThrough()
    {
        var result = ResolveCdpEndpoint("https://localhost:9222/devtools");
        Assert.Equal(new Uri("https://localhost:9222/devtools"), result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ResolveCdpEndpoint_NullOrWhitespace_ReturnsNull(string? input)
    {
        Assert.Null(ResolveCdpEndpoint(input));
    }

    [Fact]
    public void ResolveCdpEndpoint_PlainHostNoPort_ReturnsNull()
    {
        // No port and not a full http(s) URL -- nothing to resolve to.
        Assert.Null(ResolveCdpEndpoint("localhost"));
    }

    [Fact]
    public void ResolveCdpEndpoint_ZeroPort_IsNotTreatedAsPort()
    {
        // port > 0 is required, and "0" has no ':' either, so this falls through to null.
        Assert.Null(ResolveCdpEndpoint("0"));
    }

    [Fact]
    public void SelectTarget_EmptyCollection_ReturnsNull()
    {
        var result = SelectTarget(Array.Empty<CdpTarget>(), null);
        Assert.Null(result);
    }

    [Fact]
    public void SelectTarget_NoRequestedUrl_PrefersPageType()
    {
        var iframe = CreateCdpTarget("http://a", "A", "iframe", new Uri("ws://x/1"));
        var page = CreateCdpTarget("http://b", "B", "page", new Uri("ws://x/2"));

        var result = SelectTarget(new[] { iframe, page }, null);

        Assert.Equal("http://b", GetUrl(result!));
    }

    [Fact]
    public void SelectTarget_NoRequestedUrl_NoPageType_FallsBackToFirst()
    {
        var first = CreateCdpTarget("http://a", "A", "iframe", new Uri("ws://x/1"));
        var second = CreateCdpTarget("http://b", "B", "background_page", new Uri("ws://x/2"));

        var result = SelectTarget(new[] { first, second }, null);

        Assert.Equal("http://a", GetUrl(result!));
    }

    [Fact]
    public void SelectTarget_RequestedUrl_MatchesByUrlSubstring()
    {
        var page = CreateCdpTarget("http://localhost/page", "Page", "page", new Uri("ws://x/1"));
        var other = CreateCdpTarget("http://example.com/target", "Example", "page", new Uri("ws://x/2"));

        var result = SelectTarget(new[] { page, other }, "example.com");

        Assert.Equal("http://example.com/target", GetUrl(result!));
    }

    [Fact]
    public void SelectTarget_RequestedUrl_MatchesByTitleSubstring()
    {
        var page = CreateCdpTarget("http://localhost/a", "Widgets Dashboard", "page", new Uri("ws://x/1"));
        var other = CreateCdpTarget("http://localhost/b", "Other", "page", new Uri("ws://x/2"));

        var result = SelectTarget(new[] { page, other }, "widgets");

        Assert.Equal("http://localhost/a", GetUrl(result!));
    }

    [Fact]
    public void SelectTarget_RequestedUrl_NoMatch_FallsBackToPageType()
    {
        var page = CreateCdpTarget("http://localhost/a", "A", "page", new Uri("ws://x/1"));

        var result = SelectTarget(new[] { page }, "not-found-anywhere");

        Assert.Equal("http://localhost/a", GetUrl(result!));
    }

    [Fact]
    public void FormatConsoleBuffer_ShortText_ReturnsSingleTrimmedLine()
    {
        var result = FormatConsoleBuffer("hello   ", 80);
        Assert.Equal("hello", result);
    }

    [Fact]
    public void FormatConsoleBuffer_WrapsAtWidth()
    {
        var raw = new string('a', 10) + new string('b', 10);
        var result = FormatConsoleBuffer(raw, 10);

        Assert.Equal(new string('a', 10) + Environment.NewLine + new string('b', 10), result);
    }

    [Fact]
    public void FormatConsoleBuffer_TrimsTrailingWhitespacePerLine()
    {
        var raw = "abc       " + "def       ";
        var result = FormatConsoleBuffer(raw, 10);

        Assert.Equal("abc" + Environment.NewLine + "def", result);
    }

    [Fact]
    public void FormatConsoleBuffer_EmptyInput_ReturnsEmpty()
    {
        var result = FormatConsoleBuffer(string.Empty, 80);
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void NoConsoleMessage_NamesProcessCauseAndAlternative()
    {
        var message = ConsoleAutomationCapabilityService.NoConsoleMessage(1234, "AttachConsole failed: 6");

        Assert.Contains("1234", message);
        Assert.Contains("AttachConsole failed: 6", message);
        Assert.Contains("output_read", message);
    }

    [Theory]
    [InlineData("ab\n")]
    [InlineData("ab\r")]
    [InlineData("ab\r\n")]
    public void ToConsoleKeys_EveryLineEndingIsOneEnterKey(string text)
    {
        var keys = ConsoleAutomationCapabilityService.ToConsoleKeys(text);

        Assert.Equal(3, keys.Count);
        Assert.Equal(('a', (ushort)0, (ushort)0), keys[0]);
        Assert.Equal(('b', (ushort)0, (ushort)0), keys[1]);
        Assert.Equal(('\r', (ushort)0x0D, (ushort)0x1C), keys[2]);
    }

    [Fact]
    public void ToConsoleKeys_SeparatesLinesAndKeepsBlankLines()
    {
        var keys = ConsoleAutomationCapabilityService.ToConsoleKeys("x\n\ny\r\n");

        Assert.Equal(new[] { 'x', '\r', '\r', 'y', '\r' }, keys.Select(k => k.Character).ToArray());
        Assert.Equal(3, keys.Count(k => k.VirtualKey == 0x0D));
    }

    [Fact]
    public void ToConsoleKeys_EmptyText_HasNoKeys()
    {
        Assert.Empty(ConsoleAutomationCapabilityService.ToConsoleKeys(string.Empty));
    }

    [Fact]
    public void ConsoleWindowLine_NamesTheConsoleProcessLikeAWindowLine()
    {
        var line = ConsoleAutomationCapabilityService.ConsoleWindowLine(4242, 131072, "QaHelper");
        Assert.Equal("pid=4242; hwnd=131072; title=\"QaHelper\"; console=true", line);
    }

    [Theory]
    [InlineData("click")]
    [InlineData("invoke")]
    public void DisabledMessage_SaysNothingWasSent(string action)
    {
        var message = UiAutomationCapabilityService.DisabledMessage(action);

        Assert.Contains($"the {action} was not sent", message);
        Assert.Contains("enabled=false", message);
    }

    [Fact]
    public async Task GateMouseInput_TargetDisabledDuringActivation_SendsNothing()
    {
        var enabled = true;
        var gate = await UiAutomationCapabilityService.GateMouseInputAsync(
            () => enabled,
            () => { enabled = false; return Task.FromResult(true); }); // e.g. an OnActivated handler disables it

        Assert.Equal(UiAutomationCapabilityService.InputGate.Disabled, gate);
    }

    [Fact]
    public async Task GateMouseInput_TargetRemovedDuringActivation_SendsNothing()
    {
        bool? enabled = true;
        var gate = await UiAutomationCapabilityService.GateMouseInputAsync(
            () => enabled,
            () => { enabled = null; return Task.FromResult(true); });

        Assert.Equal(UiAutomationCapabilityService.InputGate.Gone, gate);
    }

    [Fact]
    public async Task GateMouseInput_DisabledTarget_NeverActivatesWindow()
    {
        var activations = 0;
        var gate = await UiAutomationCapabilityService.GateMouseInputAsync(
            () => false,
            () => { activations++; return Task.FromResult(true); });

        Assert.Equal(UiAutomationCapabilityService.InputGate.Disabled, gate);
        Assert.Equal(0, activations);
    }

    [Fact]
    public async Task GateMouseInput_CoveredTarget_IsCovered()
    {
        var gate = await UiAutomationCapabilityService.GateMouseInputAsync(() => true, () => Task.FromResult(false));

        Assert.Equal(UiAutomationCapabilityService.InputGate.Covered, gate);
    }

    [Fact]
    public async Task GateMouseInput_EnabledAndReachable_ReadsStateAgainBeforeSending()
    {
        var reads = 0;
        var gate = await UiAutomationCapabilityService.GateMouseInputAsync(
            () => { reads++; return true; },
            () => Task.FromResult(true));

        Assert.Equal(UiAutomationCapabilityService.InputGate.Send, gate);
        Assert.Equal(2, reads);
    }

    [Fact]
    public async Task GateMouseInput_WindowDisabledByModalDialog_IsBlockedWithoutActivation()
    {
        var activations = 0;
        var gate = await UiAutomationCapabilityService.GateMouseInputAsync(
            () => true,
            () => { activations++; return Task.FromResult(true); },
            () => false);

        Assert.Equal(UiAutomationCapabilityService.InputGate.Blocked, gate);
        Assert.Equal(0, activations);
    }

    [Fact]
    public void NextWaitSearchInterval_DoublesFromTheFirstIntervalUpToTheCap()
    {
        var interval = TimeSpan.Zero;
        var seen = new List<TimeSpan>();
        for (var i = 0; i < 6; i++)
        {
            interval = UiAutomationCapabilityService.NextWaitSearchInterval(interval);
            seen.Add(interval);
        }

        Assert.Equal(new[] { 0.5, 1, 2, 4, 4, 4 }, seen.Select(t => t.TotalSeconds));
    }

    [Fact]
    public void WaitSearchSchedule_StartsASearchAfterAnElementAppearingTwoSecondsIn()
    {
        // An element appears 2 s into a 5 s wait; a search must start after that and before the deadline.
        var start = TimeSpan.Zero;
        var interval = TimeSpan.Zero;
        var starts = new List<TimeSpan>();
        while (start < TimeSpan.FromSeconds(5))
        {
            starts.Add(start);
            interval = UiAutomationCapabilityService.NextWaitSearchInterval(interval);
            start += interval;
        }

        Assert.Contains(starts, s => s > TimeSpan.FromSeconds(2) && s < TimeSpan.FromSeconds(4.5));
    }

    [Fact]
    public void WaitSearchSchedule_KeepsStartingSearchesThroughALongWait()
    {
        // Past the cap the oldest search is replaced, so a 30 s wait still starts one at least every 4 s.
        var start = TimeSpan.Zero;
        var interval = TimeSpan.Zero;
        var starts = new List<TimeSpan>();
        while (start < TimeSpan.FromSeconds(30))
        {
            starts.Add(start);
            interval = UiAutomationCapabilityService.NextWaitSearchInterval(interval);
            start += interval;
        }

        Assert.True(starts.Count > UiAutomationCapabilityService.MaxWaitSearches);
        Assert.All(starts.Zip(starts.Skip(1), (a, b) => b - a), gap => Assert.True(gap <= UiAutomationCapabilityService.MaxWaitSearchInterval));
    }

    [Theory]
    [InlineData("https://localhost:55421/", "App", "localhost:55421", true)]
    [InlineData("about:blank", "Fixture page", "fixture page", true)]
    [InlineData("about:blank", "", "https://localhost:55421/", false)]
    [InlineData(null, null, "https://localhost:55421/", false)]
    public void MatchesRequestedUrl_ChecksTabUrlAndTitle(string? url, string? title, string requested, bool expected) =>
        Assert.Equal(expected, CdpClient.MatchesRequestedUrl(url, title, requested));
}
