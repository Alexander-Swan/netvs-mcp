using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Infrastructure.Running;

/// <summary>
/// One live run: its folder, its fixture copy and its Visual Studio instance. Everything it starts, it stops; only the
/// main instance may stay open for the next run, see <see cref="RunSettings.KeepOpen"/>.
/// </summary>
internal sealed class LiveRun : IAsyncDisposable
{
    private static readonly string[] FixtureProcesses =
        [
            "QaTp",
            "QaConsole",
            "QaVb",
            "QaFs",
            "QaWpf",
            "QaWinForms",
            "QaCover",
            "QaHelper",
            "QaWeb",
            "QaBlazor",
            "QaBlazorAuto"
        ];

    private readonly MachineLock _lock;
    private readonly DateTime _startedUtc = DateTime.UtcNow;
    private ProcessIdentity[] _otherFixtureProcesses = [];
    private string[] _watchedProcesses = FixtureProcesses;
    private bool _prepared;
    private bool _reused;
    private bool _kept;

    private LiveRun(RunSettings settings, Candidate candidate, MachineLock machineLock)
    {
        _lock = machineLock;
        Settings = settings;
        Candidate = candidate;
        Id = $"{_startedUtc:yyyyMMdd-HHmmss}";
        Evidence = new Evidence(Path.Combine(settings.RunsDirectory, Id));
        Files = new FixtureFiles(Evidence.Root);
        Ledger = new CaseLedger(Evidence);
        Programs = new OwnedPrograms(Files);
        Web = new WebPrograms(Files, Evidence, settings.BrowserPath);
        Console = new GatedProgram(Files.PathOf("QaTp"), "gate-P1.txt", "oracle-P1-");
        VisualBasic = new GatedProgram(Files.PathOf("QaVb"), "gate-vb.txt", "oracle-vb-");
        Cleanup = new CaseCleanup(this);
        Launched = new LaunchedInstances(_startedUtc);
        OpenedSolution = Files.MainSolution;
    }

    public string Id { get; }
    public RunSettings Settings { get; }
    public Candidate Candidate { get; }
    public Evidence Evidence { get; }
    public FixtureFiles Files { get; }
    public FixtureBindings Bindings { get; private set; } = null!;
    public CaseLedger Ledger { get; }
    public CaseCleanup Cleanup { get; }
    public OwnedPrograms Programs { get; }
    public WebPrograms Web { get; }

    /// <summary>Instances vs_launch_instance started.</summary>
    public LaunchedInstances Launched { get; }

    /// <summary>QaTp, the gated tracepoint program.</summary>
    public GatedProgram Console { get; }

    /// <summary>QaVb, its Visual Basic counterpart.</summary>
    public GatedProgram VisualBasic { get; }

    public VisualStudioInstance Main { get; private set; } = null!;

    /// <summary>A second instance with a solution of the same name, for routing cases.</summary>
    public VisualStudioInstance? Second { get; private set; }

    public VisualStudioClient Client { get; private set; } = null!;

    /// <summary>Visual Studio instances that ran before this run. They must be there, unchanged, after it.</summary>
    public ProcessIdentity[] OtherInstances { get; private set; } = [];

    /// <summary>
    /// The solution the cases work in at present. Cleanup returns to it, and it stays open for the next case.
    /// </summary>
    public string OpenedSolution { get; private set; }

    /// <summary>Set once the state after a case is not certain. No further case runs then.</summary>
    public string? StopReason { get; set; }

    /// <summary>An offline test made this run. It must not touch anything outside its own folder.</summary>
    public bool IsOffline { get; private init; }

    public static async Task<LiveRun> StartAsync()
    {
        var settings = RunSettings.Load();
        var candidate = Candidate.Verify(settings.VsixPath, settings.InstalledDllPath, settings.Configuration);
        var machineLock = MachineLock.Acquire();

        return await StartAsync(
            machineLock,
            () => new LiveRun(settings, candidate, machineLock),
            run => run.PrepareAsync());
    }

    /// <summary>
    /// When the preparation fails, ends what it started, releases the lock and reports the first failure.
    /// </summary>
    internal static async Task<LiveRun> StartAsync(
        MachineLock machineLock,
        Func<LiveRun> create,
        Func<LiveRun, Task> prepare)
    {
        LiveRun? run = null;

        try
        {
            run = create();
            await prepare(run);

            return run;
        }
        catch (Exception failure)
        {
            if (run?.Main is null)
            {
                machineLock.Dispose();

                throw;
            }

            try
            {
                await run.DisposeAsync();
            }
            catch (Exception cleanup)
            {
                // The first failure explains the run; a failed cleanup must not replace it.
                throw new BlockedException($"{failure.Message} Cleanup also failed: {cleanup.Message}");
            }

            throw;
        }
    }

    /// <summary>
    /// For offline tests: a run whose fixture copy is real and whose Visual Studio is <paramref name="main"/>.
    /// </summary>
    internal static async Task<LiveRun> CreateOfflineAsync(
        RunSettings settings,
        MachineLock machineLock,
        Func<LiveRun, VisualStudioInstance> main)
    {
        // A live run may go on at the same time. Its programs are no leftovers of this one.
        var run = new LiveRun(settings, new Candidate("", "", "", "", "offline"), machineLock)
        {
            _watchedProcesses = [],
            IsOffline = true,
        };

        run.Files.Prepare(settings.FixtureSource);
        run.Bindings = new FixtureBindings(run.Files.Root);
        run.Main = main(run);

        var connection = new McpConnection(
            settings.Endpoint,
            settings.WebEndpoint,
            row => run.Evidence.Append("exchanges.jsonl", row));

        run.Client = new VisualStudioClient(
            connection,
            await connection.ReadInventoryAsync(),
            run.Main.SessionId,
            run.Evidence) { Launched = run.Launched.Note };

        return run;
    }

    /// <summary>Opens the duplicate-name solutions in the main and in a second instance.</summary>
    public async Task EnsureSecondInstanceAsync(bool openCopyInMain = true)
    {
        var copies = Json.ReadFile(Files.PathOf("multi/multi.json")).Items("copies");

        if (openCopyInMain)
        {
            await UseSolutionAsync(copies[0].GetString("solutionPath")!);
        }

        if (Second is { HasExited: false })
        {
            return;
        }

        Second = VisualStudioInstance.Start(Settings, copies[1].GetString("solutionPath")!);
        Client.OtherOwnedSessions.Add(Second.SessionId);
        WriteEnvironment();
        await Second.WaitForRegistrationAsync(ListSessionsAsync, TimeSpan.FromMinutes(4));
    }

    public async Task CloseSecondInstanceAsync()
    {
        if (Second is not { } second)
        {
            return;
        }

        if (!await second.CloseAsync(
            () => Client.AnswerDialogsAsync(cleanup: true, second.SessionId, rounds: 2),
            TimeSpan.FromSeconds(90)))
        {
            StopReason = $"The second Visual Studio instance {second.Identity.Id} did not close.";

            throw new InvalidOperationException(StopReason);
        }

        Client.OtherOwnedSessions.Remove(second.SessionId);
        Second = null;
        WriteEnvironment();
    }

    /// <summary>Opens a solution, unless it is open, and makes it the one that stays open.</summary>
    public async Task UseSolutionAsync(string path)
    {
        await OpenSolutionAsync(path);
        OpenedSolution = path;
    }

    public async Task OpenSolutionAsync(string path)
    {
        var open = (await Client.CallAsync(new SolutionInfo())).Value.GetString("path");

        if (open is { Length: > 0 } && Path.IsPathFullyQualified(open) && VisualStudioInstance.SamePath(open, path))
        {
            return;
        }

        await ReopenSolutionAsync(path);
    }

    public async Task ReopenSolutionAsync(string path)
    {
        await Client.CallAsync(new SolutionClose());
        await Client.ReadAsync(new SolutionOpen(path));

        // Projects may go on loading after the call returned.
        if (!await Wait.UntilAsync(
            async () => await Client.CallAsync(new SolutionInfo()) is { Succeeded: true } reply
                && reply.Value.GetString("path") is { Length: > 0 } open && VisualStudioInstance.SamePath(open, path),
            TimeSpan.FromSeconds(120),
            TimeSpan.FromSeconds(1)))
        {
            throw new InvalidOperationException($"{path} did not open.");
        }
    }

    public Task<ToolReply> ListSessionsAsync() =>
        Client.CallAsync(new VsListSessions(), route: false, timeout: TimeSpan.FromSeconds(5));

    public async ValueTask DisposeAsync()
    {
        var problems = new List<string>();

        try
        {
            Web.StopAll();
            Programs.StopAll();

            if (Second is not null)
            {
                await AttemptAsync(CloseSecondInstanceAsync);
            }

            _kept = problems.Count == 0 && await LeaveOpenAsync();

            if (!_kept && !await Main.CloseAsync(
                () => Client?.AnswerDialogsAsync(cleanup: true, rounds: 2) ?? Task.CompletedTask,
                TimeSpan.FromSeconds(90)))
            {
                problems.Add($"Visual Studio {Main.Identity.Id} (started {Main.Identity.StartTimeUtc:O}) did not "
                    + "close; it was not killed.");
            }

            problems.AddRange(
                Launched.Running.Select(identity => $"The launched Visual Studio {identity.Id} is still running."));

            var known = _otherFixtureProcesses.ToHashSet();

            problems.AddRange(ProcessFacts.Named(_watchedProcesses)
                .Where(identity => !known.Contains(identity))
                .Select(identity => $"{identity.Name} {identity.Id} is still running."));

            // While something still runs, its files are in use and may be needed to find out why.
            if (problems.Count == 0 && BuildOutput.Delete(Evidence.Root) is { Length: > 0 } left)
            {
                problems.Add($"Note: {left.Length} files of the build output are left, such as {left[0]}.");
            }

            // An instance the user closed meanwhile is not a problem of this run, but worth a line.
            problems.AddRange(OtherInstances
                .Where(instance => !ProcessFacts.IsRunning(instance))
                .Select(instance => $"Note: Visual Studio {instance.Id}, which ran before, is gone."));

            WriteEnvironment(finished: true, problems);
            var ledger = RecordFile.Read(Evidence.PathOf(CaseLedger.FileName));

            File.WriteAllText(
                Evidence.PathOf("report.md"),
                RunReport.Create(ledger, Client?.Inventory.Tools.Keys ?? []).ToMarkdown());

            if (Client is not null)
            {
                await Client.Connection.DisposeAsync();
            }

            if (_kept)
            {
                KeptInstance.Save(Settings, Candidate, Main.Identity);
            }
        }
        finally
        {
            _lock.Dispose();
        }

        if (problems.Any(problem => !problem.StartsWith("Note:")))
        {
            throw new InvalidOperationException(string.Join(" ", problems));
        }

        async Task AttemptAsync(Func<Task> action)
        {
            try
            {
                await action();
            }
            catch (InvalidOperationException exception)
            {
                problems.Add(exception.Message);
            }
        }
    }

    /// <summary>
    /// Closes the solution and leaves Visual Studio open for the next run, if that is wanted and its state is certain.
    /// </summary>
    private async Task<bool> LeaveOpenAsync()
    {
        if (!Settings.KeepOpen || !_prepared || StopReason is not null || Main.HasExited)
        {
            return false;
        }

        try
        {
            await Client.RequireIdleAsync(requireUnpaused: true);

            if (!await Client.InDesignModeAsync())
            {
                return false;
            }

            await Client.ReadAsync(new SolutionClose());

            return true;
        }
        catch (Exception exception) when (exception is InvalidOperationException or HttpRequestException)
        {
            return false;
        }
    }

    /// <summary>Takes over the instance an earlier run left open. One that does not fit this run is closed.</summary>
    private async Task TakeKeptInstanceAsync()
    {
        if (KeptInstance.Take(Settings, Candidate) is not { } kept)
        {
            return;
        }

        var instance = VisualStudioInstance.Of(kept, Files.MainSolution);

        if (kept.Reusable && await IsAnsweringAsync(Settings.Endpoint))
        {
            Main = instance;
            _reused = true;

            return;
        }

        if (!await instance.CloseAsync(() => Task.CompletedTask, TimeSpan.FromSeconds(90)))
        {
            throw new BlockedException($"Visual Studio {kept.Identity.Id}, which an earlier run left open, does not "
                + "fit this run and did not close. Close it and run again.");
        }
    }

    /// <summary>
    /// The user may have opened a Visual Studio with the Release build while this run, or an earlier one, had its own.
    /// </summary>
    private async Task RequireNoForeignSessionAsync()
    {
        if (!Settings.IsRelease)
        {
            return;
        }

        var foreign = (await ListSessionsAsync()).Require("vs_list_sessions").Items()
            .Select(session => session.GetString("sessionId"))
            .Where(session => session != Main.SessionId)
            .ToArray();

        if (foreign.Length > 0)
        {
            throw new BlockedException("Another Visual Studio shares the Release router: "
                + $"{string.Join(", ", foreign)}. Close it and run again.");
        }
    }

    /// <summary>
    /// vs_launch_instance opens the profile "Exp". Only a build of the same kind there finds the router of this run.
    /// </summary>
    public void RequireLaunchBuild()
    {
        if (!IsOffline)
        {
            Candidate.RequireConfiguration(RunSettings.FindInstalledDll("Exp"), Settings.Configuration);
        }
    }

    private async Task PrepareAsync()
    {
        await TakeKeptInstanceAsync();

        if (!_reused)
        {
            Settings.RequireNoOtherRouter(RouterSteps.Pipes());
        }

        OtherInstances = [.. ProcessFacts.Named("devenv").Where(instance => instance != Main?.Identity)];
        _otherFixtureProcesses = ProcessFacts.Named(FixtureProcesses);
        Files.Prepare(Settings.FixtureSource);

        foreach (var solution in new[]
        {
            "QaFull.slnx",
            "QaTp.slnx",
            FixtureFiles.PathsSolution,
            ContractSteps.Solution
        })
        {
            var build = await ProcessRunner.RunAsync(
                "dotnet",
                ["build", Files.PathOf(solution), "-nologo", "-v", "q"],
                Files.Root,
                TimeSpan.FromMinutes(10));

            Evidence.WriteNew($"build-{Path.GetFileNameWithoutExtension(solution)}.log", build.Output);

            if (build.ExitCode != 0)
            {
                throw new BlockedException($"{solution} did not build; see {Evidence.Root}.");
            }
        }

        Bindings = new FixtureBindings(Files.Root);

        if (Files.DescribeDifferences() is { } difference)
        {
            throw new BlockedException("Building changed the fixture sources: " + difference);
        }

        // Before starting anything: another server on this port would answer in place of the candidate.
        if (!_reused && await IsAnsweringAsync(Settings.Endpoint))
        {
            throw new BlockedException($"{Settings.Endpoint} already answers; a server of another run or instance "
                + "uses the port.");
        }

        Main ??= VisualStudioInstance.Start(Settings, Files.MainSolution);
        WriteEnvironment();

        var connection =
            new McpConnection(Settings.Endpoint, Settings.WebEndpoint, row => Evidence.Append("exchanges.jsonl", row));

        if (!_reused)
        {
            await WaitForRegistrationAsync(TimeSpan.FromMinutes(3));
        }

        var inventory = await connection.ReadInventoryAsync();

        Client = new VisualStudioClient(connection, inventory, Main.SessionId, Evidence)
        {
            Launched = Launched.Note,
        };

        if (_reused)
        {
            await Client.AnswerDialogsAsync(cleanup: true);
            await ReopenSolutionAsync(Files.MainSolution);
            await WaitForRegistrationAsync(TimeSpan.FromMinutes(1));
        }

        await RequireNoForeignSessionAsync();
        await WaitUntilUsableAsync();
        _prepared = true;

        Task WaitForRegistrationAsync(TimeSpan timeout) => Main.WaitForRegistrationAsync(
            () => connection.CallAsync(
                null,
                "vs_list_sessions",
                new Dictionary<string, object?>(),
                web: false,
                timeout: TimeSpan.FromSeconds(5)),
            timeout);
    }

    private async Task WaitUntilUsableAsync()
    {
        await Main.ShowMainWindowAsync();
        await Client.RequireIdleAsync(requireUnpaused: true);

        if (!await Wait.UntilAsync(
            async () =>
                (await Client.CallAsync(new ProjectList())) is { Succeeded: true } reply
                    && reply.Text.Contains("QaConsole"),
            TimeSpan.FromMinutes(2),
            TimeSpan.FromSeconds(1)))
        {
            throw new BlockedException("The fixture solution did not load.");
        }
    }

    private static async Task<bool> IsAnsweringAsync(Uri endpoint)
    {
        using var client = new System.Net.Sockets.TcpClient();

        try
        {
            await client.ConnectAsync(endpoint.Host, endpoint.Port);

            return true;
        }
        catch (System.Net.Sockets.SocketException)
        {
            return false;
        }
    }

    /// <summary>
    /// Written before and after everything that starts or stops, so an interrupted run leaves its processes
    /// identifiable.
    /// </summary>
    private void WriteEnvironment(
        bool finished = false,
        IReadOnlyList<string>? problems = null) => Evidence.WriteJson("environment.json", new
    {
        runId = Id,
        startedUtc = _startedUtc.ToString("O"),
        finishedUtc = finished ? DateTime.UtcNow.ToString("O") : null,
        settings = new
        {
            Settings.RootSuffix,
            Settings.IdePath,
            Settings.Configuration,
            endpoint = Settings.Endpoint.AbsoluteUri,
            Settings.Lcid,
            Settings.Visible,
            Settings.BrowserPath,
            Settings.FixtureSource
        },
        candidate = Candidate,
        visualStudio = new
        {
            sessionId = Main.SessionId,
            Main.Identity,
            reused = _reused,
            leftOpen = _kept,
            version = FileVersionInfo.GetVersionInfo(Settings.IdePath).FileVersion
        },
        secondVisualStudio = Second?.Identity,
        testProcess = Environment.ProcessId,
        otherInstances = OtherInstances,
        machine = new
        {
            os = Environment.OSVersion.VersionString,
            processors = Environment.ProcessorCount,
            culture = CultureInfo.CurrentCulture.Name,
            uiCulture = CultureInfo.CurrentUICulture.Name
        },
        stopReason = StopReason,
        problems,
    });
}
