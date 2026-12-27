using NetVsMcp.E2E.Infrastructure.Tools;
using System.Net.Http.Json;
using System.Net.WebSockets;

namespace NetVsMcp.E2E.Infrastructure.IndependentChecks;

/// <summary>
/// The wait ends only after the program really showed the element, and a wait for a missing one lasts its full time.
/// </summary>
internal sealed class LateElementCheck(TestCase test) : IndependentCheck(test)
{
    public override Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        var ended = DateTime.UtcNow;

        if (number == 2)
        {
            var shown = Require(
                RecordFile.Read(PathOf($"QaWpf/oracle-wpf-{Test.Values["appPid"]}.jsonl")).FirstOrDefault(record =>
                    record.Is("late-shown")),
                "the program has not shown the element");

            var at = DateTime.Parse(
                shown.GetString("utc")!,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal);

            Require(at <= ended, "the wait ended before the element was shown");
            Proven(new { shown = at, ended });
        }

        if (number == 4)
        {
            Require(reply!.Milliseconds >= 400, $"the wait of 500 ms ended after {reply.Milliseconds} ms");
            Proven(new { reply.Milliseconds });
        }

        return Task.CompletedTask;
    }
}

/// <summary>The reported binding error is the one broken binding in the fixture source.</summary>
internal sealed class BrokenBindingCheck(TestCase test) : IndependentCheck(test)
{
    public override Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        if (step.Tool != "diagnostics_binding_errors")
        {
            return Task.CompletedTask;
        }

        var bindings = Regex.Matches(Source("QaWpf/Program.cs"), @"new Binding\(""([^""]+)""\)")
            .Select(match => match.Groups[1].Value)
            .ToArray();

        Require(bindings is ["DoesNotExist"], "the fixture has other bindings: " + string.Join(", ", bindings));
        Require(JsonValue.Text(Result).Contains(bindings[0]), "the reply does not name the broken binding");
        Proven(new { bindings });

        return Task.CompletedTask;
    }
}

/// <summary>The application itself recorded exactly one click.</summary>
internal sealed class ApplicationClickCheck(TestCase test) : IndependentCheck(test)
{
    public override async Task Finish()
    {
        var file = PathOf($"QaWinForms/oracle-winforms-{Test.Values["appPid"]}.jsonl");
        await Wait.UntilAsync(() => RecordFile.Read(file).Any(record => record.Is("click")), TimeSpan.FromSeconds(5));
        // A second, wrong click would arrive right after the first.
        await Task.Delay(500);
        var clicks = RecordFile.Read(file).OfKind("click");
        Require(clicks.Count == 1, $"the application recorded {clicks.Count} clicks");
        Proven(clicks);
    }
}

internal sealed class NoClickRecordedCheck(TestCase test) : IndependentCheck(test)
{
    public override async Task Finish()
    {
        await Task.Delay(1_000);

        var kinds = RecordFile.Read(PathOf($"QaWpf/oracle-wpf-{Test.Values["appPid"]}.jsonl"))
            .Select(record => record.GetString("kind")!)
            .ToArray();

        Require(
            kinds.Contains("ready") && !kinds.Any(kind => kind.Contains("click")),
            "the application recorded " + string.Join(", ", kinds));

        Proven(new { kinds });
    }
}

/// <summary>
/// Windows says the process has no console, and the reply says so instead of returning text from an output pane.
/// </summary>
internal sealed class NoConsoleProcessCheck(TestCase test) : IndependentCheck(test)
{
    // AttachConsole works on the calling process, so a separate one has to try it.
    private const string TryAttach = """
        Add-Type -Namespace Qa -Name Native -MemberDefinition '[DllImport("kernel32.dll", SetLastError = true)] public static extern bool FreeConsole(); [DllImport("kernel32.dll", SetLastError = true)] public static extern bool AttachConsole(int pid);'
        $null = [Qa.Native]::FreeConsole(); $attached = [Qa.Native]::AttachConsole(PID); $code = [Runtime.InteropServices.Marshal]::GetLastWin32Error()
        exit $(if ($attached) { 1000 } else { $code })
        """;

    private const int NoConsole = 6;

    private string _sentinel = "";

    public override async Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        if (step.Tool == "output_write")
        {
            _sentinel = Sent.GetString("text")!.Trim();
            var pane = JsonValue.Text(await Read(new OutputRead(Sent.GetString("paneName"))));

            Require(
                _sentinel.Length > 0 && pane.Contains(_sentinel),
                "the marker is not in the pane, so its absence would prove nothing");
        }

        if (step.Tool != "console_read")
        {
            return;
        }

        var pid = (long)Test.Values["appPid"]!;
        Require(ProcessFacts.Find(pid) is { Name: "QaWinForms" }, "the program does not run");

        var attach = await ProcessRunner.RunAsync(
            "powershell.exe",
            ["-NoProfile", "-NonInteractive", "-Command", TryAttach.Replace("(PID)", $"({pid})")]);

        Require(
            attach.ExitCode == NoConsole,
            $"Windows does not say that the process has no console (code {attach.ExitCode})");

        var metadata = reply!.Json.Get("metadata") ?? reply.Value.Get("metadata");

        Require(
            !reply.Succeeded
                && metadata.GetString("reason") == "no-console"
                && metadata.GetString("backend") == "windows-console"
                && JsonValue.Text(metadata.Get("processId")) == $"{pid}",
            "the failure does not name process, backend and reason: " + reply.Text);

        Require(
            metadata.GetString("consoleMessage") == $"AttachConsole failed: {NoConsole}",
            "another console error: " + metadata.GetString("consoleMessage"));

        Require(
            reply.Value.Get("text") is null or "" && (_sentinel.Length == 0 || !reply.Text.Contains(_sentinel)),
            "text of the pane was returned as console output");

        Proven(new { pid, error = attach.ExitCode, metadata });
    }
}

/// <summary>The server counted exactly one request.</summary>
internal sealed class ServerRequestsCheck(TestCase test) : IndependentCheck(test)
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(5) };

    private string _statistics = "";
    private long _before;

    public override async Task BeforeStep(int number, StepSpec step)
    {
        if (number != 4)
        {
            return;
        }

        _statistics = Test.ResolveArguments(step).GetString("url")!.TrimEnd('/') + "/api/stats";
        _before = await PingsAsync();
    }

    public override async Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        if (number != 8)
        {
            return;
        }

        var after = await PingsAsync();
        Require(after == _before + 1, $"the server counted {after - _before} requests");
        Proven(new { before = _before, after });
    }

    private async Task<long> PingsAsync() =>
        (await Http.GetFromJsonAsync<Dictionary<string, long>>(_statistics))!.GetValueOrDefault("/api/ping");
}

/// <summary>
/// The page itself, asked through a separate debugging connection, shows the result of the click and the input.
/// </summary>
internal sealed class PageStateCheck(TestCase test) : IndependentCheck(test)
{
    private string _page = "";

    public override async Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        if (step.Tool == "web_connect")
        {
            _page = Sent.GetString("url")!;
        }

        var (expression, expected) = (Test.Id, number) switch
        {
            ("S18-002", 11) => ("document.querySelector('#counter').textContent + '|' + "
                + "document.querySelector('#name').value", "1|QA"),
            ("S18-005", 13) => ("document.querySelector('#count').textContent + '|' + "
                + "document.querySelector('#echo').textContent", "1|QA"),
            ("S18-006", 10 or 21) => ("document.querySelector('#count').textContent", "1"),
            _ => ("", ""),
        };

        if (expression.Length == 0)
        {
            return;
        }

        var shown = await EvaluateAsync(await Test.Run.Web.DebuggingSocketAsync(_page), expression);
        Require(shown == expected, $"the page shows {shown}, not {expected}");
        Proven(new { step = number, page = _page, shown });
    }

    private static async Task<string?> EvaluateAsync(Uri address, string expression)
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var socket = new ClientWebSocket();
        await socket.ConnectAsync(address, limit.Token);

        await socket.SendAsync(
            Encoding.UTF8.GetBytes(
                Json.Write(
                    new { id = 1, method = "Runtime.evaluate", @params = new { expression, returnByValue = true } })),
            WebSocketMessageType.Text,
            true,
            limit.Token);

        while (true)
        {
            using var message = new MemoryStream();
            var buffer = new byte[16384];
            WebSocketReceiveResult part;

            do
            {
                part = await socket.ReceiveAsync(buffer, limit.Token);
                message.Write(buffer, 0, part.Count);
            }
            while (!part.EndOfMessage);

            var reply = JsonValue.ParseOrText(Encoding.UTF8.GetString(message.ToArray()));

            if (reply.GetInteger("id") != 1)
            {
                continue;
            }

            Require(
                reply.Get("error") is null && reply.Get("result").Get("exceptionDetails") is null,
                "the page could not be asked: " + JsonValue.Text(reply));

            return reply.Get("result").Get("result").GetString("value");
        }
    }
}
