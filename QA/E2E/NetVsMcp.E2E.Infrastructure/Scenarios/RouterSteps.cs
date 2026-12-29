using NetVsMcp.E2E.Infrastructure.Tools;
using System.Net.Sockets;
using System.Windows.Automation;
using System.Xml.Linq;

namespace NetVsMcp.E2E.Infrastructure.Scenarios;

/// <summary>
/// Which Visual Studio instance serves the MCP port, and moving that role. The owner of the port comes from Windows and
/// the interface is read through UI Automation, so neither depends on the tools under test.
/// </summary>
internal sealed class RouterSteps(ContractSteps test)
{
    internal const string NoStartupRollback =
        "Item 5, the rollback after a startup failure with the automated host fixture, was not carried out: the "
            + "former driver did not run it either.";

    private string? _driver;
    private int? _temporaryPort;

    public int MainId => test.Run.Main.Identity.Id;

    public int SecondId => test.Run.Second!.Identity.Id;

    private int Port => test.Run.Settings.Endpoint.Port;

    // --- facts

    /// <summary>The process that listens on a port, or null.</summary>
    public static async Task<int?> ListenerAsync(int port)
    {
        var table = await ProcessRunner.RunAsync("netstat", ["-ano", "-p", "TCP"]);

        return table.Output.Split('\n')
            .Select(part => part.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Where(items => items.Length == 5 && items[1].EndsWith($":{port}") && items[2].EndsWith(":0"))
            .Select(items => (int?)int.Parse(items[4], CultureInfo.InvariantCulture))
            .FirstOrDefault();
    }

    /// <summary>The named pipes that exist on this machine.</summary>
    public static string[] Pipes() => [.. Directory.GetFiles(@"\\.\pipe\").Select(path => Path.GetFileName(path)!)];

    /// <summary>What the server says about itself, or null when it does not answer.</summary>
    public static async Task<string?> HealthAsync(Uri endpoint)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };

        try
        {
            using var reply = await http.GetAsync(new Uri(endpoint, "/health"));

            return reply.IsSuccessStatusCode && await reply.Content.ReadAsStringAsync() is { Length: > 0 } text
                ? text
                : null;
        }
        catch (Exception exception)
            when (exception is HttpRequestException or IOException or OperationCanceledException)
        {
            return null;
        }
    }

    private static Task<string?> HealthAsync(int port) => HealthAsync(new Uri($"http://127.0.0.1:{port}/"));

    /// <summary>Whether the main instance holds a port and answers on it.</summary>
    private async Task<bool> MainServesAsync(int port) =>
        await ListenerAsync(port) == MainId && await HealthAsync(port) is not null;

    public async Task RequireListener(int pid) =>
        test.Check(await ListenerAsync(Port) == pid, $"Visual Studio {pid} listens on port {Port}.");

    /// <summary>
    /// Waits until an instance listens and both instances are registered with it. Returns how long the change took.
    /// </summary>
    public async Task<double> BecomesRouter(int pid)
    {
        var clock = Stopwatch.StartNew();
        var listens = await Wait.UntilAsync(async () => await ListenerAsync(Port) == pid, TimeSpan.FromSeconds(15));
        var seconds = clock.Elapsed.TotalSeconds;

        test.Check(listens, $"Visual Studio {pid} took over port {Port}.");
        await test.Client.Connection.ResetAsync();
        string[] both = [test.Run.Main.SessionId, test.Run.Second!.SessionId];

        var registered = await Wait.UntilAsync(
            async () =>
                await test.Run.ListSessionsAsync() is { Succeeded: true } reply
                    && both.All(text => reply.Value.Items().Any(item => item.GetString("sessionId") == text)),
            TimeSpan.FromSeconds(15));

        test.Check(registered, "Both instances are registered with the new router.");

        test.Check(
            !test.Run.Main.HasExited && !test.Run.Second.HasExited,
            "Both Visual Studio processes are still running.");

        return seconds;
    }

    /// <summary>Closes the second instance. The port returns to the main one when the second held it.</summary>
    public async Task EndAsync()
    {
        await test.Client.Connection.ResetAsync();
        await test.Run.CloseSecondInstanceAsync();
        var back = await Wait.UntilAsync(async () => await ListenerAsync(Port) == MainId, TimeSpan.FromSeconds(30));

        await test.Client.Connection.ResetAsync();

        if (!back)
        {
            throw new InvalidOperationException("The main instance did not take the MCP port back.");
        }
    }

    // --- the management pipe, through the existing driver

    public async Task<long?> RouterProcessAsync() => (await DriveAsync("snapshot")).GetInteger("RouterProcessId");

    public async Task HandOff(string sessionId)
    {
        test.Check(await DriveAsync("handoff", sessionId) is true, $"The handoff to {sessionId} was accepted.");
        await BecomesRouter(int.Parse(sessionId["vs-".Length..], CultureInfo.InvariantCulture));
    }

    private async Task<object?> DriveAsync(params string[] command)
    {
        _driver ??= Path.Combine(
            await UnitTests.BuildAsync(test.Run, "QA/harness/drivers/NetVsMcp.Router.Qa"),
            "NetVsMcp.Router.Qa.dll");

        var options = test.Run.Evidence.PathOf("router-options.json");
        var failure = $"there is no {test.Run.Settings.Configuration} router pipe";

        // Only the pipe of the router serves the management interface.
        foreach (var pipe in Pipes().Where(name => name == test.Run.Settings.PipeName))
        {
            test.Run.Evidence.WriteJson("router-options.json", new
            {
                test.Run.Settings.Configuration,
                Endpoint = test.Run.Settings.Endpoint.AbsoluteUri,
                PipeName = pipe,
                test.Run.Settings.IdePath, test.Run.Settings.RootSuffix, OutputDirectory = test.Run.Evidence.Root,
            });

            var result = await ProcessRunner.RunAsync("dotnet", [_driver, options, .. command]);

            if (result.ExitCode == 0 && JsonValue.TryParse(result.Output.Trim().Split('\n')[^1], out var value))
            {
                return value;
            }

            failure = result.Output;
        }

        throw new StepFailedException("Router management: " + failure);
    }

    // --- the user interface

    /// <summary>The English text of a resource, as Visual Studio with LCID 1033 shows it.</summary>
    public static string Label(string key) =>
        SharedFile.LoadXml(Path.Combine(RunSettings.Repository, @"src\NetVsMcp.Vsix\Resources\Strings.resx"))
            .Descendants("data")
            .Single(element =>
            (string?)element.Attribute("name") == key)
            .Element("value")!.Value;

    public static Task<AutomationElement> ByName(
        int pid,
        string name) => FindAsync(pid, AutomationElement.NameProperty, name);

    public static Task<AutomationElement> ById(
        int pid,
        string id) => FindAsync(pid, AutomationElement.AutomationIdProperty, id);

    public static async Task Press(
        int pid,
        string name) => ((InvokePattern)(await ByName(pid, name)).GetCurrentPattern(InvokePattern.Pattern)).Invoke();

    public static async Task Enter(
        int pid,
        string id,
        string text) => ((ValuePattern)(await ById(pid, id)).GetCurrentPattern(ValuePattern.Pattern)).SetValue(text);

    public static async Task<string> ValueOf(
        int pid,
        string id) => ((ValuePattern)(await ById(pid, id)).GetCurrentPattern(ValuePattern.Pattern)).Current.Value;

    public async Task OpenManagementWindow(int pid)
    {
        await BringForward(pid);
        await test.Ok(new ExecuteCommand("Tools.NetVsMcp", sessionId: $"vs-{pid}"));
    }

    /// <summary>
    /// Somebody may have minimized or covered Visual Studio. A minimized one has no buttons to press.
    /// </summary>
    private static async Task BringForward(int pid)
    {
        using var process = Process.GetProcessById(pid);
        var main = process.MainWindowHandle;

        if (NativeWindows.Of(pid).FirstOrDefault(window => window.Handle == main) is { } found)
        {
            NativeWindows.Raise(found);
            await Task.Delay(500);
        }
    }

    private static async Task<AutomationElement> FindAsync(int pid, AutomationProperty property, string value)
    {
        var own = new PropertyCondition(AutomationElement.ProcessIdProperty, pid);
        var wanted = new AndCondition(own, new PropertyCondition(property, value));
        AutomationElement? found = null;

        await Wait.UntilAsync(() =>
        {
            found = AutomationElement.RootElement.FindAll(TreeScope.Children, own)
                .Cast<AutomationElement>()
                .Select(element => element.FindFirst(TreeScope.Subtree, wanted))
                .FirstOrDefault(element => element is not null);

            return found is not null;
        }, TimeSpan.FromSeconds(15));

        return found ?? throw new StepFailedException($"Visual Studio {pid} shows no element '{value}'.");
    }

    // --- S22-C001

    /// <summary>
    /// Moves the role while nobody can write the usage statistics. The previous router still has calls to save then.
    /// </summary>
    public async Task HandOffWhileStatisticsCannotBeSaved()
    {
        const int Calls = 20;
        var database = test.Run.Settings.AnalyticsDatabase;

        await RequireListener(MainId);
        // Also builds the driver, so that its build does not count.
        test.Check(await RouterProcessAsync() == MainId, "The main instance is the router.");
        await test.Ok(new VsPing());
        await Task.Delay(TimeSpan.FromSeconds(1));
        var before = AnalyticsDatabase.CountCalls(database, "vs_ping");

        using (AnalyticsDatabase.BlockWrites(database))
        {
            for (var i = 0; i < Calls; i++)
            {
                await test.Ok(new VsPing());
            }

            var clock = Stopwatch.StartNew();
            await HandOff($"vs-{SecondId}");
            var seconds = clock.Elapsed.TotalSeconds;

            test.Check(
                seconds < 10,
                $"The role moved and both instances registered in {seconds:0.0} s while the database was blocked.");

            test.Check(
                AnalyticsDatabase.CountCalls(database, "vs_ping") == before,
                "The calls could not be saved meanwhile.");
        }

        await Until(
            "the previous router saved its calls after all",
            20,
            () => Task.FromResult(AnalyticsDatabase.CountCalls(database, "vs_ping") >= before + Calls));
    }

    // --- S22-C002

    /// <summary>
    /// Connects to the registration pipe and leaves at once, many times. Some connections are gone before the router
    /// begins to wait on them.
    /// </summary>
    public async Task DropConnectionsToTheRegistrationPipe()
    {
        const int Threads = 4;
        const int ConnectionsPerThread = 250;

        await RequireListener(MainId);

        await Task.WhenAll(Enumerable.Range(0, Threads).Select(_ => Task.Run(() =>
        {
            for (var i = 0; i < ConnectionsPerThread; i++)
            {
                using var pipe = new System.IO.Pipes.NamedPipeClientStream(".", test.Run.Settings.PipeName);
                pipe.Connect(TimeSpan.FromSeconds(10));
            }
        })));

        test.Check(
            await RouterProcessAsync() == MainId,
            $"The router still answers on the pipe after {Threads * ConnectionsPerThread} dropped connections.");
    }

    // --- S22-C003

    /// <summary>
    /// Counts the open registration pipes. With only one, instances that find the router at the same moment get in
    /// each other's way.
    /// </summary>
    public async Task CountTheRegistrationPipes()
    {
        const int Instances = 6;

        await RequireListener(MainId);

        using (var pipe = new System.IO.Pipes.NamedPipeClientStream(".", test.Run.Settings.PipeName))
        {
            pipe.Connect(TimeSpan.FromSeconds(10));
            var open = NativePipes.CountInstances(pipe);
            test.Check(open > Instances, $"{Instances} more instances can connect at once: {open} pipes are open.");
        }

        test.Check(await RouterProcessAsync() == MainId, "The router still answers on the pipe.");
    }

    // --- S22-C004

    /// <summary>
    /// Asks the main instance twice to give the role up, then gives it back. The main instance must keep it.
    /// </summary>
    public async Task KeepTheRoleAfterTwoRequestsToMoveIt()
    {
        await RequireListener(MainId);

        test.Check(
            await DriveAsync("handoff-twice", $"vs-{SecondId}") is true,
            "The router accepted both requests to move the role to the second instance.");

        await BecomesRouter(SecondId);
        await HandOff($"vs-{MainId}");

        var lost = await Wait.UntilAsync(
            async () => await ListenerAsync(Port) != MainId,
            TimeSpan.FromSeconds(5));

        test.Check(!lost, "The main instance keeps the role after it got it back.");
    }

    // --- S22-006

    /// <summary>
    /// Longer than the interval at which the status bar button asks for the router's state (RouterStatusBar). Until
    /// then its
    /// menu shows the previous state, and in an instance that has just started a disabled item.
    /// </summary>
    internal static readonly TimeSpan StatusBarRefresh = TimeSpan.FromSeconds(4);

    /// <summary>
    /// Moves the router role to the second instance by its status menu, and back by the header of the management
    /// window.
    /// </summary>
    public async Task HandOffFromTheInterface()
    {
        var (menu, isMaster, makeMaster) = (Label("StatusAutomationName"), Label("IsMaster"), Label("MakeMaster"));
        await RequireListener(MainId);

        // The second instance may have registered only a moment ago.
        await Task.Delay(StatusBarRefresh);
        await Press(SecondId, menu);

        test.Check(
            (await ByName(SecondId, makeMaster)).Current.IsEnabled,
            "The follower's status menu offers to make it the master.");

        await Press(SecondId, makeMaster);

        test.Run.Evidence.Append(
            "handoffs.jsonl",
            new { via = "status menu", from = MainId, to = SecondId, seconds = await BecomesRouter(SecondId) });

        await Task.Delay(StatusBarRefresh);
        await Press(SecondId, menu);
        test.Check(!(await ByName(SecondId, isMaster)).Current.IsEnabled, "The new master's menu item is disabled.");
        await Press(SecondId, menu);

        await OpenManagementWindow(MainId);

        test.Check(
            (await ByName(MainId, makeMaster)).Current.IsEnabled,
            "The follower's management window offers to make it the master.");

        await Press(MainId, makeMaster);

        test.Run.Evidence.Append(
            "handoffs.jsonl",
            new { via = "management header", from = SecondId, to = MainId, seconds = await BecomesRouter(MainId) });

        await Task.Delay(StatusBarRefresh);
        test.Check(!(await ByName(MainId, isMaster)).Current.IsEnabled, "The new master's header button is disabled.");
    }

    // --- S22-007

    /// <summary>
    /// Changes port and folders in the management window, tries values it has to refuse, and restores everything. The
    /// settings file is shared with an installed release extension, so it ends byte for byte as it was, whatever
    /// happens.
    /// </summary>
    public async Task ChangeSettings()
    {
        test.NotCovered(NoStartupRollback);

        if (test.Run.IsOffline)
        {
            throw new BlockedException("Changes the settings file an installed extension uses too, so only a live run "
                + "may do it.");
        }

        var file = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            @"NetVsMcp\settings.json");

        var before = File.Exists(file) ? SharedFile.ReadAllBytes(file) : null;

        if (before is not null)
        {
            await File.WriteAllBytesAsync(test.Run.Evidence.PathOf("settings-before.json"), before);
        }

        try
        {
            await ChangeSettings(file);
        }
        finally
        {
            try
            {
                if (await ListenerAsync(Port) is null)
                {
                    await Press(MainId, Label("Refresh"));
                    await Task.Delay(TimeSpan.FromSeconds(1));

                    // The failed change may have left the server on the temporary port.
                    await ClickPage(
                        "settingsNavigation",
                        _temporaryPort is { } other && await ListenerAsync(other) is not null ? other : Port);

                    await Save("", "", "");

                    await Until(
                        "the original port is back after a failure",
                        30,
                        async () => await HealthAsync(Port) is not null);
                }
            }
            finally
            {
                if (before is null)
                {
                    File.Delete(file);
                }
                else
                {
                    await File.WriteAllBytesAsync(file, before);
                }
            }
        }
    }

    private async Task ChangeSettings(string file)
    {
        var original = StoredSettings(file);
        var port = FreePort();
        _temporaryPort = port;
        var logs = test.Run.Evidence.PathOf("side-logs");
        var sessions = test.Run.Evidence.PathOf("side-sessions");

        await MoveToPort(port, logs, sessions);

        var changed = StoredSettings(file);

        test.Check(
            changed.GetInteger("port") == port && changed.GetString("sessionsDirectory") == sessions,
            "The new settings are stored.");

        await RefuseImpossibleSettings(file, port, logs, sessions);
        await RestoreSettings(file, port, original);
        await FollowerWindowRecovers();
    }

    private static object? StoredSettings(string file) => File.Exists(file) ? Json.ReadFile(file) : null;

    private static async Task<string> StatusOf(int pid) => (await ById(pid, "status")).Current.Name;

    private async Task MoveToPort(int port, string logs, string sessions)
    {
        await RequireListener(MainId);
        await OpenManagementWindow(MainId);
        await ClickPage("settingsNavigation", Port);
        await Save($"{port}", logs, sessions);

        await Until("the main instance listens and answers on the new port", 30, () => MainServesAsync(port));
        test.Run.Evidence.WriteJson("s22-007-health.json", new { port, health = await HealthAsync(port) });
        await Until("the old port is closed", 15, async () => await ListenerAsync(Port) is null);
        test.Check(!test.Run.Main.HasExited && !test.Run.Second!.HasExited, "Neither Visual Studio process ended.");

        // The window refreshes every three seconds. Until then it still shows two instances on the old port.
        await Until(
            "the status shows the new port and both instances",
            30,
            async () => await StatusOf(MainId) is var status
                && status.Contains($":{port}/mcp")
                && Regex.IsMatch(status, @"(?<!\d)2 "));

        test.Check((await ById(MainId, "portHint")).Current.Name.Contains($"{port}"), "The hint shows the new port.");

        await ClickPage("clientsNavigation", port);

        test.Check(
            await ValueOf(MainId, "mainEndpoint") == $"http://127.0.0.1:{port}/mcp"
                && await ValueOf(MainId, "webEndpoint") == $"http://127.0.0.1:{port}/mcp-wu",
            "The registration addresses follow the new port.");

        await Until(
            "a log is written to the new folder",
            20,
            () => Task.FromResult(
                Directory.Exists(logs) && Directory.EnumerateFiles(logs, "*", SearchOption.AllDirectories).Any()));
    }

    private async Task RefuseImpossibleSettings(string file, int port, string logs, string sessions)
    {
        var stored = StoredSettings(file);

        await ClickPage("settingsNavigation", port);

        using var busy = new TcpListener(System.Net.IPAddress.Loopback, 0);
        busy.Start();
        var taken = ((System.Net.IPEndPoint)busy.LocalEndpoint).Port;

        var impossible = new[]
        {
            ($"{taken}", logs, "an occupied port"),
            ($"{port}", test.Run.Evidence.PathOf(@"environment.json\x"), "an impossible folder"),
        };

        foreach (var (newPort, newLogs, what) in impossible)
        {
            await Save(newPort, newLogs, sessions);
            await Task.Delay(TimeSpan.FromSeconds(3));

            test.Check(!(await StatusOf(MainId)).Contains(Label("SettingsSaved")), $"Saving {what} was refused.");
            test.Check(await MainServesAsync(port), $"Refusing {what} kept the running listener, and it answers.");
            test.Check(JsonValue.AreEqual(StoredSettings(file), stored), $"Refusing {what} kept the stored settings.");
        }
    }

    private async Task RestoreSettings(string file, int port, object? original)
    {
        await Press(MainId, Label("Refresh"));
        await Task.Delay(TimeSpan.FromSeconds(1));
        await Save("", "", "");

        await Until("the original port is back", 30, () => MainServesAsync(Port));
        await Until("the temporary port is closed", 15, async () => await ListenerAsync(port) is null);
        test.Check(JsonValue.AreEqual(StoredSettings(file), original), "The stored settings equal the original ones.");
    }

    /// <summary>The follower's window opens while the router moves to it, and recovers without Refresh.</summary>
    private async Task FollowerWindowRecovers()
    {
        await BecomesRouter(MainId);
        await Task.Delay(StatusBarRefresh);
        await Press(SecondId, Label("StatusAutomationName"));
        await Press(SecondId, Label("MakeMaster"));

        var opened = await test.Client.CallAsync(
            new ExecuteCommand("Tools.NetVsMcp", sessionId: $"vs-{SecondId}"),
            client: "e2e-opener");

        await BecomesRouter(SecondId);

        // The handoff may have cut that request off. The window then opens right after it.
        if (!opened.Succeeded)
        {
            await OpenManagementWindow(SecondId);
        }

        await Until(
            "the window recovers without Refresh",
            20,
            async () => (await StatusOf(SecondId)).Contains($":{Port}/mcp"));

        await Until(
            "the window names the new master",
            20,
            async () =>
                (await ById(SecondId, "makeMaster")).Current is { IsEnabled: false } button
                    && button.Name == Label("IsMaster"));
    }

    private async Task Save(string port, string logs, string sessions)
    {
        await Enter(MainId, "port", port);
        await Enter(MainId, "logs", logs);
        await Enter(MainId, "sessionDirectory", sessions);
        await Press(MainId, Label("SaveSettings"));
    }

    /// <summary>
    /// The page buttons react to a click, not to UI Automation. The tools answer on whichever port is current. A click
    /// that opens nothing, or that is refused because another window came in front, is recorded and tried again:
    /// somebody may use the computer, and other cases judge clicks.
    /// </summary>
    private async Task ClickPage(string id, int port)
    {
        for (var attempt = 1; attempt <= 3; attempt++)
        {
            var (sent, answer) = await ClickOnce(id, port);

            if (sent && await Wait.UntilAsync(
                async () => await IsSelected(id),
                TimeSpan.FromSeconds(3),
                TimeSpan.FromMilliseconds(200)))
            {
                return;
            }

            test.Run.Evidence.Append(
                "clicks-without-effect.jsonl",
                new
                {
                    test.Id,
                    button = id,
                    attempt,
                    answer,
                    foreground = ProcessName(NativeWindows.ForegroundProcess()),
                    main = MainId
                });
        }

        test.Check(false, $"One of three clicks on {id} opened its page.");
    }

    private async Task<bool> IsSelected(string id) =>
        ((TogglePattern)(await ById(MainId, id)).GetCurrentPattern(TogglePattern.Pattern)).Current.ToggleState
            == ToggleState.On;

    private static string ProcessName(int pid)
    {
        try
        {
            using var process = Process.GetProcessById(pid);

            return $"{process.ProcessName} {pid}";
        }
        catch (ArgumentException)
        {
            return $"{pid}";
        }
    }

    private async Task<(bool Sent, string Answer)> ClickOnce(string id, int port)
    {
        // The other instance may cover this one, and a covered button is never clicked.
        await BringForward(MainId);

        var root = $"http://127.0.0.1:{port}/mcp";

        await using var connection = new McpConnection(
            new Uri(root),
            new Uri(root + "-wu"),
            row => test.Run.Evidence.Append("exchanges.jsonl", row));

        var reply = await connection.CallAsync(
            test.Id,
            "ui_click",
            new Dictionary<string, object?>
            {
                ["sessionId"] = $"vs-{MainId}",
                ["target"] = $"{MainId}",
                ["selector"] = "id=" + id
            },
            web: true);

        return (reply.Succeeded && reply.Json.Get("success") is not false, reply.Short());
    }

    private async Task Until(string what, int seconds, Func<Task<bool>> condition) =>
        test.Check(
            await Wait.UntilAsync(condition, TimeSpan.FromSeconds(seconds), TimeSpan.FromMilliseconds(300)),
            $"Within {seconds} s: {what}.");

    public static int FreePort()
    {
        using var listener = new TcpListener(System.Net.IPAddress.Loopback, 0);
        listener.Start();

        return ((System.Net.IPEndPoint)listener.LocalEndpoint).Port;
    }
}
