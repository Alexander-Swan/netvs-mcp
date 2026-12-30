using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Automation;
using System.Windows.Forms;
using EnvDTE;
using Microsoft.VisualStudio.Shell;
using DiagnosticsProcess = System.Diagnostics.Process;
using Task = System.Threading.Tasks.Task;
using VsProcess = EnvDTE.Process;

namespace NetVsMcp.Vsix.Capabilities.Automation;

/// <summary>
/// Desktop UI Automation (UIA) backend: window discovery/capture, element tree traversal and
/// find, and simulated mouse/keyboard input. Extracted from the former monolithic
/// AutomationCapabilityService.
/// </summary>
internal sealed class UiAutomationCapabilityService
{
    private const int MaxTreeDepth = 4;
    private const int MaxTreeNodes = 200;

    private readonly AsyncPackage package;
    private readonly object elementsLock = new();
    private readonly Dictionary<string, ElementRef> elements = new(StringComparer.OrdinalIgnoreCase);
    private readonly Queue<string> elementOrder = new();

    // Every lookup registers an ID, so keep only the most recent ones over a long session.
    internal const int MaxRegisteredElements = 4096;
    private int nextElementId;

    public UiAutomationCapabilityService(AsyncPackage package)
    {
        this.package = package;
    }

    public async Task<AutomationResult> UiCaptureWindowAsync(AutomationRequest request, CancellationToken cancellationToken)
    {
        var target = await ResolveTargetWindowAsync(request, cancellationToken);
        if (target is null)
        {
            return AutomationSupport.Failure(request, "No target window was found to capture.", ("backend", "screen-capture"));
        }

        return CaptureRectangle(request, target.Value.Bounds, ("windowHandle", target.Value.WindowHandle.ToString()));
    }

    public Task<AutomationResult> UiCaptureRegionAsync(AutomationRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (request.Width.GetValueOrDefault() <= 0 || request.Height.GetValueOrDefault() <= 0)
        {
            return Task.FromResult(AutomationSupport.Failure(request, "Capture width and height must be greater than zero.", ("backend", "screen-capture")));
        }

        return Task.FromResult(CaptureRectangle(
            request,
            new Rectangle(request.X.GetValueOrDefault(), request.Y.GetValueOrDefault(), request.Width!.Value, request.Height!.Value)));
    }

    public async Task<AutomationResult> UiSnapshotAsync(AutomationRequest request, CancellationToken cancellationToken)
    {
        var windows = await ResolveTargetWindowsAsync(request, cancellationToken);
        var text = SerializeWindows(windows);
        return AutomationSupport.Success(request, text, ("backend", "uia"), ("windowCount", windows.Count.ToString()));
    }

    public async Task<AutomationResult> UiGetTreeAsync(AutomationRequest request, CancellationToken cancellationToken)
    {
        var roots = await ResolveAutomationRootsAsync(request, cancellationToken);
        var builder = new StringBuilder();
        var count = 0;
        foreach (var root in roots)
        {
            AppendElementTree(root, 0, builder, ref count, cancellationToken);
            if (count >= MaxTreeNodes)
            {
                break;
            }
        }

        return AutomationSupport.Success(request, builder.ToString(), ("backend", "uia"), ("nodeCount", count.ToString()));
    }

    public async Task<AutomationResult> UiFindElementsAsync(AutomationRequest request, CancellationToken cancellationToken)
    {
        var matches = await FindElementsAsync(request, firstOnly: false, cancellationToken);
        return AutomationSupport.Success(request, SerializeElements(matches), ("backend", "uia"), ("matchCount", matches.Count.ToString()));
    }

    public async Task<AutomationResult> UiGetElementAsync(AutomationRequest request, CancellationToken cancellationToken)
    {
        var match = (await FindElementsAsync(request, firstOnly: true, cancellationToken)).FirstOrDefault();
        return match.Element is null
            ? AutomationSupport.Failure(request, "No matching UI element was found.", ("backend", "uia"))
            : AutomationSupport.Success(request, SerializeElement(match), ("backend", "uia"), ("elementId", ElementId(match)));
    }

    public Task<AutomationResult> UiClickAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        ClickElementAsync(request, MouseClickKind.Left, 1, cancellationToken);

    public Task<AutomationResult> UiDoubleClickAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        ClickElementAsync(request, MouseClickKind.Left, 2, cancellationToken);

    public Task<AutomationResult> UiRightClickAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        ClickElementAsync(request, MouseClickKind.Right, 1, cancellationToken);

    public async Task<AutomationResult> UiDragAsync(AutomationRequest request, CancellationToken cancellationToken)
    {
        var match = await ResolveElementAsync(request, cancellationToken);
        if (match.Element is null)
        {
            return AutomationSupport.Failure(request, "No matching UI element was found for drag.", ("backend", "uia-input"));
        }

        var from = Center(match.Element.Current.BoundingRectangle);
        var element = match.Element;
        var gate = await GateMouseInputAsync(() => ReadEnabled(element), () => EnsurePointReachesElementAsync(element, from, cancellationToken),
            () => WindowAcceptsInput(element));
        if (gate != InputGate.Send)
        {
            return GateFailure(request, gate, "drag");
        }

        var toX = request.X ?? (int)from.X;
        var toY = request.Y ?? (int)from.Y;
        if (!MouseInput.Drag((int)from.X, (int)from.Y, toX, toY))
        {
            return InputRejected(request, "drag");
        }

        return AutomationSupport.Success(request, null, ("backend", "uia-input"), ("elementId", ElementId(match)));
    }

    public async Task<AutomationResult> UiSetValueAsync(AutomationRequest request, CancellationToken cancellationToken)
    {
        var match = await ResolveElementAsync(request, cancellationToken);
        if (match.Element is null)
        {
            return AutomationSupport.Failure(request, "No matching UI element was found for value mutation.", ("backend", "uia"));
        }

        if (!IsEnabled(match.Element))
        {
            return DisabledFailure(request, "value change", "uia");
        }

        if (match.Element.TryGetCurrentPattern(ValuePattern.Pattern, out var valuePatternObject) &&
            valuePatternObject is ValuePattern valuePattern)
        {
            valuePattern.SetValue(request.Text ?? string.Empty);
            return AutomationSupport.Success(request, null, ("backend", "uia-value-pattern"), ("elementId", ElementId(match)));
        }

        if (TrySetForegroundWindow(WindowFromElement(match.Element)))
        {
            SendKeys.SendWait("^a");
            SendKeys.SendWait(request.Text ?? string.Empty);
            return AutomationSupport.Success(request, null, ("backend", "sendkeys-fallback"), ("elementId", ElementId(match)));
        }

        return AutomationSupport.Failure(request, "Element does not expose ValuePattern and could not be activated.", ("backend", "uia"));
    }

    public async Task<AutomationResult> UiInvokeAsync(AutomationRequest request, CancellationToken cancellationToken)
    {
        var match = await ResolveElementAsync(request, cancellationToken);
        if (match.Element is null)
        {
            return AutomationSupport.Failure(request, "No matching UI element was found for invoke.", ("backend", "uia"));
        }

        if (!IsEnabled(match.Element))
        {
            return DisabledFailure(request, "invoke", "uia");
        }

        if (match.Element.TryGetCurrentPattern(InvokePattern.Pattern, out var invokePatternObject) &&
            invokePatternObject is InvokePattern invokePattern)
        {
            invokePattern.Invoke();
            return AutomationSupport.Success(request, null, ("backend", "uia-invoke-pattern"), ("elementId", ElementId(match)));
        }

        return await ClickElementAsync(request, MouseClickKind.Left, 1, cancellationToken);
    }

    public async Task<AutomationResult> UiSendKeysAsync(AutomationRequest request, CancellationToken cancellationToken)
    {
        var target = await ResolveKeyWindowAsync(request, cancellationToken);
        if (target is not null && !TrySetForegroundWindow(target.Value.WindowHandle))
        {
            return AutomationSupport.Failure(request, "Unable to activate target window for key input.", ("backend", "sendkeys"));
        }

        SendKeys.SendWait(request.Text ?? string.Empty);
        return AutomationSupport.Success(request, null, ("backend", "sendkeys"));
    }

    internal static readonly TimeSpan WaitSearchInterval = TimeSpan.FromMilliseconds(500);
    internal static readonly TimeSpan MaxWaitSearchInterval = TimeSpan.FromSeconds(4);
    internal const int MaxWaitSearches = 4;

    /// <summary>The pause before the next wait search: it doubles from <see cref="WaitSearchInterval"/> up to
    /// <see cref="MaxWaitSearchInterval"/>, so a search that must walk a large tree eventually runs long enough while
    /// an element added late is still found by a search started soon after it appears.</summary>
    internal static TimeSpan NextWaitSearchInterval(TimeSpan current) =>
        current < WaitSearchInterval ? WaitSearchInterval
        : current.Ticks * 2 > MaxWaitSearchInterval.Ticks ? MaxWaitSearchInterval : TimeSpan.FromTicks(current.Ticks * 2);

    /// <summary>Wait-search workers still running, across all waits of this session. A canceled search holds its
    /// slot until its worker returns, so a provider blocked inside a UIA call cannot pile up workers.</summary>
    private readonly WaitSearchSlots waitSearchSlots = new();

    public async Task<AutomationResult> UiWaitForElementAsync(AutomationRequest request, CancellationToken cancellationToken)
    {
        var timeout = TimeSpan.FromMilliseconds(Math.Max(1, request.TimeoutMilliseconds));
        // A search that finds nothing walks the whole tree, which takes seconds in a large UI, and it misses an element
        // added behind its walk. New searches start at growing intervals; each walks breadth-first (a shallow element
        // that appears late is found after a few calls) and stops between UIA calls when canceled. At most
        // MaxWaitSearches workers run: when all are busy the oldest search is canceled and the next starts once a
        // worker has returned.
        var outcome = await WaitSearchScheduler.RunAsync<ElementMatch>(
            async ct => (await WaitSearchAsync(request, ct)).Select(match => (ElementMatch?)match).FirstOrDefault(match => match?.Element is not null),
            timeout, waitSearchSlots, MaxWaitSearches, NextWaitSearchInterval, cancellationToken);
        if (outcome.Value is { } found)
            return AutomationSupport.Success(request, SerializeElement(found), ("backend", "uia"), ("elementId", ElementId(found)));

        var lastFailure = outcome.Failure is { } failure ? $" The last search failed: {failure.Message}" : string.Empty;
        return outcome.Kind == WaitSearchOutcomeKind.Starved
            ? AutomationSupport.Failure(request,
                "Timed out waiting for UI element: earlier UI Automation searches are still blocked in the target's provider.",
                ("backend", "uia"))
            : AutomationSupport.Failure(request, "Timed out waiting for UI element." + lastFailure, ("backend", "uia"));
    }

    private async Task<IReadOnlyCollection<ElementMatch>> WaitSearchAsync(AutomationRequest request, CancellationToken cancellationToken)
    {
        var cached = await FindRegisteredElementAsync(request);
        if (cached is not null)
            return [cached.Value];

        var roots = await ResolveAutomationRootsAsync(request, cancellationToken);
        var condition = SelectorConditions.BuildSelectorCondition(request.Selector ?? string.Empty);
        return await Task.Run(() => SearchBreadthFirst(roots, condition, cancellationToken), cancellationToken);
    }

    // Level by level: one server-side child search per node, so a match near the top is found before a large list
    // deeper down is enumerated, and cancellation is checked between calls (a descendant FindFirst cannot be stopped).
    private IReadOnlyCollection<ElementMatch> SearchBreadthFirst(IReadOnlyCollection<AutomationElement> roots, Condition condition,
        CancellationToken cancellationToken)
    {
        var level = new List<AutomationElement>();
        foreach (var root in roots)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var self = TryFind(() => root.FindFirst(TreeScope.Element, condition));
            if (self is not null)
                return [RegisterElement(self)];
            level.Add(root);
        }

        var visited = 0;
        while (level.Count > 0 && visited < MaxBreadthFirstNodes)
        {
            foreach (var node in level)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var hit = TryFind(() => node.FindFirst(TreeScope.Children, condition));
                if (hit is not null)
                    return [RegisterElement(hit)];
            }

            var next = new List<AutomationElement>();
            foreach (var node in level)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var children = TryFindAll(() => node.FindAll(TreeScope.Children, Condition.TrueCondition));
                foreach (AutomationElement child in children)
                    next.Add(child);
            }

            visited += next.Count;
            level = next;
        }

        return Array.Empty<ElementMatch>();

        static AutomationElement? TryFind(Func<AutomationElement?> find)
        {
            try { return find(); }
            catch (ElementNotAvailableException) { return null; }  // the node went away during the walk
        }

        static System.Collections.IEnumerable TryFindAll(Func<AutomationElementCollection> find)
        {
            try { return find(); }
            catch (ElementNotAvailableException) { return Array.Empty<AutomationElement>(); }
        }
    }

    private const int MaxBreadthFirstNodes = 200_000;

    public async Task<AutomationResult> UiWaitIdleAsync(AutomationRequest request, CancellationToken cancellationToken)
    {
        var windows = await ResolveTargetWindowsAsync(request, cancellationToken);
        foreach (var window in windows)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var process = DiagnosticsProcess.GetProcessById(window.ProcessId);
            process.WaitForInputIdle(Math.Max(1, request.TimeoutMilliseconds));
        }

        return AutomationSupport.Success(request, null, ("backend", "process-input-idle"), ("windowCount", windows.Count.ToString()));
    }

    /// <summary>
    /// Resolves a single best-match target window. Also used by the console-automation and
    /// web-debug services as a shared window-discovery primitive.
    /// </summary>
    internal async Task<TargetWindow?> ResolveTargetWindowAsync(AutomationRequest request, CancellationToken cancellationToken)
    {
        var windows = await ResolveTargetWindowsAsync(request, cancellationToken);
        return PickPrimaryWindow(windows);
    }

    // Key input needs the app's real top-level window. WPF and WinForms processes also own untitled
    // helper windows of similar size; activating one of those swallows the keys.
    internal static TargetWindow? PickPrimaryWindow(IReadOnlyCollection<TargetWindow> windows) =>
        windows.Count == 0
            ? null
            : windows
                .OrderByDescending(window => !string.IsNullOrWhiteSpace(window.Title))
                .ThenByDescending(window => (long)window.Bounds.Width * window.Bounds.Height)
                .First();

    // A named target decides alone; the windows of a debugged program are only a fallback.
    private async Task<TargetWindow?> ResolveKeyWindowAsync(AutomationRequest request, CancellationToken cancellationToken)
    {
        var windows = new List<TargetWindow>();
        if (!string.IsNullOrWhiteSpace(request.Target))
        {
            AddTargetWindows(request.Target ?? string.Empty, windows);
        }

        return PickKeyWindow(
            windows.Count > 0 ? windows : await ResolveTargetWindowsAsync(request, cancellationToken),
            GetForegroundWindow().ToInt64(),
            window => GetLastActivePopup(new IntPtr(window)).ToInt64());
    }

    /// <summary>
    /// The window that a user's keys would reach: the one in front if it belongs to the target, otherwise the one that
    /// was active last. The topmost window is no guide, because a floating tool window lies above its main window
    /// without being active.
    /// </summary>
    internal static TargetWindow? PickKeyWindow(IReadOnlyCollection<TargetWindow> windows, long foreground,
        Func<long, long> lastActivePopup)
    {
        TargetWindow? Find(long handle) =>
            windows.Where(window => window.WindowHandle == handle).Select(window => (TargetWindow?)window).FirstOrDefault();

        if (Find(foreground) is { } active)
        {
            return active;
        }

        return PickPrimaryWindow(windows) is { } primary ? Find(lastActivePopup(primary.WindowHandle)) ?? primary : null;
    }

    /// <summary>
    /// Resolves the candidate windows for a request (debugged-process windows plus any
    /// title/process-name matches). Also used by the console-automation service.
    /// </summary>
    internal async Task<IReadOnlyCollection<TargetWindow>> ResolveTargetWindowsAsync(AutomationRequest request, CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        var dte = await GetDteAsync();
        var candidates = new List<TargetWindow>();
        var debuggedProcessIds = new HashSet<int>();

        foreach (VsProcess process in dte.Debugger.DebuggedProcesses)
        {
            cancellationToken.ThrowIfCancellationRequested();
            debuggedProcessIds.Add(process.ProcessID);
            AddProcessWindows(process.ProcessID, candidates);
        }

        if (!string.IsNullOrWhiteSpace(request.Target))
        {
            AddTargetWindows(request.Target ?? string.Empty, candidates);
        }

        if (candidates.Count == 0)
        {
            foreach (var processId in debuggedProcessIds)
            {
                AddProcessWindows(processId, candidates, includeInvisible: true);
            }
        }

        return candidates
            .GroupBy(window => window.WindowHandle)
            .Select(group => group.First())
            .ToArray();
    }

    /// <summary>Activates the given window. Also used by the console-automation service.</summary>
    internal static bool TrySetForegroundWindow(long hwnd) =>
        hwnd != 0 && SetForegroundWindow(new IntPtr(hwnd));

    private async Task<DTE> GetDteAsync()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        return await package.GetServiceAsync(typeof(DTE)) as DTE
            ?? throw new InvalidOperationException("Visual Studio DTE service is unavailable.");
    }

    private async Task<IReadOnlyCollection<AutomationElement>> ResolveAutomationRootsAsync(AutomationRequest request, CancellationToken cancellationToken)
    {
        var windows = await ResolveTargetWindowsAsync(request, cancellationToken);
        var roots = new List<AutomationElement>();
        foreach (var window in windows)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var element = AutomationElement.FromHandle(new IntPtr(window.WindowHandle));
            if (element is not null)
            {
                roots.Add(element);
            }
        }

        if (roots.Count == 0 && !string.IsNullOrWhiteSpace(request.Target))
        {
            var desktop = AutomationElement.RootElement;
            roots.AddRange(desktop.FindAll(TreeScope.Children, SelectorConditions.BuildTextCondition(request.Target ?? string.Empty)).Cast<AutomationElement>());
        }

        return roots;
    }

    private async Task<IReadOnlyCollection<ElementMatch>> FindElementsAsync(AutomationRequest request, bool firstOnly, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Selector))
        {
            return Array.Empty<ElementMatch>();
        }

        var selector = request.Selector ?? string.Empty;
        var cached = await FindRegisteredElementAsync(request);
        if (cached is not null)
        {
            return [cached.Value];
        }

        var roots = await ResolveAutomationRootsAsync(request, cancellationToken);
        var condition = SelectorConditions.BuildSelectorCondition(selector);
        // A descendant search walks the whole tree when nothing matches (seconds for a large list): never on the
        // Visual Studio UI thread.
        return await Task.Run(() => SearchRoots(roots, condition, firstOnly, cancellationToken), cancellationToken);
    }

    private Task<ElementMatch?> FindRegisteredElementAsync(AutomationRequest request)
    {
        var selector = (request.Selector ?? string.Empty).Trim();
        bool hasCached;
        ElementRef cached;
        lock (elementsLock)
        {
            hasCached = elements.TryGetValue(selector, out cached);
        }

        if (!hasCached)
            return Task.FromResult<ElementMatch?>(null);
        var element = ResolveRegisteredElement(cached.Element, cached.WindowHandle, IsElementAlive,
            hwnd => AutomationElement.FromHandle(new IntPtr(hwnd)));
        return Task.FromResult<ElementMatch?>(element is null ? null : new ElementMatch(selector, element));
    }

    private IReadOnlyCollection<ElementMatch> SearchRoots(IReadOnlyCollection<AutomationElement> roots, Condition condition,
        bool firstOnly, CancellationToken cancellationToken)
    {
        var matches = new List<ElementMatch>();
        foreach (var root in roots)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var scope = TreeScope.Element | TreeScope.Descendants;
            if (firstOnly)
            {
                var element = root.FindFirst(scope, condition);
                if (element is not null)
                {
                    matches.Add(RegisterElement(element));
                    break;
                }
            }
            else
            {
                foreach (AutomationElement element in root.FindAll(scope, condition))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    matches.Add(RegisterElement(element));
                    if (matches.Count >= MaxTreeNodes)
                    {
                        return matches;
                    }
                }
            }
        }

        return matches;
    }

    // UIA lookups can come back empty for a moment while the target UI changes (for example while a context
    // menu closes), so a single-element action retries briefly before reporting that nothing matched.
    internal static readonly TimeSpan ElementLookupRetryWindow = TimeSpan.FromSeconds(1);

    private async Task<ElementMatch> ResolveElementAsync(AutomationRequest request, CancellationToken cancellationToken)
    {
        var elapsed = System.Diagnostics.Stopwatch.StartNew();
        while (true)
        {
            try
            {
                var match = (await FindElementsAsync(request, firstOnly: true, cancellationToken)).FirstOrDefault();
                if (match.Element is not null || string.IsNullOrWhiteSpace(request.Selector) || elapsed.Elapsed >= ElementLookupRetryWindow)
                    return match;
            }
            catch (ElementNotAvailableException) when (elapsed.Elapsed < ElementLookupRetryWindow)
            {
            }

            await Task.Delay(100, cancellationToken).ConfigureAwait(false);
        }
    }

    private ElementMatch RegisterElement(AutomationElement element)
    {
        var id = "ui-" + Interlocked.Increment(ref nextElementId).ToString("D6");
        var hwnd = WindowFromElement(element);
        lock (elementsLock)
        {
            elements[id] = new ElementRef(element, hwnd);
            elementOrder.Enqueue(id);
            while (elementOrder.Count > MaxRegisteredElements)
            {
                elements.Remove(elementOrder.Dequeue());
            }
        }

        return new ElementMatch(id, element);
    }

    private async Task<AutomationResult> ClickElementAsync(AutomationRequest request, MouseClickKind clickKind, int count, CancellationToken cancellationToken)
    {
        var match = await ResolveElementAsync(request, cancellationToken);
        if (match.Element is null)
        {
            return AutomationSupport.Failure(request, "No matching UI element was found for click.", ("backend", "uia-input"));
        }

        var point = Center(match.Element.Current.BoundingRectangle);
        var element = match.Element;
        var gate = await GateMouseInputAsync(() => ReadEnabled(element), () => EnsurePointReachesElementAsync(element, point, cancellationToken),
            () => WindowAcceptsInput(element));
        if (gate != InputGate.Send)
        {
            return GateFailure(request, gate, "click");
        }

        if (!MouseInput.Click((int)point.X, (int)point.Y, clickKind == MouseClickKind.Right, count))
        {
            return InputRejected(request, "click");
        }

        return AutomationSupport.Success(request, null, ("backend", "uia-input"), ("elementId", ElementId(match)));
    }

    private AutomationResult CaptureRectangle(AutomationRequest request, Rectangle rectangle, params (string Key, string Value)[] extraMetadata)
    {
        if (rectangle.Width <= 0 || rectangle.Height <= 0)
        {
            return AutomationSupport.Failure(request, "Capture rectangle is empty.", ("backend", "screen-capture"));
        }

        using var bitmap = new Bitmap(rectangle.Width, rectangle.Height);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.CopyFromScreen(rectangle.Left, rectangle.Top, 0, 0, rectangle.Size);
        }

        using var stream = new MemoryStream();
        bitmap.Save(stream, ImageFormat.Png);
        var metadata = new List<(string Key, string Value)>
        {
            ("backend", "screen-capture"),
            ("mimeType", "image/png"),
            ("encoding", "base64"),
            ("x", rectangle.X.ToString()),
            ("y", rectangle.Y.ToString()),
            ("width", rectangle.Width.ToString()),
            ("height", rectangle.Height.ToString())
        };
        metadata.AddRange(extraMetadata);
        return AutomationSupport.Success(request, Convert.ToBase64String(stream.ToArray()), metadata.ToArray());
    }

    private static void AddTargetWindows(string target, ICollection<TargetWindow> windows)
    {
        if (int.TryParse(target, out var processId))
        {
            AddProcessWindows(processId, windows);
            return;
        }

        foreach (var process in DiagnosticsProcess.GetProcesses())
        {
            try
            {
                if (process.ProcessName.IndexOf(target, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    process.MainWindowTitle.IndexOf(target, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    AddProcessWindows(process.Id, windows);
                }
            }
            catch
            {
                // Ignore processes that disappear or deny inspection.
            }
        }
    }

    private static void AddProcessWindows(int processId, ICollection<TargetWindow> windows, bool includeInvisible = false)
    {
        EnumWindows((hwnd, _) =>
        {
            GetWindowThreadProcessId(hwnd, out var ownerProcessId);
            if (ownerProcessId != processId)
            {
                return true;
            }

            if (!includeInvisible && !IsWindowVisible(hwnd))
            {
                return true;
            }

            var title = GetWindowText(hwnd);
            var bounds = GetWindowRectangle(hwnd);
            if (bounds.Width > 0 && bounds.Height > 0)
            {
                windows.Add(new TargetWindow(hwnd.ToInt64(), processId, title, bounds));
            }

            return true;
        }, IntPtr.Zero);
    }

    private static void AppendElementTree(AutomationElement element, int depth, StringBuilder builder, ref int count, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (count >= MaxTreeNodes || depth > MaxTreeDepth)
        {
            return;
        }

        count++;
        builder.Append(' ', depth * 2);
        builder.AppendLine(FormatElement(element));
        if (depth == MaxTreeDepth)
        {
            return;
        }

        var children = element.FindAll(TreeScope.Children, Condition.TrueCondition);
        foreach (AutomationElement child in children)
        {
            AppendElementTree(child, depth + 1, builder, ref count, cancellationToken);
            if (count >= MaxTreeNodes)
            {
                break;
            }
        }
    }

    /// <summary>Formats windows for status/snapshot output. Also used by the console-automation service.</summary>
    internal static string SerializeWindows(IReadOnlyCollection<TargetWindow> windows) =>
        string.Join(Environment.NewLine, windows.Select(window =>
            $"pid={window.ProcessId}; hwnd={window.WindowHandle}; title=\"{window.Title}\"; bounds={window.Bounds.X},{window.Bounds.Y},{window.Bounds.Width},{window.Bounds.Height}"));

    private static string SerializeElements(IReadOnlyCollection<ElementMatch> matches) =>
        string.Join(Environment.NewLine, matches.Select(SerializeElement));

    private static string SerializeElement(ElementMatch match) =>
        $"id={match.Id}; {FormatElement(match.Element!)}";

    private static string ElementId(ElementMatch match) =>
        match.Id ?? throw new InvalidOperationException("Matched UI element did not have a registered element ID.");

    private static string FormatElement(AutomationElement element)
    {
        var current = element.Current;
        var bounds = current.BoundingRectangle;
        var text = $"type={current.ControlType.ProgrammaticName}; name=\"{current.Name}\"; automationId=\"{current.AutomationId}\"; class=\"{current.ClassName}\"; bounds={bounds.X:0},{bounds.Y:0},{bounds.Width:0},{bounds.Height:0}";
        // Inputs expose their content only through ValuePattern; without it a caller cannot verify ui_set_value or typing.
        if (TryReadValue(element) is { } value) text += $"; value=\"{FormatValue(value)}\"";
        if (!current.IsEnabled) text += "; enabled=false";
        return text;
    }

    internal const int MaxSerializedValueLength = 200;

    internal static string FormatValue(string value)
    {
        var singleLine = value.Replace("\r", "\\r").Replace("\n", "\\n").Replace("\"", "\\\"");
        return singleLine.Length <= MaxSerializedValueLength ? singleLine : singleLine.Substring(0, MaxSerializedValueLength) + "...";
    }

    private static string? TryReadValue(AutomationElement element)
    {
        try
        {
            if (!element.TryGetCurrentPattern(ValuePattern.Pattern, out var pattern)) return null;
            var valuePattern = (ValuePattern)pattern;
            return valuePattern.Current.IsReadOnly && string.IsNullOrEmpty(valuePattern.Current.Value) ? null : valuePattern.Current.Value;
        }
        catch (Exception ex) when (ex is ElementNotAvailableException or InvalidOperationException or System.Runtime.InteropServices.COMException) { return null; }
    }

    private static System.Windows.Point Center(System.Windows.Rect rectangle) =>
        new(rectangle.Left + rectangle.Width / 2, rectangle.Top + rectangle.Height / 2);

    /// <summary>
    /// Resolves a registered element ID. The element itself is kept, because most WPF controls have no window of
    /// their own (NativeWindowHandle is 0) and cannot be found again from a handle. Only when that element no longer
    /// exists is it looked up again from its own window, if it has one; otherwise the ID no longer resolves.
    /// </summary>
    internal static T? ResolveRegisteredElement<T>(T? stored, long windowHandle, Func<T, bool> isAlive, Func<long, T?> fromHandle)
        where T : class
    {
        if (stored is not null && isAlive(stored))
        {
            return stored;
        }

        if (windowHandle == 0)
        {
            return null;
        }

        try
        {
            return fromHandle(windowHandle);
        }
        catch (Exception ex) when (ex is ElementNotAvailableException or ArgumentException or System.Runtime.InteropServices.COMException)
        {
            return null;
        }
    }

    private static bool IsElementAlive(AutomationElement element)
    {
        try
        {
            _ = element.Current.ProcessId;
            return true;
        }
        catch (Exception ex) when (ex is ElementNotAvailableException or InvalidOperationException or System.Runtime.InteropServices.COMException)
        {
            return false;
        }
    }

    private static long WindowFromElement(AutomationElement element)
    {
        try
        {
            return new IntPtr(element.Current.NativeWindowHandle).ToInt64();
        }
        catch
        {
            return 0;
        }
    }

    // Windows delivers mouse input to a disabled control's parent or drops it, and UIA patterns throw
    // ElementNotEnabledException, so input to a disabled element is refused up front with a clear reason.
    private static bool IsEnabled(AutomationElement element) => ReadEnabled(element) != false;

    /// <summary>The element's enabled state, or null when it no longer exists.</summary>
    private static bool? ReadEnabled(AutomationElement element)
    {
        try
        {
            return element.Current.IsEnabled;
        }
        catch (ElementNotAvailableException)
        {
            return null;
        }
    }

    internal enum InputGate { Send, Disabled, Covered, Gone, Blocked }

    /// <summary>
    /// Decides whether mouse input may be sent. Reaching the element can activate its window and wait, and activation
    /// or a timer can disable or remove the element meanwhile, so the state is read again after that step, right
    /// before the caller emits input.
    /// </summary>
    internal static async Task<InputGate> GateMouseInputAsync(Func<bool?> readEnabled, Func<Task<bool>> ensureReachable,
        Func<bool>? windowAcceptsInput = null)
    {
        var enabled = readEnabled();
        if (enabled is null) return InputGate.Gone;
        if (enabled == false) return InputGate.Disabled;
        // A modal dialog disables its owner window: Windows then discards the input although the element itself
        // still reports enabled and nothing covers it.
        if (windowAcceptsInput?.Invoke() == false) return InputGate.Blocked;
        if (!await ensureReachable()) return InputGate.Covered;
        return readEnabled() switch
        {
            null => InputGate.Gone,
            false => InputGate.Disabled,
            _ => InputGate.Send
        };
    }

    private static AutomationResult GateFailure(AutomationRequest request, InputGate gate, string action) => gate switch
    {
        InputGate.Disabled => DisabledFailure(request, action, "uia-input"),
        InputGate.Covered => CoveredFailure(request, action),
        InputGate.Blocked => AutomationSupport.Failure(request,
            $"The element's window is disabled, usually by an open modal dialog, so the {action} was not sent. " +
            "Close the dialog first (ui_find_elements selector=type=window lists it), then retry.",
            ("backend", "uia-input"), ("reason", "blocked")),
        _ => AutomationSupport.Failure(request, $"The element is no longer available, so the {action} was not sent.",
            ("backend", "uia-input"), ("reason", "gone"))
    };

    private static AutomationResult InputRejected(AutomationRequest request, string action) =>
        AutomationSupport.Failure(request, $"Windows did not accept the {action}. Retry, or use ui_invoke.",
            ("backend", "uia-input"), ("reason", "rejected"));

    internal static string DisabledMessage(string action) =>
        $"The element is disabled, so the {action} was not sent. Wait until ui_get_element no longer reports enabled=false, then retry.";

    private static AutomationResult DisabledFailure(AutomationRequest request, string action, string backend) =>
        AutomationSupport.Failure(request, DisabledMessage(action), ("backend", backend), ("reason", "disabled"));

    private static AutomationResult CoveredFailure(AutomationRequest request, string action) =>
        AutomationSupport.Failure(
            request,
            $"The element is covered by another window, so the {action} was not sent. Bring the target window to the front and retry, or use ui_invoke.",
            ("backend", "uia-input"),
            ("reason", "covered"));

    // Mouse input goes to whatever is on screen at the point, so check that the element itself is there. If another
    // window covers it, activate the element's window and check again rather than clicking into the other window.
    private static async Task<bool> EnsurePointReachesElementAsync(AutomationElement element, System.Windows.Point point, CancellationToken cancellationToken)
    {
        if (PointReachesElement(element, point))
        {
            return true;
        }

        var window = TopLevelWindowOf(element);
        if (window == 0 || !TrySetForegroundWindow(window))
        {
            return false;
        }

        for (var attempt = 0; attempt < 10; attempt++)
        {
            await Task.Delay(50, cancellationToken).ConfigureAwait(false);
            if (PointReachesElement(element, point))
            {
                return true;
            }
        }

        return false;
    }

    // The input reaches the element only if the window at the point is the element's own top-level window and the
    // element under the point is the element, a part of it, or a container it sits in. A dialog, popup or other window
    // of the same process, or a sibling control drawn over the element, would take the input instead.
    private static bool PointReachesElement(AutomationElement element, System.Windows.Point point)
    {
        var window = WindowFromPoint(new NativePoint { X = (int)point.X, Y = (int)point.Y });
        if (window == IntPtr.Zero)
        {
            return true; // Nothing to compare against; keep the previous behavior instead of refusing input.
        }

        var elementWindow = TopLevelWindowOf(element);
        if (elementWindow != 0)
        {
            if (GetAncestor(window, GetAncestorRoot).ToInt64() != elementWindow)
            {
                return false;
            }
        }
        else
        {
            // No window handle anywhere above the element: fall back to the process at the point.
            int elementProcessId;
            try
            {
                elementProcessId = element.Current.ProcessId;
            }
            catch (ElementNotAvailableException)
            {
                return false;
            }

            GetWindowThreadProcessId(window, out var windowProcessId);
            if (windowProcessId != elementProcessId)
            {
                return false;
            }
        }

        AutomationElement hit;
        try
        {
            hit = AutomationElement.FromPoint(point);
        }
        catch (Exception ex) when (ex is ElementNotAvailableException or COMException or InvalidOperationException)
        {
            return true; // The window check above already passed; UIA cannot say more about this point.
        }

        return hit is null || IsSameOrRelated(element, hit);
    }

    // The element under the point is the target, one of its descendants (a text run inside a button), or one of its
    // ancestors (the target itself does not take part in hit testing). Any other element covers the target.
    private static bool IsSameOrRelated(AutomationElement target, AutomationElement hit)
    {
        try
        {
            return System.Windows.Automation.Automation.Compare(target, hit) || IsAncestorOf(target, hit) || IsAncestorOf(hit, target);
        }
        catch (ElementNotAvailableException)
        {
            return false;
        }
    }

    private static bool IsAncestorOf(AutomationElement ancestor, AutomationElement element)
    {
        var walker = TreeWalker.RawViewWalker;
        var root = AutomationElement.RootElement;
        var current = walker.GetParent(element);
        for (var depth = 0; current is not null && depth < 256; depth++)
        {
            if (System.Windows.Automation.Automation.Compare(current, root))
            {
                return false; // The desktop contains everything; it does not make a covering element related.
            }

            if (System.Windows.Automation.Automation.Compare(current, ancestor))
            {
                return true;
            }

            current = walker.GetParent(current);
        }

        return false;
    }

    private static long TopLevelWindowOf(AutomationElement element)
    {
        var walker = TreeWalker.ControlViewWalker;
        try
        {
            for (var current = element; current is not null; current = walker.GetParent(current))
            {
                var handle = current.Current.NativeWindowHandle;
                if (handle != 0)
                {
                    return GetAncestor(new IntPtr(handle), GetAncestorRoot).ToInt64();
                }
            }
        }
        catch (ElementNotAvailableException)
        {
        }

        return 0;
    }

    private const uint GetAncestorRoot = 2;

    private static bool WindowAcceptsInput(AutomationElement element)
    {
        var window = TopLevelWindowOf(element);
        return window == 0 || IsWindowEnabled(new IntPtr(window));
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowEnabled(IntPtr hwnd);

    [DllImport("user32.dll")]
    private static extern IntPtr GetAncestor(IntPtr hwnd, uint flags);

    [DllImport("user32.dll")]
    private static extern IntPtr WindowFromPoint(NativePoint point);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X;
        public int Y;
    }

    private static string GetWindowText(IntPtr hwnd)
    {
        var length = GetWindowTextLength(hwnd);
        if (length <= 0)
        {
            return string.Empty;
        }

        var builder = new StringBuilder(length + 1);
        GetWindowText(hwnd, builder, builder.Capacity);
        return builder.ToString();
    }

    private static Rectangle GetWindowRectangle(IntPtr hwnd)
    {
        return GetWindowRect(hwnd, out var rect)
            ? Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom)
            : Rectangle.Empty;
    }

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out int processId);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hwnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hwnd, StringBuilder text, int count);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowTextLength(IntPtr hwnd);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hwnd, out NativeRect rect);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hwnd);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern IntPtr GetLastActivePopup(IntPtr hwnd);

    private delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr lParam);

    internal readonly struct TargetWindow
    {
        public TargetWindow(long windowHandle, int processId, string title, Rectangle bounds)
        {
            WindowHandle = windowHandle;
            ProcessId = processId;
            Title = title;
            Bounds = bounds;
        }

        public long WindowHandle { get; }
        public int ProcessId { get; }
        public string Title { get; }
        public Rectangle Bounds { get; }
    }

    private readonly struct ElementRef
    {
        public ElementRef(AutomationElement element, long windowHandle)
        {
            Element = element;
            WindowHandle = windowHandle;
        }

        public AutomationElement Element { get; }
        public long WindowHandle { get; }
    }

    private readonly struct ElementMatch
    {
        public ElementMatch(string id, AutomationElement? element)
        {
            Id = id;
            Element = element;
        }

        public string? Id { get; }
        public AutomationElement? Element { get; }
    }

    private enum MouseClickKind
    {
        Left,
        Right
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }
}
