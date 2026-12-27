using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Infrastructure.Steps;

/// <summary>
/// Steps of a contract case. These cases compute their expectations from earlier replies, files and source markers, so
/// they state them as conditions with a message instead of reply checks. The former PowerShell contracts work in the
/// small LiveFixture solution; workflows and measurements work in the run's main solution.
/// </summary>
internal sealed class ContractSteps(TestCase test)
{
    public const string Solution = "Contracts/LiveFixture.slnx";
    public const string Scratch = "Scratch.cs";
    public const string EmptyClass = "class Example {}\r\n";

    private int _checks;

    public LiveRun Run => test.Run;

    public string Id => test.Id;

    public string Group => test.Group;

    public VisualStudioClient Client => test.Client;

    public string SessionId => test.Client.SessionId;

    /// <summary>The absolute path of a file in the solution folder.</summary>
    public string PathOf(string file) => Run.Files.PathOf(Path.Combine("Contracts", file));

    /// <summary>A <c>${fx.*}</c> value of the console project.</summary>
    public object Fx(string name) =>
        Run.Bindings.Find("FX-CONSOLE", name) ?? throw new InvalidDataException($"The fixture has no value {name}.");

    public string FixtureText(string name) => (string)Fx(name);

    public long FixtureLine(string name) => (long)Fx(name);

    /// <summary>Calls a tool that has to succeed. The arguments may be split over several objects.</summary>
    public async Task<object?> Ok(string tool, params object[] arguments) => (await Reply(tool, arguments)).Value;

    /// <summary>As <see cref="Ok"/>, for a caller that needs the text or the duration as well.</summary>
    public Task<object?> Ok(ToolCall call) => Ok(call.Tool, call.Arguments);

    public Task<ToolReply> Try(ToolCall call) => Try(call.Tool, call.Arguments);

    public async Task<ToolReply> Reply(string tool, params object[] arguments)
    {
        var reply = await SendAsync(tool, arguments, recoverDialogs: true);
        var value = reply.Value;

        if (!reply.Succeeded || value.Get("success") is false)
        {
            throw new StepFailedException($"{tool} failed: {reply.Short(1_000)}");
        }

        if (value.Get("supported") is not false)
        {
            test.ProvenTools.Add(tool);
        }

        return reply;
    }

    /// <summary>
    /// Calls a tool whose refusal is a possible, or the expected, answer. It proves nothing about the tool.
    /// </summary>
    public Task<ToolReply> Try(
        string tool,
        params object[] arguments) => SendAsync(tool, arguments, recoverDialogs: false);

    /// <summary>The call has to be refused, and for the reason the case is about.</summary>
    /// <param name="reason">The error code, or a part of the error message.</param>
    public async Task Refused(ToolCall call, string reason, string message) =>
        await Refused(call.Tool, call.Arguments, reason, message);

    public async Task Refused(string tool, object arguments, string reason, string message)
    {
        var reply = await Try(tool, arguments);
        Check(!reply.Succeeded, message);

        var error = reply.Json.GetString("error") ?? reply.Text;

        Check(
            reply.ErrorCode == reason || error.Contains(reason, StringComparison.OrdinalIgnoreCase),
            $"{tool} was refused for another reason than '{reason}': {reply.Short()}");
    }

    public void Check(bool condition, string message)
    {
        _checks++;
        test.Results.Add(new StepResult(_checks, "check", condition ? "pass" : "fail", message));
        test.Log($"{(condition ? "holds" : "FAILS")}: {message}");

        if (!condition)
        {
            throw new StepFailedException(message);
        }
    }

    public PerformanceResult Performance => test.Performance;

    /// <summary>As <see cref="Check"/>, for the speed or size a performance case judges.</summary>
    public void Limit(bool holds, string message)
    {
        test.Performance.IsJudged = true;

        try
        {
            Check(holds, message);
        }
        catch (StepFailedException exception)
        {
            throw new LimitExceededException(exception.Message);
        }
    }

    /// <summary>States in the result that a part of the procedure was not carried out.</summary>
    public void NotCovered(string what)
    {
        test.NotCovered.Add(what);
        test.Log("NOT COVERED: " + what);
    }

    /// <summary>Repeats a probe until it returns a value. A failed call in it means "not yet".</summary>
    public async Task<T> WaitFor<T>(string description, Func<Task<T?>> probe, int seconds = 90) where T : class
    {
        T? found = null;
        var last = "";

        await Wait.UntilAsync(async () =>
        {
            try
            {
                found = await probe();
            }
            catch (Exception exception) when (exception is StepFailedException or InvalidOperationException)
            {
                last = exception.Message;
            }

            return found is not null;
        }, TimeSpan.FromSeconds(seconds), TimeSpan.FromMilliseconds(500));

        return found ?? throw new StepFailedException($"Timed out waiting for {description}. {last}");
    }

    public async Task<string> Text(string path = Scratch) => (await Ok(new DocumentRead(path))).GetString("text")!;

    public Task Write(
        string path,
        string text,
        bool save = false) => Ok(new DocumentWrite(path, text, saveAfterWrite: save));

    /// <summary>Leaves a file saved and closed with this text. The file on disk has to hold it afterwards.</summary>
    /// <param name="path">An absolute path.</param>
    public async Task SaveAndClose(string path, string text)
    {
        await Write(path, text);
        await Ok(new DocumentSave(path));
        await Ok(new DocumentClose(path, "Save"));

        Check(
            await SharedFile.ReadAllTextAsync(path) == text,
            $"{Path.GetFileName(path)} does not hold its final text after it was saved and closed.");
    }

    /// <summary>Saves a known text in the scratch file and returns what the editor then holds.</summary>
    public async Task<string> Reset(string text = EmptyClass)
    {
        await Write(Scratch, text, save: true);

        return await Text();
    }

    public async Task Build(string failure)
    {
        var build = await Ok(new BuildSolution(waitForBuildToFinish: true));
        Check(build.GetString("outcome") == "completed" && build.GetInteger("lastBuildInfo") == 0, failure);
    }

    /// <summary>The event position, for reading only what happens from now on.</summary>
    public async Task<object?> EventCursor() =>
        (await Ok(new DebugSnapshot(include: Array.Empty<string>()))).Get("state").Get("eventCursor");

    /// <summary>The debugger state once the program has paused.</summary>
    public async Task<object?> WaitForBreak(int seconds = 30) =>
        (await Ok(new DebugWaitForBreak(seconds))).Get("state");

    public static bool Shows(object? value, string text) => value is not null && JsonValue.Text(value) == text;

    /// <summary>The 1-based line of a source text that contains a marker.</summary>
    public static int LineOf(
        string source,
        string marker) => Array.FindIndex(source.Split('\n'), line => line.Contains(marker)) is var index and >= 0
        ? index + 1
        : throw new InvalidDataException($"Breakpoint marker is missing: {marker}.");

    private async Task<ToolReply> SendAsync(string tool, object[] arguments, bool recoverDialogs)
    {
        var sent = arguments
            .SelectMany(argument => Json.Arguments(argument))
            .ToDictionary();

        if (tool == "exception_settings_set")
        {
            await Run.Cleanup.RememberExceptionSettingAsync(sent.GetString("exceptionName")!);
        }

        var client = test.Client;
        client.RecoverDialogs = recoverDialogs;

        try
        {
            var reply = await client.CallAsync(tool, sent);
            test.Log($"{tool} {Json.Write(sent)}\n   -> {reply}");

            // A broken connection is neither a success nor a refusal.
            if (reply.Text.StartsWith(ToolReply.TransportPrefix, StringComparison.Ordinal))
            {
                throw new StepFailedException($"Whether {tool} took effect is unknown, and it was not sent again: "
                    + $"{reply.Short()}");
            }

            return reply;
        }
        finally
        {
            client.RecoverDialogs = true;
        }
    }
}
