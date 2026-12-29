using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Infrastructure.Running;

/// <summary>
/// Puts Visual Studio and the fixture back after a case, and certifies it. When a step of this fails, the next case
/// would
/// start from an unknown state, so the run stops.
/// </summary>
internal sealed class CaseCleanup(LiveRun run)
{
    private readonly List<string> _createdFiles = [];
    private readonly List<string> _createdFolders = [];
    private readonly Dictionary<string, bool> _exceptionSettings = [];
    private const string UnknownException = "was not found";

    /// <summary>The configuration every fixture solution opens with.</summary>
    private const string Configuration = "Debug";

    private VisualStudioClient Client => run.Client;

    /// <summary>Whether Visual Studio's sign-in prompt held an instance the last case launched.</summary>
    public bool SignInPrompt { get; private set; }

    public void DeleteLater(string path) => (Path.HasExtension(path) ? _createdFiles : _createdFolders).Add(path);

    /// <summary>
    /// Exception settings outlive a solution. Notes the value the case found, before its first change.
    /// </summary>
    public async Task RememberExceptionSettingAsync(string name)
    {
        if (_exceptionSettings.ContainsKey(name))
        {
            return;
        }

        var reply = await Client.CallAsync(new ExceptionSettingsGet(name));

        // Visual Studio may not know the exception. Breaking on it then creates its setting, so cleanup must turn that
        // off again.
        if (reply.Succeeded || reply.Text.Contains(UnknownException))
        {
            _exceptionSettings[name] = reply.Value.Get(name).IsTrue("breakWhenThrown");
        }
        else
        {
            throw new BlockedException($"Cannot read the setting of {name}: {reply.Short()}");
        }
    }

    /// <summary>
    /// Restores fixture files an earlier case or run left changed. The case is blocked when that is impossible.
    /// </summary>
    public async Task RequireBaselineAsync()
    {
        if (run.Files.DescribeDifferences() is null)
        {
            return;
        }

        try
        {
            await RestoreFilesAsync();
        }
        catch (IOException exception)
        {
            throw new BlockedException(exception.Message);
        }
    }

    /// <summary>Returns what had to be done. Throws when the state cannot be certified.</summary>
    /// <param name="returnTo">The solution to leave open. Without one it is that of the case.</param>
    public async Task<string> RunAsync(string pointGroup, string? returnTo = null)
    {
        var notes = new List<string>();

        SignInPrompt = false;

        // A launched instance has the fixture open, and would react to its restoration.
        (var closed, SignInPrompt) = await run.Launched.CloseAsync(
            session => Client.AnswerDialogsAsync(cleanup: true, session, rounds: 2),
            TimeSpan.FromSeconds(120));

        notes.AddRange(closed);
        // An open dialog blocks every later change, so it comes first.
        notes.AddRange((await Client.AnswerDialogsAsync(cleanup: true)).Select(dialog => "dialog " + dialog));
        await SettleAsync();
        await StopBuildAsync();
        await Client.ReadAsync(new SessionAutomationControl(Client.SessionId, paused: false));
        await StopDebuggingAsync(notes);

        await RestoreIdeStateAsync(notes);

        foreach (var (name, breakOnThrown) in _exceptionSettings.ToArray())
        {
            var reply = await Client.CallAsync(new ExceptionSettingsSet(name, breakOnThrown));
            // Only an exception that was unknown before, and that the case did not create, is still unknown.
            var stillUnknown = !reply.Succeeded && !breakOnThrown && reply.Text.Contains(UnknownException);

            if (!stillUnknown)
            {
                reply.Require("exception_settings_set");
            }

            _exceptionSettings.Remove(name);

            if (!stillUnknown)
            {
                notes.Add($"restored {name}");
            }
        }

        // Breakpoints belong to a solution: remove them where the case ran, and in the run's own solution.
        await RemovePointsAsync(pointGroup);

        if (run.Second is { HasExited: false } second)
        {
            await InSessionAsync(second.SessionId, () => RemovePointsAsync(pointGroup));
        }

        // Closing a solution with unsaved documents would ask about them.
        await DiscardEditsAsync();
        await DeleteCreatedAsync();
        await run.UseSolutionAsync(returnTo ?? run.OpenedSolution);
        await RemovePointsAsync(pointGroup);

        await DiscardEditsAsync();
        // Project changes can leave a project dirty without an open document. Save them, then restore the disk.
        await Client.ReadAsync(new ExecuteCommand("File.SaveAll"));

        if (await RestoreFilesAsync() is { Length: > 0 } restored)
        {
            notes.Add("restored " + string.Join(", ", restored));
        }

        await run.OpenSolutionAsync(run.OpenedSolution);

        if (run.OpenedSolution == run.Files.MainSolution)
        {
            await Client.ReadAsync(new StartupProjectSet("QaConsole"));
        }

        await CertifyAsync();

        return notes.Count == 0 ? "clean" : string.Join("; ", notes);
    }

    /// <summary>
    /// Watches, tasks and the build configuration outlive a case, and the fixture's files do not hold them.
    /// </summary>
    private async Task RestoreIdeStateAsync(List<string> notes)
    {
        // Watches can only be listed while the program is paused, but always removed.
        foreach (var expression in Client.AddedWatches)
        {
            if ((await Client.CallAsync(new WatchRemove(expression))).Value is true)
            {
                notes.Add("removed watch " + expression);
            }
        }

        Client.AddedWatches.Clear();

        if (Client.TaskAdded)
        {
            // Removing one moves those after it, so the last goes first.
            foreach (var task in (await Client.ReadAsync(new TaskListGet(includeUserTasks: true))).Items("items")
                .Where(item => item.IsTrue("isUserTask"))
                .OrderByDescending(item => item.GetInteger("index"))
                .ToArray())
            {
                await Client.ReadAsync(new TaskListRemove(task.RequiredNumber("index")));
                notes.Add("removed task " + task.GetString("description"));
            }

            Client.TaskAdded = false;
        }

        if (Client.ConfigurationChanged)
        {
            if ((await Client.ReadAsync(new BuildConfigurationGet())).GetString("configuration") != Configuration)
            {
                await Client.ReadAsync(new BuildConfigurationSet(Configuration));
                notes.Add("restored build configuration " + Configuration);
            }

            Client.ConfigurationChanged = false;
        }
    }

    private async Task DiscardEditsAsync()
    {
        foreach (var edit in (await Client.ReadAsync(new EditListPending())).Items())
        {
            await Client.CallAsync(new EditReject(edit.GetString("editId") ?? ""));
        }

        foreach (var document in (await Client.ReadAsync(new DocumentList())).Items())
        {
            await Client.CallAsync(
                new DocumentClose(document.GetString("path") ?? "", "Discard", allowDirtyDiscard: true));
        }
    }

    private async Task CertifyAsync()
    {
        // Opening a solution can write fixture files again.
        if (run.Files.DescribeDifferences() is { } difference)
        {
            throw new InvalidOperationException("The fixture differs from its baseline: " + difference);
        }

        if (!await Client.InDesignModeAsync())
        {
            throw new InvalidOperationException("Visual Studio is not in design mode.");
        }

        if ((await Client.ReadAsync(new BreakpointList())).Items() is { Count: > 0 } points)
        {
            throw new InvalidOperationException($"{points.Count} breakpoints are left.");
        }

        if ((await Client.ReadAsync(new EditListPending())).Items() is { Count: > 0 } edits)
        {
            throw new InvalidOperationException($"{edits.Count} pending edits are left.");
        }
    }

    /// <summary>
    /// A change that timed out may still run. It gets time to end, and nothing is touched before it has.
    /// </summary>
    private async Task SettleAsync()
    {
        Exception? active = null;

        var idle = await Wait.UntilAsync(async () =>
        {
            try
            {
                await Client.RequireIdleAsync();

                return true;
            }
            catch (InvalidOperationException exception)
            {
                active = exception;

                return false;
            }
        }, TimeSpan.FromSeconds(30));

        if (!idle)
        {
            throw active!;
        }
    }

    private async Task StopBuildAsync()
    {
        if (!Client.BuildRequested)
        {
            return;
        }

        async Task<bool> RunningAsync() =>
            (await Client.ReadAsync(new BuildStatus())).GetString("state") == "vsBuildStateInProgress";

        if (!await RunningAsync())
        {
            return;
        }

        await Client.ReadAsync(new BuildCancel());

        if (!await Wait.UntilAsync(async () => !await RunningAsync(), TimeSpan.FromSeconds(60)))
        {
            throw new InvalidOperationException("The build did not end.");
        }
    }

    private async Task StopDebuggingAsync(List<string> notes)
    {
        // Detach the case's own programs first, so that stopping the debugger cannot end them unnoticed.
        foreach (var program in run.Programs.Running
            .Where(candidate => !candidate.Process.HasExited)
            .ToArray())
        {
            if (!await Client.InDesignModeAsync())
            {
                await Client.CallAsync(new ProcessDetach(program.Id));
            }
        }

        // Asking takes a quarter of a second in every case, so ask again only after a stop. The end is certified
        // anyway.
        var debugging = !await Client.InDesignModeAsync();

        if (debugging)
        {
            await Client.CallAsync(new DebugStop());
        }

        notes.AddRange(run.Programs.StopAll().Select(path => "stopped " + path));
        run.Bindings.Runtime.Clear();

        if (debugging && !await Wait.UntilAsync(() => Client.InDesignModeAsync(), TimeSpan.FromSeconds(15)))
        {
            throw new InvalidOperationException("Visual Studio did not return to design mode.");
        }
    }

    private async Task RemovePointsAsync(string caseGroup)
    {
        // The instance belongs to the run, so every point in it is a leftover, whatever its group is called.
        var groups = (await Client.ReadAsync(new BreakpointGroupList())) as Dictionary<string, object?> ?? [];

        foreach (var group in groups.Keys.Where(candidate => candidate.Length > 0).Union(
            [caseGroup, caseGroup + "-other"]))
        {
            await Client.CallAsync(new TracepointRemove(groupName: group));
            await Client.CallAsync(new BreakpointGroupRemove(group));
        }

        foreach (var point in groups.GetValueOrDefault("").Items())
        {
            await Client.CallAsync(new BreakpointRemove(point.GetString("name") ?? ""));
        }

        // Collected records outlive their points.
        await Client.ReadAsync(new TracepointDataClear(all: true));
    }

    private async Task InSessionAsync(string session, Func<Task> action)
    {
        var main = Client.SessionId;

        Client.SessionId = session;

        try
        {
            if (!await Client.InDesignModeAsync())
            {
                await Client.CallAsync(new DebugStop());
            }

            await action();
        }
        finally
        {
            Client.SessionId = main;
        }
    }

    private async Task DeleteCreatedAsync()
    {
        foreach (var file in _createdFiles)
        {
            File.Delete(file);
        }

        foreach (var folder in _createdFolders.Where(Directory.Exists))
        {
            await DeleteFolderAsync(folder);
        }

        _createdFiles.Clear();
        _createdFolders.Clear();
    }

    /// <summary>Visual Studio can hold the folder of a project for a moment after the project was removed.</summary>
    private static async Task DeleteFolderAsync(string folder)
    {
        var waited = Stopwatch.StartNew();

        while (Directory.Exists(folder))
        {
            try
            {
                Directory.Delete(folder, recursive: true);
            }
            catch (IOException) when (waited.Elapsed < TimeSpan.FromSeconds(10))
            {
                await Task.Delay(250);
            }
        }
    }

    private async Task<string[]> RestoreFilesAsync()
    {
        var restored = run.Files.Restore(out var projectChanged);

        if (projectChanged)
        {
            await run.ReopenSolutionAsync(run.OpenedSolution);
        }

        return restored;
    }
}
