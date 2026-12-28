namespace NetVsMcp.E2E.Infrastructure.Steps;

/// <summary>
/// Fixture programs a case starts outside the debugger, and what Windows says about their processes and windows.
/// </summary>
internal sealed class DesktopSteps(TestCase test)
{
    /// <summary>The window this case put over another one.</summary>
    public OwnedProgram Cover =>
        test.Run.Programs.Find("QaCover") ?? throw new InvalidOperationException("The case has not started QaCover.");

    public Task StartHelper() =>
        test.Step(
            "start a fresh QaHelper (QaHelper/bin/Debug/net10.0/QaHelper.exe, working folder QaHelper/) with its own "
                + "console window: Start-Process without redirection, "
                + "never from a redirected shell, so stdin stays open and it keeps running. Wait for its `start` "
                    + "record in QaHelper/oracle-helper-<pid>.jsonl; "
                + "save the pid as ${helperPid} and the process start time as ${helperStart}",
            async () =>
            {
                var program = await test.Run.Programs.StartAsync("QaHelper");
                test.Values["helperPid"] = (long)program.Id;
                test.Values["helperStart"] = program.Identity.StartTimeUtc.ToString("O");

                return new Observation(program.FirstRecord);
            });

    public Task StartWinForms(params string[] arguments) =>
        test.Step(
            "start a fresh QaWinForms owned by this case (QaFull build output, outside the debugger, its own folder as "
                + "the working folder); "
                + "wait for its `ready` record in QaWinForms/oracle-winforms-<pid>.jsonl; bind its pid with bind.py "
                    + "--set FX-WINFORMS.<name>=<pid> for appPid and winformsPid; "
                + "dropX/dropY come from the ready record; record its start time as ${appStart}",
            () => Start("QaWinForms", arguments));

    public Task StartWpf(params string[] arguments) =>
        test.Step(
            "start a fresh QaWpf owned by this case (QaFull build output, outside the debugger, its own folder as the "
                + "working folder); "
                + "wait for its `ready` record in QaWpf/oracle-wpf-<pid>.jsonl; bind its pid with bind.py --set "
                    + "FX-WPF.<name>=<pid> for appPid; record its start time as ${appStart}",
            () => Start("QaWpf", arguments));

    /// <summary>Starts a desktop program and binds its PID and the positions it reports.</summary>
    public async Task<Observation> Start(string name, params string[] arguments)
    {
        var program = await test.Run.Programs.StartAsync(name, arguments);
        var bound = test.Run.Bindings.Runtime;
        test.Values["appPid"] = bound["appPid"] = bound["winformsPid"] = (long)program.Id;
        test.Values["appStart"] = program.Identity.StartTimeUtc.ToString("O");
        var extra = program.FirstRecord.Get("extra");

        foreach (var position in new[] { "dropX", "dropY" }.Where(path => extra.Get(path) is not null))
        {
            bound[position] = extra.Get(position);
        }

        if (extra.Get("countButton") is { } button)
        {
            test.Values["countButton"] = button;
        }

        return new Observation(program.FirstRecord);
    }

    /// <summary>
    /// Puts a window of another process over the counting button. A topmost one has to be what a click there would
    /// reach;
    /// a normal one takes the foreground.
    /// </summary>
    public async Task<Observation> CoverButton(int seconds, bool topmost)
    {
        var button =
            test.Values.GetValueOrDefault("countButton")
                ?? throw new StepFailedException("QaWpf did not report where its button is.");

        long Read(string key) =>
            button.GetInteger(key) ?? throw new StepFailedException($"The button position has no {key}.");

        var (x, y, width, height) = (Read("x"), Read("y"), Read("width"), Read("height"));

        string[] arguments =
            [$"{x}", $"{y}", $"{width}", $"{height}", $"{seconds}", .. topmost ? Array.Empty<string>() : ["normal"]];

        var cover = await test.Run.Programs.StartAsync("QaCover", arguments);
        DesktopWindow? window = null;

        await Wait.UntilAsync(
            () =>
                (window = NativeWindows.Of(cover.Id).FirstOrDefault(candidate => candidate.Visible
                    && candidate.Title == "QA Cover")) is not null,
            TimeSpan.FromSeconds(15));

        // A normal window needs a moment to take the foreground.
        await Task.Delay(500);

        if (window is null)
        {
            return new Observation(new { shown = false }, false);
        }

        if (topmost)
        {
            NativeWindows.MakeTopmost(window);
            await Task.Delay(200);
        }
        else if (!await Wait.UntilAsync(() => NativeWindows.ForegroundProcess() == cover.Id, TimeSpan.FromSeconds(5)))
        {
            // Windows may refuse a new window the foreground. Then QaWpf stays active and the case would test nothing.
            throw new BlockedException($"Windows did not give the covering window {cover.Id} the foreground; process "
                + $"{NativeWindows.ForegroundProcess()} has it.");
        }

        var hit = NativeWindows.ProcessAt((int)(x + width / 2), (int)(y + height / 2));

        if (hit != cover.Id)
        {
            throw new BlockedException($"The covering window {cover.Id} is not at the click point; process {hit} is.");
        }

        return new Observation(new { cover.Id, shown = true }, true);
    }

    /// <summary>Whether the program's dialog lies over the centre of its counting button.</summary>
    public Task<Observation> DialogOverButton()
    {
        var button = test.Values["countButton"];
        var x = button.GetInteger("x")!.Value + button.GetInteger("width")!.Value / 2;
        var y = button.GetInteger("y")!.Value + button.GetInteger("height")!.Value / 2;

        var dialog =
            NativeWindows.Of((int)(long)test.Values["appPid"]!).FirstOrDefault(window => window.Visible
                && window.Title == "QA Dialog");

        return Task.FromResult(new Observation(new { covers = dialog?.Contains(x, y), x, y }, dialog is not null));
    }

    public Task<Observation> HelperIsRunning(bool withoutExitRecord = false)
    {
        var helper = Helper;
        var exit = withoutExitRecord && RecordFile.Read(helper.RecordPath).Any(record => record.Is("exit"));

        return Task.FromResult(
            new Observation(new { helper.Identity, exit }, ProcessFacts.IsRunning(helper.Identity) && !exit));
    }

    public async Task<Observation> HelperIsGone(int seconds, bool noneLeft = true)
    {
        var helper = Helper;

        var exited =
            await Wait.UntilAsync(() => !ProcessFacts.IsRunning(helper.Identity), TimeSpan.FromSeconds(seconds));

        var left = noneLeft ? ProcessFacts.Named("QaHelper") : [];

        return new Observation(new { exited, left }, exited && left.Length == 0);
    }

    private OwnedProgram Helper =>
        test.Run.Programs.Find("QaHelper") ?? throw new InvalidOperationException("The case has not started QaHelper.");
}
