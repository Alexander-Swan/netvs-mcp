namespace NetVsMcp.E2E.Infrastructure.Fixtures;

internal sealed record OwnedProgram(string Name, Process Process, ProcessIdentity Identity, object? FirstRecord)
{
    public string RecordPath { get; init; } = "";

    public int Id => Identity.Id;
}

/// <summary>Fixture programs a case starts itself, outside the debugger. Exactly these are stopped again.</summary>
internal sealed class OwnedPrograms(FixtureFiles files)
{
    private static readonly Dictionary<string, (string Executable, string RecordTag, string? ReadyKind)> Known = new()
    {
        ["QaHelper"] = (@"bin\Debug\net10.0\QaHelper.exe", "helper", "start"),
        ["QaWinForms"] = (@"bin\Debug\net10.0-windows\QaWinForms.exe", "winforms", "ready"),
        ["QaWpf"] = (@"bin\Debug\net10.0-windows\QaWpf.exe", "wpf", "ready"),
        ["QaCover"] = (@"bin\Debug\net10.0-windows\QaCover.exe", "cover", null),
        ["QaTp"] = (@"bin\Debug\net10.0\QaTp.exe", "P1", "ready"),
    };

    private readonly List<OwnedProgram> _running = [];

    public IReadOnlyList<OwnedProgram> Running => _running;

    public async Task<OwnedProgram> StartAsync(string name, params string[] arguments)
    {
        var (executable, tag, ready) = Known[name];
        var folder = files.PathOf(name);

        await files.BuildIfMissingAsync($"{name}/{name}.csproj", $"{name}/{executable}");

        // A console window of its own: standard input stays open and the program keeps running.
        var process =
            Process.Start(
                new ProcessStartInfo(Path.Combine(folder, executable), arguments)
                {
                    WorkingDirectory = folder,
                    UseShellExecute = true
                })!;

        var identity = new ProcessIdentity(process.Id, process.ProcessName, process.StartTime.ToUniversalTime());

        var program = new OwnedProgram(name, process, identity, null)
        {
            RecordPath = Path.Combine(folder, $"oracle-{tag}-{process.Id}.jsonl"),
        };

        _running.Add(program);

        if (ready is null)
        {
            return program;
        }

        object? record = null;

        // PIDs come back, so a record file from before this start does not count.
        await Wait.UntilAsync(() =>
        {
            var written =
                File.Exists(program.RecordPath)
                    && File.GetLastWriteTimeUtc(program.RecordPath) >= identity.StartTimeUtc;

            record = written
                ? RecordFile.Read(program.RecordPath).LastOrDefault(candidate => candidate.Is(ready))
                : null;

            return record is not null || process.HasExited;
        }, TimeSpan.FromSeconds(60));

        if (record is null)
        {
            throw new InvalidOperationException($"{name} ({process.Id}) wrote no {ready} record.");
        }

        _running[^1] = program with { FirstRecord = record };

        if (name is "QaWinForms" or "QaWpf")
        {
            await ActivateAsync(program);
        }

        return _running[^1];
    }

    /// <summary>
    /// While someone uses the computer, Windows keeps their window active and in front of a new one. Clicks then miss
    /// the program, and it never notices that it loses the focus.
    /// </summary>
    private static async Task ActivateAsync(OwnedProgram program)
    {
        var active = await Wait.UntilAsync(() =>
        {
            if (NativeWindows.ForegroundProcess() != program.Id
                && NativeWindows.Of(program.Id).FirstOrDefault(window => window.Visible) is { } window)
            {
                NativeWindows.Activate(window);
            }

            return NativeWindows.ForegroundProcess() == program.Id;
        }, TimeSpan.FromSeconds(5));

        if (!active)
        {
            var other = NativeWindows.ForegroundProcess();

            throw new BlockedException($"{program.Name} did not become the active window; process {other} has the "
                + "focus. Leave the computer alone during desktop tests.");
        }
    }

    public OwnedProgram? Find(string name) => _running.LastOrDefault(program => program.Name == name);

    public void Stop(OwnedProgram program)
    {
        if (!program.Process.HasExited)
        {
            program.Process.Kill();
            program.Process.WaitForExit(10_000);
        }

        _running.RemoveAll(candidate => candidate.Id == program.Id);
    }

    public IReadOnlyList<string> StopAll()
    {
        var stopped = new List<string>();

        foreach (var program in _running.AsEnumerable().Reverse().ToArray())
        {
            // A case may have told the program to end: give it a moment to do so. Every other program waits in vain.
            program.Process.WaitForExit(300);
            Stop(program);
            stopped.Add($"{program.Name} {program.Id}");
        }

        return stopped;
    }
}
