namespace NetVsMcp.E2E.Infrastructure.VisualStudio;

/// <summary>
/// A Visual Studio process this run, or an earlier one, started. Only this process, recognized by PID and start time,
/// is ever closed. It is asked to close and never killed.
/// </summary>
internal sealed class VisualStudioInstance
{
    private readonly Process _process;

    private VisualStudioInstance(Process process, string solution)
    {
        _process = process;
        Solution = solution;
        Identity = new ProcessIdentity(process.Id, process.ProcessName, process.StartTime.ToUniversalTime());
    }

    public ProcessIdentity Identity { get; }

    public string Solution { get; }

    public string SessionId => $"vs-{Identity.Id}";

    public bool HasExited => _process.HasExited;

    /// <summary>For offline tests, where another process stands in for Visual Studio.</summary>
    internal static VisualStudioInstance Of(Process process, string solution) => new(process, solution);

    /// <summary>The instance an earlier run left open.</summary>
    public static VisualStudioInstance Of(KeptInstance kept, string solution)
    {
        var instance = new VisualStudioInstance(Process.GetProcessById(kept.Identity.Id), solution);

        return instance.Identity == kept.Identity
            ? instance
            : throw new BlockedException($"Process {kept.Identity.Id} is no longer the Visual Studio an earlier run "
                + "left open.");
    }

    public static VisualStudioInstance Start(RunSettings settings, string solution)
    {
        var start = new ProcessStartInfo(
            settings.IdePath,
            ["/RootSuffix", settings.RootSuffix, "/LCID", $"{settings.Lcid}", solution])
        {
            UseShellExecute = true,
            WindowStyle = settings.Visible ? ProcessWindowStyle.Maximized : ProcessWindowStyle.Hidden,
        };

        return new VisualStudioInstance(Process.Start(start)!, solution);
    }

    /// <summary>Waits until the server lists this process with its solution open.</summary>
    public async Task WaitForRegistrationAsync(Func<Task<ToolReply>> listSessions, TimeSpan timeout)
    {
        string last = "no reply";

        var registered = await Wait.UntilAsync(async () =>
        {
            if (HasExited)
            {
                throw new BlockedException($"Visual Studio {Identity.Id} exited before it registered.");
            }

            var reply = await listSessions();
            last = reply.Short();

            return reply.Succeeded
                && reply.Value.Items()
                    .FirstOrDefault(candidate => candidate.GetString("sessionId") == SessionId) is { } session
                && Owns(session, Identity.Id, Solution);
        }, timeout, TimeSpan.FromSeconds(1));

        if (!registered)
        {
            throw new BlockedException($"Visual Studio {Identity.Id} did not register within {timeout.TotalSeconds} "
                + $"s: {last}");
        }
    }

    /// <summary>
    /// Whether a listed session is this process with this solution. A session with the right name but another PID is
    /// refused.
    /// </summary>
    public static bool Owns(object? session, int pid, string solution)
    {
        if (session.GetInteger("processId") != pid)
        {
            throw new BlockedException(
                $"Session {session.GetString("sessionId")} belongs to process {session.Get("processId")}, "
                + $"not to the owned process {pid}.");
        }

        return session.GetString("solution") is { Length: > 0 } open && SamePath(open, solution);
    }

    public static bool SamePath(string left, string right) =>
        string.Equals(Path.GetFullPath(left), Path.GetFullPath(right), StringComparison.OrdinalIgnoreCase);

    /// <summary>UI cases need a drawn main window.</summary>
    public async Task ShowMainWindowAsync()
    {
        DesktopWindow[] main = [];
        await Wait.UntilAsync(() => (main = MainWindows()).Length > 0, TimeSpan.FromSeconds(30));

        if (main.Length != 1)
        {
            throw new BlockedException($"Expected one main window of Visual Studio {Identity.Id}, found "
                + $"{main.Length}.");
        }

        NativeWindows.MakeVisible(main[0]);

        if (!await Wait.UntilAsync(() => MainWindows() is [{ Visible: true }], TimeSpan.FromSeconds(10)))
        {
            throw new BlockedException($"The main window of Visual Studio {Identity.Id} did not become visible.");
        }
    }

    /// <summary>Clicks and keys that go to Visual Studio itself need its window in front of all others.</summary>
    public async Task ActivateAsync()
    {
        await ShowMainWindowAsync();
        await NativeWindows.ActivateAsync(Identity.Id, "Visual Studio");
    }

    /// <summary>
    /// Asks the process to close and answers its save and stop-debugging prompts meanwhile. Returns whether it ended.
    /// </summary>
    public async Task<bool> CloseAsync(Func<Task> answerDialogs, TimeSpan timeout)
    {
        if (HasExited)
        {
            return true;
        }

        // Visual Studio sometimes ignores a request to close, without showing a dialog.
        var repeatAfter = TimeSpan.FromSeconds(10);
        var sinceRequest = RequestClose();

        return await Wait.UntilAsync(async () =>
        {
            if (HasExited)
            {
                return true;
            }

            await answerDialogs();

            if (!HasExited && sinceRequest.Elapsed > repeatAfter)
            {
                sinceRequest = RequestClose();
            }

            return HasExited;
        }, timeout);

        Stopwatch RequestClose()
        {
            _process.Refresh();
            _process.CloseMainWindow();

            return Stopwatch.StartNew();
        }
    }

    private DesktopWindow[] MainWindows() =>
        [.. NativeWindows.Of(Identity.Id).Where(window =>
            window.Title.EndsWith("Microsoft Visual Studio", StringComparison.Ordinal))];
}
