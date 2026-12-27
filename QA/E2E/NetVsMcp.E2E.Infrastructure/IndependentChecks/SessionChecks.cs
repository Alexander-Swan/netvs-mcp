using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Infrastructure.IndependentChecks;

/// <summary>The listed session is the process this run started.</summary>
internal sealed class SessionIdentityCheck(TestCase test) : IndependentCheck(test)
{
    public override Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        if (step.Tool != "vs_list_sessions")
        {
            return Task.CompletedTask;
        }

        var main = Test.Run.Main;

        var session = Require(
            Result.Items().FirstOrDefault(candidate => candidate.GetString("sessionId") == main.SessionId),
            "the run's session is not listed");

        var process =
            Require(ProcessFacts.Find(session.GetInteger("processId") ?? 0), "the listed process does not exist");

        Require(
            process == main.Identity && process.Name.Equals("devenv", StringComparison.OrdinalIgnoreCase),
            $"the listed process is {process}, not {main.Identity}");

        Proven(new { process });

        return Task.CompletedTask;
    }
}

/// <summary>Windows sees the launched instance appear and end, and every other instance stay as it was.</summary>
internal sealed class LaunchedInstanceCheck(TestCase test) : IndependentCheck(test)
{
    private ProcessIdentity[] _others = [];
    private long _launched;

    public override Task Start()
    {
        _others = [.. Test.Run.OtherInstances.Where(ProcessFacts.IsRunning), Test.Run.Main.Identity];

        return Task.CompletedTask;
    }

    public override Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        if (step.Tool == "vs_launch_instance")
        {
            var session = Result as string ?? Result.GetString("sessionId") ?? "";
            Require(session.StartsWith("vs-", StringComparison.Ordinal), "no session was returned");
            _launched = long.Parse(session[3..], CultureInfo.InvariantCulture);
            var process = Require(ProcessFacts.Find(_launched), "the launched process does not exist");

            Require(
                process.Name.Equals("devenv", StringComparison.OrdinalIgnoreCase),
                $"the launched process is {process.Name}");

            Proven(new { launched = process });
        }

        if (step.Tool == "vs_close_instance")
        {
            Require(ProcessFacts.Find(_launched) is null, "the closed process still exists");
            Require(_others.All(ProcessFacts.IsRunning), "another Visual Studio instance ended or was replaced");
            Proven(new { ended = _launched, unchanged = _others.Length });
        }

        return Task.CompletedTask;
    }
}

/// <summary>A search returns exactly the marker of the copy that belongs to the named session.</summary>
internal sealed class CopyMarkersCheck(TestCase test) : IndependentCheck(test)
{
    public override Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        if (step.Tool != "find_in_files")
        {
            return Task.CompletedTask;
        }

        var copy = Sent.GetString("sessionId") == Test.Run.Main.SessionId ? 0 : 1;
        var solution = Json.ReadFile(PathOf("multi/multi.json")).Items("copies")[copy].GetString("solutionPath")!;

        var onDisk = SourceSearchCheck.ProjectSources(Path.GetDirectoryName(solution)!, "*")
            .SelectMany(SharedFile.ReadAllLines)
            .Where(line => line.Contains("qa-multi-marker"))
            .Select(line => line.Trim())
            .Order()
            .ToArray();

        var found = Result.Items()
            .Select(record => record.GetString("text")!.Trim())
            .Order()
            .ToArray();

        Require(
            onDisk.Length > 0 && found.SequenceEqual(onDisk),
            $"found [{string.Join(" | ", found)}], on disk [{string.Join(" | ", onDisk)}]");

        Proven(new { copy, onDisk });

        return Task.CompletedTask;
    }
}

/// <summary>The active document and selection are those the independent record itself set before the case.</summary>
internal sealed class ActiveDocumentCheck(TestCase test) : IndependentCheck(test)
{
    private const string Known = "QaConsole/Program.cs";

    public override async Task Start()
    {
        await Read(new DocumentOpen(Known));
        await Read(new SelectionSet(Known, startLine: 1, startColumn: 1, endLine: 1, endColumn: 6));
    }

    public override async Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        if (step.Tool != "vs_context_snapshot")
        {
            return;
        }

        var active = JsonValue.Text(await Read(new DocumentActive()));
        var selection = JsonValue.Text(await Read(new SelectionGet()));

        Require(Sources.Slashes(active).EndsWith(Known, StringComparison.Ordinal), $"the active document is {active}");
        Require(JsonValue.Text(Result).Contains("Program.cs"), "the snapshot leaves out the active document");
        Require(selection.Contains(SourceLines(Known)[0][..5]), $"the selection is {selection}");
        Proven(new { active, selection });
    }
}

/// <summary>Every returned log line is in the log file and has at least the requested severity.</summary>
internal sealed class LogLinesCheck(TestCase test) : IndependentCheck(test)
{
    private static readonly string[] Severe = ["warning", "warn", "error", "fatal", "critical"];

    /// <summary>
    /// The whole line of the file a returned line stands for, or null. Only a truncated reply may begin in the middle
    /// of a line. What is left of it can be as short as "}", which ends many lines, so a severe one is preferred.
    /// </summary>
    internal static string? FindInFile(IReadOnlyCollection<string> file, string line, bool mayBeCut) =>
        file.Contains(line) ? line
        : mayBeCut ? file
            .Where(candidate => candidate.EndsWith(line, StringComparison.Ordinal))
            .OrderByDescending(IsSevere)
            .FirstOrDefault()
        : null;

    internal static bool IsSevere(string line) =>
        JsonValue.TryParse(line, out var record)
            && (record.Get("level") ?? record.Get("logLevel")) is { } level
            && (level is 2L or 3L || Severe.Contains(JsonValue.Text(level).ToLowerInvariant()));

    public override Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        foreach (var log in Result.Items())
        {
            var file = Sources.Normalize(SharedFile.ReadAllText(log.GetString("path")!)).Split('\n');

            var lines =
                Sources.Normalize(log.GetString("text") ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries);

            foreach (var line in lines)
            {
                var full = FindInFile(file, line, log.IsTrue("truncated") && ReferenceEquals(line, lines[0]));

                Require(full is not null, "a returned line is not in the log file: " + line);
                Require(JsonValue.TryParse(full!, out _), "a log line is not JSON: " + full);
                Require(IsSevere(full!), "a line below the requested severity: " + full);
            }

            Proven(new { path = log.Get("path"), lines = lines.Length });
        }

        return Task.CompletedTask;
    }
}

/// <summary>Three calls raise the reported usage by at least three.</summary>
internal sealed class UsageCountsCheck(TestCase test) : IndependentCheck(test)
{
    public override async Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        if (number != 3)
        {
            return;
        }

        var before = await CountAsync();

        for (var i = 0; i < 3; i++)
        {
            await Read(new VsPing());
        }

        long after = 0;

        Require(
            await Wait.UntilAsync(async () => (after = await CountAsync()) >= before + 3, TimeSpan.FromSeconds(15)),
            $"the count went from {before} to {after} after three calls");

        Proven(new { before, after });
    }

    private async Task<long> CountAsync() =>
        (await Read(new VsGetUsageSummary(groupBy: "day", toolName: "vs_ping"))).Items("rows").Sum(row =>
            long.Parse(JsonValue.Text(row.Get("callCount")), CultureInfo.InvariantCulture));
}

/// <summary>
/// The extension that answers is the candidate: same bytes installed, in the VSIX and, where Windows lists it, loaded.
/// </summary>
internal sealed class InstalledCandidateCheck(TestCase test) : IndependentCheck(test)
{
    public override Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        if (step.Tool != "get_status")
        {
            return Task.CompletedTask;
        }

        var main = Test.Run.Main;

        Require(
            Result.GetString("sessionId") == main.SessionId && Result.GetInteger("processId") == main.Identity.Id,
            "another session answered: " + JsonValue.Text(Result));

        Require(
            VisualStudioInstance.SamePath(Result.GetString("solution") ?? "", Test.Run.Files.MainSolution),
            "another solution is open");

        return Task.CompletedTask;
    }

    public override Task Finish()
    {
        var recorded = Test.Run.Candidate;
        var now = Candidate.Verify(recorded.VsixPath, recorded.InstalledDllPath);
        Require(now == recorded, "the installed extension or the VSIX changed during the run");
        using var process = Process.GetProcessById(Test.Run.Main.Identity.Id);

        // Windows does not list every managed assembly as a module.
        var loaded = process.Modules
            .Cast<ProcessModule>()
            .Where(module => module.ModuleName.Equals("NetVsMcp.Vsix.dll", StringComparison.OrdinalIgnoreCase))
            .Select(module => module.FileName)
            .ToArray();

        Require(
            loaded.All(message => VisualStudioInstance.SamePath(message, recorded.InstalledDllPath)),
            "Visual Studio loaded " + string.Join(", ", loaded));

        Proven(new { now.InstalledDllSha256, now.InformationalVersion, loaded });

        return Task.CompletedTask;
    }
}
