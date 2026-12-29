using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Infrastructure.IndependentChecks;

/// <summary>A separate window list shows the state each window change was to bring about.</summary>
internal sealed class WindowStatesCheck(TestCase test) : ReadBackCheck(test)
{
    public override async Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        if (step.Tool == "window_list")
        {
            return;
        }

        var expected = Result;

        var listed = Require(
            (await Read(new WindowList(includeObjectKind: true))).Items().FirstOrDefault(window =>
                window.GetString("caption") == expected.GetString("caption")),
            "the window is not listed");

        // The compact list leaves out isActive=false and isVisible=true.
        var (key, otherwise) = step.Tool == "window_activate" ? ("isActive", false) : ("isVisible", true);

        Require(
            Same(listed.Get(key) ?? otherwise, step.Tool != "toolwindow_hide"),
            $"{key} is {JsonValue.Text(listed.Get(key))} in the window list after {step.Tool}");

        Proven(new { step.Tool, listed });
    }
}

/// <summary>The task appears, is checked and disappears, and no other task changes.</summary>
internal sealed class TaskListCheck(TestCase test) : ReadBackCheck(test)
{
    private object? _before;

    public override async Task Start() => _before = await ItemsAsync();

    public override async Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        var items = await ItemsAsync();

        var own = items
            .Where(thread => thread.GetString("description") == "QA task")
            .ToArray();

        if (step.Tool == "task_list_remove")
        {
            Require(own.Length == 0 && Same(items, _before), "the task list is not as before");
        }
        else
        {
            Require(
                own.Length == 1 && own[0].IsTrue("checked") == (step.Tool == "task_list_set_checked"),
                $"{own.Length} QA tasks: {JsonValue.Text(own.FirstOrDefault())}");
        }

        Proven(new { step.Tool, tasks = items.Count });
    }

    private async Task<List<object?>> ItemsAsync() =>
        (await Read(new TaskListGet(includeUserTasks: true))).Items();
}

/// <summary>Branch and changed files are what git reports.</summary>
internal sealed class GitStatusCheck(TestCase test) : IndependentCheck(test)
{
    public override async Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        var status =
            await GitAsync(Test.Run.Files.Root, "status", "--porcelain=v1", "-z", "--untracked-files=all", "--", ".");

        var entries = status.Split('\0', StringSplitOptions.RemoveEmptyEntries);
        var changed = new List<string>();

        for (var i = 0; i < entries.Length; i++)
        {
            changed.Add(entries[i][3..]);

            // A renamed or copied file is followed by its old name.
            if (entries[i][..2].IndexOfAny(['R', 'C']) >= 0)
            {
                i++;
            }
        }

        var branch = (await GitAsync(Result.GetString("rootPath")!, "branch", "--show-current")).Trim();

        Require(
            Result.Items("changedFiles").Cast<string>().SequenceEqual(changed.Take(50)),
            "git lists other changed files: " + string.Join(", ", changed.Take(50)));

        Require((Result.GetString("branch") ?? "") == branch, "git is on branch " + branch);
        Proven(new { branch, changed = changed.Count });
    }

    private static async Task<string> GitAsync(string folder, params string[] arguments)
    {
        var git = await ProcessRunner.RunAsync("git", ["-C", folder, .. arguments]);
        Require(git.ExitCode == 0, "git failed: " + git.Output);

        return git.Output;
    }
}

internal sealed class ClearedPaneCheck(TestCase test) : ReadBackCheck(test)
{
    public override async Task Finish()
    {
        var text = (await Read(new OutputRead("QA Smoke"))).GetString("text") ?? "";
        Require(!text.Contains("SMOKE-MARKER"), "the marker is still in the cleared pane");
        Proven(new { text });
    }
}

/// <summary>Text of white space only is appended as it is.</summary>
internal sealed class WhitespaceOutputCheck(TestCase test) : IndependentCheck(test)
{
    public override async Task Finish()
    {
        await Read(new OutputWrite("  \n", "QA Reg"));
        var text = Sources.Normalize((await Read(new OutputRead("QA Reg"))).GetString("text")!);
        Require(text == "MM  \n", "the pane holds " + JsonValue.Text(text));
        Proven(new { text });
    }
}

/// <summary>The long text comes back whole, and the shorter read is a part of it.</summary>
internal sealed class WholePaneCheck(TestCase test) : IndependentCheck(test)
{
    public override Task Finish()
    {
        var written = CallsOf("output_write").Last().Arguments.GetString("text")!.TrimEnd('\r', '\n');

        var reads = CallsOf("output_read")
            .TakeLast(2)
            .Select(call => call.Reply.Value.GetString("text")!)
            .ToArray();

        Require(
            reads[0].TrimEnd('\r', '\n') == written,
            $"{reads[0].Length} of {written.Length} characters, or other text");

        Require(reads[1].Length > 0 && reads[0].Contains(reads[1]), "the short read is not a part of the text");
        Proven(new { written = written.Length, shortRead = reads[1].Length });

        return Task.CompletedTask;
    }
}

internal sealed class LocalizedCaptionsCheck(TestCase test) : IndependentCheck(test)
{
    public override Task Start()
    {
        Localized.Require(Test);

        return Task.CompletedTask;
    }

    public override async Task Finish()
    {
        var captions = (await Read(new WindowList())).Items()
            .Select(window => window.GetString("caption"))
            .ToArray();

        Require(captions.Length > 0 && !captions.Contains("Solution Explorer"), "the window captions are English");
        Proven(new { Test.Run.Settings.Lcid, captions });
    }
}

internal sealed class NoDialogLeftCheck(TestCase test) : ReadBackCheck(test)
{
    public override async Task Finish()
    {
        Require((await Read(new DialogList())).Items().Count == 0, "a dialog is still open");
        Proven(new { dialogs = 0 });
    }
}

/// <summary>
/// One build gives one started and one completed event with the operation of the build's own reply, each delivered once
/// and in order.
/// </summary>
internal sealed class BuildEventsCheck(TestCase test) : IndependentCheck(test)
{
    public override Task Finish()
    {
        var events = CallsOf("vs_events")
            .Where(call => call.Arguments.ContainsKey("afterSequence"))
            .SelectMany(call => call.Reply.Value.Items("events"))
            .Select(BuildEvent.Read)
            .ToArray();

        RequireOneStartAndOneCompletion(events);
        RequireDeliveredOnceAndInOrder(events);
        RequireSameOperationAsReply(events);

        Proven(new
        {
            operation = OwnEvents(events)[0].Operation,
            sequences = events.Select(buildEvent => buildEvent.Sequence),
        });

        return Task.CompletedTask;
    }

    private void RequireOneStartAndOneCompletion(BuildEvent[] events)
    {
        var kinds = OwnEvents(events).Select(buildEvent => buildEvent.Kind);

        Require(
            kinds.SequenceEqual(["build.started", "build.completed"]),
            $"Not one start and one completion: {string.Join(", ", events.Select(buildEvent => buildEvent.Kind))}");
    }

    private void RequireDeliveredOnceAndInOrder(BuildEvent[] events)
    {
        var sequences = events
            .Select(buildEvent => buildEvent.Sequence)
            .ToArray();

        var expected = sequences
            .Distinct()
            .Order();

        Require(
            sequences.SequenceEqual(expected),
            $"Events repeated or out of order: {string.Join(", ", sequences)}");
    }

    private void RequireSameOperationAsReply(BuildEvent[] events)
    {
        var operations = OwnEvents(events)
            .Select(buildEvent => buildEvent.Operation)
            .Distinct()
            .ToArray();

        var reply = CallsOf("build_solution").Last().Reply.Text;

        Require(
            operations is [{ } operation] && reply.Contains(operation),
            $"The events belong to another operation than the reply: {string.Join(", ", operations)}");
    }

    /// <summary>Other events may come in between. Only those of builds are judged.</summary>
    private static BuildEvent[] OwnEvents(BuildEvent[] events) =>
        [.. events.Where(buildEvent => buildEvent.Kind is "build.started" or "build.completed")];

    private sealed record BuildEvent(string? Kind, long Sequence, string? Operation)
    {
        public static BuildEvent Read(object? entry) => new(
            entry.GetString("kind"),
            entry.RequiredNumber("sequence"),
            entry.GetString("operationId"));
    }
}

/// <summary>The analytics database, read directly, has exactly the calls that were made.</summary>
internal sealed class StoredCountsCheck(TestCase test) : IndependentCheck(test)
{
    private readonly List<long> _counts = [];

    public override Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        // The summary writes buffered calls out first, so the database is current now.
        if (step.Tool == "vs_get_usage_summary")
        {
            _counts.Add(Count());
        }

        return Task.CompletedTask;
    }

    public override Task Finish()
    {
        Require(
            _counts.Count == 2 && _counts[1] - _counts[0] == 200,
            "the database counted " + string.Join(", ", _counts));

        Proven(_counts);

        return Task.CompletedTask;
    }

    private long Count() => AnalyticsDatabase.CountCalls(Test.Run.Settings.AnalyticsDatabase, "vs_ping");
}

/// <summary>The usage statistics as they are stored, read without the product.</summary>
internal static class AnalyticsDatabase
{
    public static long CountCalls(string file, string? tool = null)
    {
        using var connection =
            new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={file};Mode=ReadOnly;Pooling=False");

        connection.Open();
        using var command = connection.CreateCommand();

        command.CommandText =
            "select coalesce(sum(call_count), 0) from usage_daily where $tool is null or tool_name = $tool";

        command.Parameters.AddWithValue("$tool", (object?)tool ?? DBNull.Value);

        return (long)command.ExecuteScalar()!;
    }

    /// <summary>Lets other programs read the database, but not write to it, until the result is disposed.</summary>
    public static IDisposable BlockWrites(string file)
    {
        var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={file};Pooling=False");

        try
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "begin immediate";
            command.ExecuteNonQuery();

            return connection;
        }
        catch
        {
            connection.Dispose();

            throw;
        }
    }

    /// <summary>"ok", or what SQLite found wrong with the file.</summary>
    public static string CheckIntegrity(string file)
    {
        using var connection =
            new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={file};Mode=ReadOnly;Pooling=False");

        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "pragma integrity_check";

        return (string)command.ExecuteScalar()!;
    }
}

/// <summary>Exactly one line was added; byte order mark and line endings stayed.</summary>
internal sealed class InsertedLineCheck(TestCase test) : IndependentCheck(test)
{
    public override Task Finish()
    {
        var expected = new[]
        {
            ("crlfBomFile", "// d01\r\n", true),
            ("lfNoBomFile", "// d01\n", false),
        };

        foreach (var (name, line, mark) in expected)
        {
            var file = Path.GetRelativePath(Test.Run.Files.Root, PathOf(Value(name)));
            // Latin-1 maps every byte to one character, so this compares bytes.
            var after = Encoding.Latin1.GetString(SharedFile.ReadAllBytes(PathOf(file)));

            var before =
                Encoding.Latin1.GetString(SharedFile.ReadAllBytes(Path.Combine(Test.Run.Files.Baseline, file)));

            Require(
                before.StartsWith("\u00ef\u00bb\u00bf", StringComparison.Ordinal) == mark
                    && before.Contains("\r\n") == mark,
                $"{file} is not the encoding fixture it should be");

            Require(
                after == before.Insert(before.IndexOf('\n') + 1, line),
                $"{file} differs by more than the inserted line");

            Proven(new { file, bytes = after.Length });
        }

        return Task.CompletedTask;
    }
}

internal sealed class UnicodeBytesCheck(TestCase test) : IndependentCheck(test)
{
    public override Task Finish()
    {
        var written = CallsOf("document_write").Last().Arguments.GetString("text")!;
        var bytes = SharedFile.ReadAllBytes(Test.Run.Evidence.PathOf("unicode.cs"));
        var strict = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
        Require(Sources.Normalize(strict.GetString(bytes)).TrimStart('\ufeff') == written, "the file holds other text");

        Require(
            Sources.Normalize(CallsOf("document_read").Last().Reply.Value.GetString("text")!) == written,
            "the reply holds other text");

        Proven(new { bytes = bytes.Length });

        return Task.CompletedTask;
    }
}

internal sealed class WholeFileCheck(TestCase test) : IndependentCheck(test)
{
    public override Task Finish()
    {
        var pages = CallsOf("document_read")
            .Select(call => call.Reply.Value.GetString("text") ?? "")
            .ToArray();

        var file = SharedFile.ReadAllBytes(PathOf(Value("largeFile")));

        Require(
            Encoding.UTF8.GetBytes(string.Concat(pages)).AsSpan().SequenceEqual(file),
            "the pages together are not the file");

        Proven(new { pages = pages.Length, bytes = file.Length });

        return Task.CompletedTask;
    }
}
