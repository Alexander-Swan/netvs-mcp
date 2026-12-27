using NetVsMcp.E2E.Infrastructure.Tools;
using System.Net.Sockets;

namespace NetVsMcp.E2E.Infrastructure.Steps;

/// <summary>
/// Steps about MCP connections, Visual Studio instances and solutions rather than about one fixture program.
/// </summary>
internal sealed class SessionSteps(TestCase test)
{
    private const string Bootstrap = "DebuggerBreakpoint";

    private readonly Stopwatch _waiting = new();
    private Task<(ToolReply Reply, TimeSpan Elapsed)>? _waitingCall;

    /// <summary>Starts a call from another MCP client that the server is expected to hold.</summary>
    public async Task<Observation> StartWaitingCall(string tool, object arguments)
    {
        var resolved = (Dictionary<string, object?>)test.ResolveValue(Json.Arguments(arguments))!;

        _waiting.Restart();

        _waitingCall = Task.Run(async () =>
        {
            var reply =
                await test.Client.CallAsync(tool, resolved, client: "e2e-second", timeout: TimeSpan.FromSeconds(120));

            return (reply, _waiting.Elapsed);
        });

        // Long enough for the server to have it before the next step makes something happen.
        await Task.Delay(500);

        return new Observation(new { started = true }, !_waitingCall.IsCompleted);
    }

    public async Task<Observation> WaitingCallReturned(int timeoutSeconds)
    {
        var call = _waitingCall ?? throw new InvalidOperationException("No call is waiting.");
        var returned = await Task.WhenAny(call, Task.Delay(TimeSpan.FromSeconds(60))) == call;

        if (!returned)
        {
            return new Observation(new { returned }, false);
        }

        var (reply, elapsed) = await call;

        return new Observation(
            new
            {
                returned,
                ok = reply.Succeeded,
                elapsedSeconds = elapsed.TotalSeconds,
                returnedBeforeTimeout = elapsed.TotalSeconds < timeoutSeconds - 1,
                reply = reply.Json
            });
    }

    /// <summary>Creates a project outside the solution. Cleanup deletes its folder.</summary>
    public async Task<Observation> CreateProject(string template, string folder, string name, string framework)
    {
        var path = test.Resolve(folder);

        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }

        test.Run.Cleanup.DeleteLater(path);

        var result = await ProcessRunner.RunAsync(
            "dotnet",
            ["new", template, "-o", path, "-n", name, "-f", framework, "--no-update-check"]);

        var project = Path.Combine(path, name + ".csproj");

        return new Observation(
            new { project, result.ExitCode, output = result.ExitCode == 0 ? null : result.Output },
            result.ExitCode == 0 && File.Exists(project));
    }

    /// <summary>
    /// The test host may first stop in its own bootstrap code. Continues past that one stop, and no other.
    /// </summary>
    public async Task<Observation> SkipTestHostBootstrap()
    {
        async Task<object?> TopAsync() =>
            (await test.Client.ReadAsync(new DebugGetCallstack())).Items("frames").FirstOrDefault();

        var top = await TopAsync();
        var skipped = top.GetString("function")?.Contains(Bootstrap) == true;

        if (skipped)
        {
            await test.Client.ReadAsync(new DebugContinue());
            await test.Client.CallAsync(new DebugWaitForBreak(timeoutSeconds: 60));
            top = await TopAsync();
        }

        return new Observation(
            new { skippedBootstrap = skipped, topFunction = top.Get("function"), location = top.Get("location") });
    }

    /// <summary>The programs end by themselves: waits until no instance of the run is debugging.</summary>
    public async Task<Observation> ProgramsEnd()
    {
        string[] sessions = test.Run.Second is { } second
            ? [test.Client.SessionId, second.SessionId]
            : [test.Client.SessionId];

        var ended = await Wait.UntilAsync(async () =>
        {
            foreach (var session in sessions)
            {
                if (!await test.Client.InDesignModeAsync(session))
                {
                    return false;
                }
            }

            return true;
        }, TimeSpan.FromSeconds(60));

        return new Observation(new { sessions, ended }, ended);
    }

    /// <summary>
    /// Sends the previous change once more on a raw connection and closes it before the reply can arrive. Repeating it
    /// is the subject of the case, not a retry.
    /// </summary>
    public async Task<Observation> DropConnection()
    {
        var last = test.LastCall;
        var arguments = new Dictionary<string, object?>(last.Arguments);
        arguments.TryAdd("sessionId", test.Client.SessionId);
        await SendAndDropAsync(test.Run.Settings.Endpoint, last.Tool, arguments, TimeSpan.Zero);
        // The server finishes or cancels the abandoned call. The next step looks at the result.
        await Task.Delay(TimeSpan.FromSeconds(5));

        return new Observation(new { dropped = last.Tool });
    }

    /// <summary>
    /// Sends one tool call on a connection of its own, and closes the connection without reading a reply.
    /// </summary>
    public static async Task SendAndDropAsync(Uri endpoint, string tool, object arguments, TimeSpan delay)
    {
        var body = Encoding.UTF8.GetBytes(Json.Write(new
        {
            jsonrpc = "2.0", id = Guid.NewGuid(), method = "tools/call", @params = new { name = tool, arguments },
        }));

        var head = Encoding.ASCII.GetBytes($"POST {endpoint.AbsolutePath} HTTP/1.1\r\nHost: "
            + $"{endpoint.Authority}\r\nContent-Type: application/json\r\n"
            + "Accept: application/json, text/event-stream\r\nMCP-Protocol-Version: 2025-06-18\r\nContent-Length: "
                + $"{body.Length}\r\nConnection: close\r\n\r\n");

        using var client = new TcpClient();
        await client.ConnectAsync(endpoint.Host, endpoint.Port);
        await client.GetStream().WriteAsync((byte[])[.. head, .. body]);
        await Task.Delay(delay);
        client.Client.Shutdown(SocketShutdown.Both);
    }

    /// <summary>
    /// Answers the closing instance's question whether to stop debugging, then waits for it and its program to end.
    /// </summary>
    public async Task<Observation> InstanceExits()
    {
        var instance = long.Parse(test.Client.SessionId["vs-".Length..], CultureInfo.InvariantCulture);
        IReadOnlyList<string> answered = [];

        if (ProcessFacts.Find(instance) is not null)
        {
            answered = await test.Client.AnswerStopPromptAsync();
        }

        var exited = await Wait.UntilAsync(
            () => ProcessFacts.Find(instance) is null && ProcessFacts.Find(test.ProcessId) is null,
            TimeSpan.FromSeconds(60));

        return new Observation(new { exited, answered }, exited);
    }

    // --- a copy of the fixture that was never built

    public async Task<Observation> OpenUnbuiltCopy()
    {
        var root = test.Run.Evidence.PathOf("unbuilt");

        if (Directory.Exists(root))
        {
            await test.Client.CallAsync(new SolutionClose());
            Directory.Delete(root, recursive: true);
        }

        var files = new FixtureFiles(root);
        files.Prepare(test.Run.Settings.FixtureSource);
        var built = Directory.GetDirectories(files.Root, "bin", SearchOption.AllDirectories);

        if (built.Length > 0)
        {
            return new Observation(new { built }, false);
        }

        await test.Run.ReopenSolutionAsync(files.MainSolution);

        return new Observation(new { solution = files.MainSolution }, true);
    }

    /// <summary>Test discovery in the IDE can lag behind the build.</summary>
    public async Task<Observation> TestsAppear(int seconds)
    {
        var arguments = test.Calls.Last(call => call.Tool == "test_discover").Arguments;
        var count = 0;

        await Wait.UntilAsync(async () =>
        {
            var reply = await test.Client.CallAsync("test_discover", arguments);
            count = reply.Succeeded ? reply.Value.Items("tests").Count : 0;

            return count > 0;
        }, TimeSpan.FromSeconds(seconds), TimeSpan.FromSeconds(3));

        return new Observation(new { count }, count > 0);
    }

    public async Task<Observation> ReopenMainSolution()
    {
        await test.Run.ReopenSolutionAsync(test.Run.Files.MainSolution);

        return Observation.Done;
    }
}
