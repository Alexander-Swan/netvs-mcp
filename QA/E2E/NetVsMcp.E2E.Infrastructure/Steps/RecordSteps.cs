namespace NetVsMcp.E2E.Infrastructure.Steps;

/// <summary>
/// What the fixture programs recorded about themselves. Paths are relative to the fixture folder and may hold
/// placeholders.
/// </summary>
internal sealed class RecordSteps(TestCase test)
{
    private static readonly string[] Inputs =
        ["click", "double-click", "right-click", "text", "key", "drag", "drop", "input"];
    private static readonly TimeSpan Settle = TimeSpan.FromMilliseconds(500);

    private RecordCursor Cursor => test.Cursor;

    /// <summary>
    /// A record of one kind is written. With <paramref name="sinceStart"/>, only lines after the last debug start
    /// count.
    /// </summary>
    public async Task<Observation> Appears(string path, string kind, int seconds, bool sinceStart = false)
    {
        var file = test.ResolvePath(path);
        var skip = sinceStart ? test.LinesAtStart(file) : 0;

        return new Observation(
            new { kind },
            await Wait.UntilAsync(
                () => RecordFile.Parse(RecordFile.Lines(file).Skip(skip)).Any(record => record.Is(kind)),
                Seconds(seconds)));
    }

    /// <summary>
    /// A program started by the debugger is ready. Its record file has a name with a PID that is not known yet.
    /// </summary>
    public async Task<Observation> NewProcessIsReady(string folder, string files)
    {
        var ready = await Wait.UntilAsync(
            () => Directory.EnumerateFiles(test.Run.Files.PathOf(folder), files)
                .Any(file =>
                    RecordFile.Parse(RecordFile.Lines(file).Skip(test.LinesAtStart(file))).Any(record =>
                        record.Is("ready"))),
            Seconds(30));

        return new Observation(new { ready }, ready);
    }

    /// <summary>A program started. Keeps its PID under the given name.</summary>
    public async Task<Observation> Started(string path, string variable)
    {
        var (_, records) = await Cursor.TakeWhenAsync(
            test.ResolvePath(path),
            items => items.Any(item => item.Is("start")),
            Seconds(15));

        var pid = records.FirstOrDefault(record => record.Is("start")).GetInteger("pid");

        if (pid is not null)
        {
            test.Values[variable] = pid;
        }

        return new Observation(new { pid }, pid is not null);
    }

    /// <summary>The process made all its visits, recorded its end and is gone.</summary>
    public async Task<Observation> EndedWithVisits(string path, string pidVariable, int visits, int seconds)
    {
        var file = test.ResolvePath(path);
        var pid = (long)test.Values[pidVariable]!;
        List<object?> run = [];

        var ended = await Wait.UntilAsync(
            () =>
                (run = RecordFile.Read(file).LastRun(pid)).Any(record => record.Is("end"))
                    && ProcessFacts.Find(pid) is null,
            Seconds(seconds));

        var made = run.OfKind("visit").Count;

        return new Observation(new { visits = made, exited = ProcessFacts.Find(pid) is null }, ended && made == visits);
    }

    /// <summary>The last run made every visit from 0 on and recorded its end.</summary>
    public async Task<Observation> HasEveryVisit(string path, int visits)
    {
        var file = test.ResolvePath(path);

        var ended =
            await Wait.UntilAsync(() => RecordFile.Read(file).LastRun().Any(record => record.Is("end")), Seconds(15));

        var made = RecordFile.Read(file).LastRun().OfKind("visit").Values("i").Cast<long>().ToList();

        return new Observation(
            new { ended, visits = made },
            ended && made.SequenceEqual(Enumerable.Range(0, visits).Select(i => (long)i)));
    }

    /// <summary>After Hot Reload, every visit but the first ran the changed code.</summary>
    public async Task<Observation> RanChangedCode(string path, bool lastProcessOnly = false)
    {
        var (ended, records) =
            await Cursor.TakeWhenAsync(test.ResolvePath(path), items => items.Any(item => item.Is("end")), Seconds(60));

        var hot = (lastProcessOnly ? records.LastRun() : records).OfKind("visit").Values("hot");

        return new Observation(new { ended, hot }, ended && hot.Count >= 2 && hot.Skip(1).All(item => item is 2L));
    }

    public async Task<Observation> InputArrives(string path, string line, int seconds)
    {
        var (found, records) = await Cursor.TakeWhenAsync(
            test.ResolvePath(path),
            items => items.OfKind("input").Values("line").Contains(line),
            Seconds(seconds));

        return new Observation(new { lines = records.OfKind("input").Values("line") }, found);
    }

    /// <summary>Exactly these input lines arrive, in order and without empty ones between them.</summary>
    public async Task<Observation> InputsAre(string path, int seconds, params string[] expected)
    {
        var (_, records) = await Cursor.TakeWhenAsync(
            test.ResolvePath(path),
            items => items.OfKind("input").Count >= expected.Length,
            Seconds(seconds),
            Settle);

        var lines = records.OfKind("input").Values("line");

        return new Observation(new { lines }, lines.SequenceEqual(expected));
    }

    /// <summary>The program recorded its exit and its process is gone.</summary>
    public async Task<Observation> Exited(string path)
    {
        var file = test.ResolvePath(path);
        var pid = long.Parse(Path.GetFileNameWithoutExtension(file).Split('-')[^1], CultureInfo.InvariantCulture);

        return new Observation(
            new { pid },
            await Wait.UntilAsync(
                () => RecordFile.Read(file).Any(record => record.Is("exit")) && ProcessFacts.Find(pid) is null,
                Seconds(10)));
    }

    /// <summary>
    /// Notes how many clicks and text changes the program saw so far, and that later steps count from here.
    /// </summary>
    public async Task<Observation> NoteCounters(string path)
    {
        var file = test.ResolvePath(path);
        var ready = await Wait.UntilAsync(() => RecordFile.Read(file).Any(record => record.Is("ready")), Seconds(15));

        Cursor.Take(file);
        var records = RecordFile.Read(file);

        return new Observation(
            new { clicks = records.OfKind("click").Count, texts = records.OfKind("text").Count },
            ready);
    }

    public async Task<Observation> OneClick(string? path = null)
    {
        var (_, records) =
            await Cursor.TakeWhenAsync(FileOf(path), items => items.Any(item => item.Is("click")), Seconds(5), Settle);

        return new Observation(new { clicks = records.OfKind("click").Count }, records.OfKind("click").Count == 1);
    }

    /// <summary>No click or other input reached the program, not even after a pause.</summary>
    public async Task<Observation> NoInput(string? path = null)
    {
        await Task.Delay(2_000);
        var inputs = Cursor.Take(FileOf(path)).OfKind(Inputs).Values("kind");

        return new Observation(new { inputs }, inputs.Count == 0);
    }

    /// <summary>
    /// Neither the covered program nor the window over it was clicked. Then closes the covering window.
    /// </summary>
    public async Task<Observation> NothingClicked(string path)
    {
        await Task.Delay(2_000);
        var clicks = Cursor.Take(test.ResolvePath(path)).OfKind("click").Count;
        var cover = test.Desktop.Cover;
        var coverClicks = RecordFile.Read(cover.RecordPath).OfKind("cover-click").Count;

        test.Run.Programs.Stop(cover);

        return new Observation(new { clicks, coverClicks }, clicks == 0 && coverClicks == 0);
    }

    /// <summary>
    /// The program disabled its own button when it lost the foreground, and nothing was clicked anywhere.
    /// </summary>
    public async Task<Observation> DisabledWithoutClick(string path)
    {
        var file = test.ResolvePath(path);

        var disabled = await Wait.UntilAsync(
            () => RecordFile.Read(file).Any(record => record.Is("disabled-on-activate")),
            Seconds(5));

        var clicks = RecordFile.Read(file).OfKind("click").Count;
        var coverClicks = RecordFile.Read(test.Desktop.Cover.RecordPath).OfKind("cover-click").Count;

        return new Observation(new { disabled, clicks, coverClicks }, disabled && clicks == 0 && coverClicks == 0);
    }

    public Task<Observation> NoCoveredClick()
    {
        var clicks = Cursor.Take(FileOf(null)).OfKind("covered-click", "overlay-click");

        return Task.FromResult(new Observation(new { clicks }, clicks.Count == 0));
    }

    public async Task<Observation> DialogClosedWith(string path, string button)
    {
        var (closed, records) = await Cursor.TakeWhenAsync(
            test.ResolvePath(path),
            items => items.Any(item => item.Is("dialog") && JsonValue.Text(item).Contains(button)),
            Seconds(5));

        var clicks = records.OfKind("click").Count;

        return new Observation(new { closed, clicks }, closed && clicks == 0);
    }

    /// <summary>
    /// The text changed to each of these values in turn. WinForms reports a value set through automation twice.
    /// </summary>
    public async Task<Observation> TextsAre(string path, params string[] expected)
    {
        var (_, records) = await Cursor.TakeWhenAsync(
            test.ResolvePath(path),
            items => items.OfKind("text").Count >= expected.Length,
            Seconds(5),
            Settle);

        var all = records.OfKind("text").Values("text");

        var texts = all
            .Where((thread, i) => i == 0 || !Equals(thread, all[i - 1]))
            .ToList();

        var clicks = records.OfKind("click").Count;

        return new Observation(new { texts, clicks }, texts.SequenceEqual(expected) && clicks == 0);
    }

    public Task<Observation> HasLargeList(int items)
    {
        var ready = RecordFile.Read(FileOf(null)).FirstOrDefault(record => record.Is("ready"));
        var count = ready.Get("extra").GetInteger("bigViewItems");

        return Task.FromResult(
            new Observation(
                new { ready = ready is not null, items = count },
                count == items));
    }

    /// <summary>The record file of the desktop program the case started, unless a path is given.</summary>
    private string FileOf(string? path) => path is not null ? test.ResolvePath(path)
        : test.Run.Programs.Running.Single(program => program.Id == (long)test.Values["appPid"]!).RecordPath;

    private static TimeSpan Seconds(int seconds) => TimeSpan.FromSeconds(seconds);
}
