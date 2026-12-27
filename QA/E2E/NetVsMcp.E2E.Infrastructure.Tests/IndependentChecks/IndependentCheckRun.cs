namespace NetVsMcp.E2E.Infrastructure.Tests.IndependentChecks;

/// <summary>
/// Base of the tests of independent checks. Each check accepts a true reply and rejects one that only claims success.
/// The reply checks of every step here are just <c>ok</c>, so a rejection always comes from the independent check.
/// </summary>
public abstract class IndependentCheckRun : OfflineRun
{
    private protected const string ProgramFile = "QaConsole/Program.cs";

    protected override void Prepare()
    {
        foreach (var tool in new[]
        {
            "build_solution", "vs_events", "vs_get_logs", "code_document_symbols", "window_list",
            "debug_wait_for_break", "debug_source_evidence", "debug_exception", "debug_snapshot", "debug_evaluate",
            "debug_get_callstack", "debug_step", "breakpoint_group_enable", "ui_wait_for_element",
            "task_list_set_checked", "output_read", "editor_find", "document_outline",
        })
        {
            Studio.Answer(tool, "{}");
        }
    }

    private protected static Task Ok(
        TestCase test,
        string tool,
        object? arguments = null) => test.Call(tool, arguments, check: ["ok"]);

    private protected async Task Accepts(
        Func<TestCase, Task> steps,
        Type check,
        string id = "S99-001") => Assert.Null(await RunCaseAsync(steps, check, id));

    private protected async Task Rejects(string reason, Func<TestCase, Task> steps, Type check, string id = "S99-001")
    {
        var failure = await RunCaseAsync(steps, check, id);
        Assert.Contains("Independent check", failure);
        Assert.Contains(reason, failure);
    }

    private protected string Text(string path) => Sources.Normalize(File.ReadAllText(Run.Files.PathOf(path)));

    private protected void Write(string path, params object[] records)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Run.Files.PathOf(path))!);
        File.AppendAllLines(Run.Files.PathOf(path), records.Select(record => Json.Write(record)));
    }

    /// <summary>What QaConsole writes: its start, some visits, and more.</summary>
    private protected void ConsoleRuns(int visits, params object[] more) =>
        Write(
            "QaConsole/oracle-console.jsonl",
            [
                new { kind = "start", pid = 71 },
                .. Enumerable.Range(0, visits).Select(i => new { kind = "visit", i, counter = i == 0 ? 7 : 8 }),
                .. more
            ]);
}
