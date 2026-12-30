using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Infrastructure.Mcp;

/// <summary>
/// Calls tools in the Visual Studio instance this run owns. Adds the session route, answers modal dialogs that hold
/// that
/// instance, and settles the operation a dialog interrupted. It never sends a change twice.
/// </summary>
internal sealed class VisualStudioClient(
    McpConnection connection,
    ToolInventory inventory,
    string sessionId,
    Evidence evidence)
{
    private static readonly TimeSpan Poll = TimeSpan.FromMilliseconds(500);

    private bool _recovering;

    public McpConnection Connection => connection;

    public ToolInventory Inventory => inventory;

    /// <summary>The session calls go to. Cases that launch their own instance change it for their duration.</summary>
    public string SessionId { get; set; } = sessionId;

    /// <summary>Further sessions this run owns, whose dialogs it may answer.</summary>
    public HashSet<string> OtherOwnedSessions { get; } = [];

    /// <summary>Off for cases that test routing and state every route themselves.</summary>
    public bool AddRoute { get; set; } = true;

    /// <summary>Off for cases that test dialogs, and for steps that expect the blocked reply itself.</summary>
    public bool RecoverDialogs { get; set; } = true;

    public string? CaseId { get; set; }

    /// <summary>
    /// The dialogs that interrupted a call of the case and were answered so that it could go on. They do not include
    /// those of cleanup.
    /// </summary>
    public List<string> DialogsDuringCase { get; } = [];

    /// <summary>What the case may have left changed in Visual Studio, for cleanup.</summary>
    public HashSet<string> AddedWatches { get; } = [];

    public bool ConfigurationChanged { get; set; }

    public bool TaskAdded { get; set; }

    /// <summary>Gets the text of every reply to a launch, so that no launched instance is forgotten.</summary>
    public Action<string>? Launched { get; set; }

    /// <summary>
    /// Whether this client asked for a build since the solution was opened. Visual Studio has no build state before the
    /// first one.
    /// </summary>
    public bool BuildRequested { get; private set; }

    public Task<ToolReply> CallAsync(
        string tool,
        object? arguments = null,
        bool route = true,
        string client = McpConnection.DefaultClient,
        TimeSpan? timeout = null) =>
        CallAsync(tool, Json.Arguments(arguments ?? new { }), route, client, timeout);

    public async Task<ToolReply> CallAsync(
        string tool,
        Dictionary<string, object?> arguments,
        bool route = true,
        string client = McpConnection.DefaultClient,
        TimeSpan? timeout = null)
    {
        var sent = Routed(tool, arguments, route);
        var reply = await SendAsync(tool, sent, client, timeout);

        if (!RecoverDialogs || _recovering || tool.StartsWith("dialog_") || !reply.IsModal)
        {
            return reply;
        }

        return await RecoverAsync(tool, sent, reply, client, timeout);
    }

    /// <summary>Calls a tool that has to succeed and returns its value.</summary>
    public Task<ToolReply> CallAsync(
        ToolCall call,
        bool route = true,
        string client = McpConnection.DefaultClient,
        TimeSpan? timeout = null) =>
        CallAsync(call.Tool, call.Arguments, route, client, timeout);

    public Task<object?> ReadAsync(ToolCall call) => ReadAsync(call.Tool, call.Arguments);

    public async Task<object?> ReadAsync(
        string tool,
        object? arguments = null) => (await CallAsync(tool, arguments)).Require(tool);

    /// <summary>
    /// A call that timed out does not end the change it started. Nothing else may be changed, and nothing cleaned up,
    /// until Visual Studio reports that no change is active.
    /// </summary>
    public async Task RequireIdleAsync(bool requireUnpaused = false, string? session = null)
    {
        var reply = await CallAsync("session_automation_control", new { sessionId = session ?? SessionId });

        if (!reply.Succeeded)
        {
            throw new InvalidOperationException("Cannot tell whether a change is still active: " + reply.Short());
        }

        var value = reply.Value;

        if (value.Get("activeMethod") is string { Length: > 0 } active)
        {
            throw new InvalidOperationException($"An earlier change is still active ({active}); nothing further was "
                + "changed.");
        }

        var paused = value as bool? ?? value.Get("paused") as bool?
            ?? throw new InvalidOperationException("Unknown automation state; nothing further was changed.");

        if (requireUnpaused && paused)
        {
            throw new InvalidOperationException("Automation is already paused.");
        }
    }

    public async Task<bool> InDesignModeAsync(string? session = null)
    {
        var mode = await CallAsync("debug_get_mode", session is null ? null : new { sessionId = session });

        return mode.Text.Contains("Design");
    }

    /// <summary>
    /// Answers the modal dialogs of one owned instance with their dismissing button. A stop-debugging prompt is
    /// answered
    /// Yes, and a save prompt Don't Save, only during cleanup.
    /// </summary>
    public Task<IReadOnlyList<string>> AnswerDialogsAsync(
        bool cleanup = false,
        string? session = null,
        int rounds = 10) =>
        AnswerDialogsAsync(dialog => DialogPolicy.Choose(dialog, cleanup), session, rounds);

    /// <summary>Lets an instance that was told to close stop its debugger. Leaves every other dialog alone.</summary>
    public Task<IReadOnlyList<string>> AnswerStopPromptAsync() =>
        AnswerDialogsAsync(DialogPolicy.StopDebugging, session: null, rounds: 1);

    private async Task<IReadOnlyList<string>> AnswerDialogsAsync(
        Func<object?, object?> choose,
        string? session,
        int rounds)
    {
        var answered = new List<string>();

        for (var round = 0; round < rounds; round++)
        {
            var target = session ?? SessionId;

            var reply =
                await SendAsync("dialog_list", new() { ["sessionId"] = target }, McpConnection.DefaultClient, null);

            if (!reply.Succeeded || reply.Value.Items() is not [var dialog, ..])
            {
                break;
            }

            if (choose(dialog) is not { } button)
            {
                break;
            }

            await SendAsync(
                "dialog_respond",
                new()
                {
                    ["sessionId"] = target,
                    ["dialogId"] = dialog.Get("dialogId"),
                    ["buttonId"] = button.Get("buttonId")
                },
                McpConnection.DefaultClient,
                null);

            evidence.Append(
                "dialogs.jsonl",
                new
                {
                    @case = CaseId,
                    sessionId = target,
                    title = dialog.Get("title"),
                    message = dialog.Get("message"),
                    button = button.Get("name")
                });

            var message = dialog.GetString("message") is { Length: > 0 } said
                ? ": " + string.Join(' ', said.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
                : "";

            answered.Add($"'{dialog.Get("title")}'{message} -> {button.Get("name")}");
            await Task.Delay(Poll);
        }

        return answered;
    }

    /// <summary>
    /// Waits until the operation a <c>debug_status</c> step names has ended. Another operation, or none, is an error.
    /// </summary>
    public async Task<ToolReply> WaitForOperationAsync(
        string operationId,
        Dictionary<string, object?> route,
        ToolReply? first = null)
    {
        var reply = first;

        for (var attempt = 0; attempt < 61; attempt++)
        {
            if (reply is null || attempt > 0)
            {
                reply = await CallAsync(
                    "debug_status",
                    new Dictionary<string, object?>(route) { ["operationId"] = operationId });
            }

            if (!reply.Succeeded)
            {
                throw new InvalidOperationException("Could not read the original operation: " + reply.Short());
            }

            var operation = reply.Value.Get("operation");

            if (operation.GetString("operationId") != operationId)
            {
                throw new InvalidOperationException("The status is not that of the original operation; the change "
                    + "was not sent again.");
            }

            if (reply.IsBlocked)
            {
                DialogsDuringCase.AddRange(await AnswerDialogsAsync(session: route.GetString("sessionId")));
            }

            if (operation.GetString("status") != "running")
            {
                return reply;
            }

            await Task.Delay(Poll);
        }

        throw new InvalidOperationException($"Operation {operationId} did not end; the change was not sent again.");
    }

    private Dictionary<string, object?> Routed(string tool, Dictionary<string, object?> arguments, bool route)
    {
        var sent = new Dictionary<string, object?>(arguments);

        if (route && AddRoute && inventory.RouteParameter(tool) is { } parameter
            && !new[] { "sessionId", "session", "solutionPath", "solutionName", "ownershipToken" }.Any(
                sent.ContainsKey))
        {
            sent[parameter] = SessionId;
        }

        return sent;
    }

    private async Task<ToolReply> SendAsync(
        string tool,
        Dictionary<string, object?> arguments,
        string client,
        TimeSpan? timeout)
    {
        var requestedBefore = BuildRequested;

        if (tool is "build_solution" or "build_project" or "build_and_get_errors")
        {
            BuildRequested = true;
        }

        var reply = await connection.CallAsync(CaseId, tool, arguments, inventory.IsWeb(tool), client, timeout);

        // Arguments refused before the call reached Visual Studio started no build.
        if (!reply.Succeeded && reply.ErrorCode == "invalid_request")
        {
            BuildRequested = requestedBefore;
        }

        switch (tool)
        {
            case "watch_add" when arguments.GetString("expression") is { } expression:
                AddedWatches.Add(expression);
                break;
            case "build_configuration_set":
                ConfigurationChanged = true;
                break;
            case "task_list_add":
                TaskAdded = true;
                break;
        }

        if (tool == "vs_launch_instance")
        {
            Launched?.Invoke(reply.Text);
        }

        if (tool is "solution_open" or "solution_close" && reply.Succeeded)
        {
            BuildRequested = false;
        }

        return reply;
    }

    private async Task<ToolReply> RecoverAsync(
        string tool,
        Dictionary<string, object?> arguments,
        ToolReply first,
        string client,
        TimeSpan? timeout)
    {
        var target = arguments.GetString("sessionId") ?? arguments.GetString("session") ?? SessionId;
        var reported = first.Json.Get("metadata").GetString("sessionId") ?? first.Value.GetString("sessionId");

        if ((target != SessionId && !OtherOwnedSessions.Contains(target))
            || (reported is not null && reported != target))
        {
            throw new InvalidOperationException("The blocked reply belongs to another session; no dialog was "
                + "answered.");
        }

        _recovering = true;
        string? error = null;
        ToolReply? last = null;

        try
        {
            return last = await SettleAsync(tool, arguments, first, target, client, timeout);
        }
        catch (Exception exception)
        {
            error = exception.Message;

            throw;
        }
        finally
        {
            _recovering = false;

            evidence.Append(
                "dialog-recovery.jsonl",
                new
                {
                    @case = CaseId,
                    tool,
                    sessionId = target,
                    firstResponse = first.Text,
                    status = error is null ? "settled" : "failed",
                    error,
                    finalResponse = last?.Text
                });
        }
    }

    private async Task<ToolReply> SettleAsync(
        string tool,
        Dictionary<string, object?> arguments,
        ToolReply first,
        string target,
        string client,
        TimeSpan? timeout)
    {
        DialogsDuringCase.AddRange(await AnswerDialogsAsync(session: target));
        var value = first.Value;

        var operationId = value.Get("operation").GetString("operationId")
            ?? value.Get("state").Get("operation").GetString("operationId")
            ?? first.Json.Get("metadata").GetString("operationId");

        // Reading the state of the debugger can be repeated, although these tools can also do more.
        var readOnly =
            inventory.IsReadOnly(tool) || tool == "debug_wait_for_break"
                || (tool == "debug_snapshot" && arguments.GetValueOrDefault("action") is null);

        var route = arguments
            .Where(argument => argument.Key is "sessionId" or "solutionName" or "solutionPath")
            .ToDictionary(argument => argument.Key, argument => argument.Value);

        if (operationId is not null)
        {
            var status = await WaitForOperationAsync(operationId, route);
            var operation = status.Value.Get("operation");

            if (operation.GetString("status") != "completed" || operation.Get("success") is false)
            {
                throw new InvalidOperationException(
                    $"The interrupted operation ended as {operation.Get("status")}: {operation.Get("message")}; "
                    + "it was not sent again.");
            }

            if (readOnly)
            {
                return await SendAsync(tool, arguments, client, timeout);
            }

            if (operation is not Dictionary<string, object?> map || !map.TryGetValue("result", out var result))
            {
                throw new InvalidOperationException("The completed change did not keep its result; it was not sent "
                    + "again.");
            }

            return new ToolReply(result.Get("success") is not false, JsonValue.Text(result), first.Milliseconds);
        }

        if (readOnly)
        {
            return await SendAsync(tool, arguments, client, timeout);
        }

        if (first.Succeeded && value.GetInteger("updated") > 0)
        {
            await RequireIdleAsync(session: target);
            var state = (await CallAsync("debug_status", new { sessionId = target })).Require("debug_status");

            if (state.GetString("mode") is null or "dbgModalBlock" || state.IsTrue("underlyingModeIsStale"))
            {
                throw new InvalidOperationException("The state after the completed change is unknown.");
            }

            return first;
        }

        throw new InvalidOperationException("The interrupted change has no operation to follow; it was not sent "
            + "again.");
    }
}
