using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S15_Console;

/// <summary>Reading from and writing to a program's console.</summary>
public sealed class ConsoleTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>The program receives the input and its reply is read back from its own console.</summary>
    /// <remarks>Verified by: QaHelper independent record input/exit records.</remarks>
    [QaCase("S15-003", "Console info, send and read", Priority.P0, Fixture.Console,
        Tools = "console_get_info console_read console_send process_list_local",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task ConsoleInfoSendAndRead() => Run(async test =>
    {
        await test.Call(
            new ProcessListLocal(),
            expect: "no process named QaHelper: a name lookup can only find the case's own",
            check: ["ok", "$.all*.name !~ (?i)QaHelper"]);

        await test.Desktop.StartHelper();

        await test.Call(
            new ProcessListLocal(),
            expect: "exactly one process named QaHelper: id ${helperPid}",
            check: ["ok", """$ has {"id":${helperPid}}""", "$.[?id=${helperPid}].name ~ QaHelper"]);

        await test.Call(
            new ConsoleGetInfo("${helperPid}"),
            expect: "backend=process-window-enumeration; a line with pid=${helperPid} (its console window). This only "
                + "lists windows; it does not prove a console attachment",
            check:
            [
                "ok",
                "..backend == process-window-enumeration",
                "..text ~ pid=${helperPid}"
            ]);

        await test.Call(
            new ConsoleSend("echo qa\n", "${helperPid}"),
            expect: "success; backend=windows-console; processId=${helperPid}: "
                + @"the \n is sent as one Enter key, which submits the line",
            check: ["ok", "..backend == windows-console", "..processId == ${helperPid}"]);

        await test.Step(
            """wait (max 5 s) for {"kind":"input","line":"echo qa"} in QaHelper/oracle-helper-${helperPid}.jsonl""",
            () => test.Records.InputArrives("QaHelper/oracle-helper-${helperPid}.jsonl", "echo qa", seconds: 5));

        await test.Call(
            new ConsoleSend("crlf\r\nlone-cr\rtwo\nlines\n", "${helperPid}"),
            expect: "success; backend=windows-console",
            check: ["ok", "..backend == windows-console"]);

        await test.Step(
            """wait (max 5 s): exactly four new `input` records in QaHelper/oracle-helper-${helperPid}.jsonl, in """
                + """order: "crlf", "lone-cr", "two", "lines" (\r\n is one Enter, not two; no empty line between """
                + """them)""",
            () => test.Records.InputsAre(
                "QaHelper/oracle-helper-${helperPid}.jsonl",
                seconds: 5,
                "crlf",
                "lone-cr",
                "two",
                "lines"));

        await test.Call(
            new ConsoleRead("${helperPid}", timeoutMilliseconds: 3000),
            expect: "success; backend=windows-console; source=debuggee-console; processId=${helperPid}; the text has "
                + "`QaHelper ready pid=${helperPid}` and then `echo: echo qa`",
            check:
            [
                "ok",
                "..backend == windows-console",
                "..text =~ (?s)QaHelper ready pid=${helperPid}.*echo: echo qa"
            ]);

        await test.Call(
            new ConsoleSend("exit\n", "${helperPid}"),
            expect: "success; backend=windows-console",
            check: ["ok"]);

        await test.Step(
            "the `exit` record is in QaHelper/oracle-helper-${helperPid}.jsonl and the process has ended",
            () => test.Records.Exited("QaHelper/oracle-helper-${helperPid}.jsonl"));
    });

    /// <summary>
    /// A resolved process without a console fails explicitly with reason no-console; no Output-window text is passed
    /// off as console output.
    /// </summary>
    /// <remarks>Verified by: The sentinel pane (must not appear in the result).</remarks>
    [QaCase("S15-004", "Console read of a process without a console", Priority.P1, Fixture.WinForms,
        Tools = "console_read output_write", VerifiedBy = typeof(NoConsoleProcessCheck))]
    public Task ConsoleReadOfAProcessWithoutAConsole() => Run(async test =>
    {
        await test.Desktop.StartWinForms();

        await test.Call(
            new OutputWrite("qa-fallback-${case.group}\n", "QA console fallback ${fx.winformsPid}"),
            expect: "success; the pane is created and holds the sentinel",
            check: ["ok", "$ == true"]);

        await test.Call(
            new ConsoleRead("${fx.winformsPid}"),
            expect: """failure: "Process ${fx.winformsPid} has no console that can be read (AttachConsole failed: """
                + """…)" naming output_read; reason=no-console; backend=windows-console; """
                + """processId=${fx.winformsPid}; consoleMessage starts with `AttachConsole failed:`. No text is """
                + """returned: the sentinel pane is not read in its place""",
            check:
            [
                "err",
                "$text ~ has no console that can be read",
                "$text ~ output_read",
                "$text ~ ${fx.winformsPid}"
            ]);
    });

    /// <summary>A line ending in \n reaches the program as one submitted line.</summary>
    /// <remarks>Verified by: QaHelper independent record input record.</remarks>
    [QaCase("REG-029", @"console_send submits lines on \n", Priority.P0, Fixture.Console,
        Tools = "console_send process_list_local", VerifiedBy = typeof(RecordedFactsCheck), Suite = "S15")]
    public Task ConsoleSendSubmitsLinesOnN() => Run(async test =>
    {
        await test.Call(
            new ProcessListLocal(),
            expect: "no process named QaHelper: a name lookup can only find the case's own",
            check: ["ok", "$.all*.name !~ (?i)QaHelper"]);

        await test.Desktop.StartHelper();

        await test.Call(
            new ProcessListLocal(),
            expect: "exactly one process named QaHelper: id ${helperPid}",
            check: ["ok", """$ has {"id":${helperPid}}""", "$.[?id=${helperPid}].name ~ QaHelper"]);

        await test.Call(
            new ConsoleSend("reg029\n", "${helperPid}"),
            expect: "success; backend=windows-console",
            check: ["ok", "..backend == windows-console"]);

        await test.Step(
            """wait (max 5 s) for {"kind":"input","line":"reg029"} in QaHelper/oracle-helper-${helperPid}.jsonl""",
            () => test.Records.InputArrives("QaHelper/oracle-helper-${helperPid}.jsonl", "reg029", seconds: 5));

        await test.Call(
            new ConsoleSend("exit\n", "${helperPid}"),
            expect: "success",
            check: ["ok"]);

        await test.Step(
            "the helper's `exit` record is written and pid ${helperPid} has ended",
            () => test.Records.Exited("QaHelper/oracle-helper-${helperPid}.jsonl"));
    });

    /// <summary>A process without a console is an explicit no-console failure.</summary>
    /// <remarks>Verified by: Windows, asked to attach to the console of the process.</remarks>
    [QaCase("REG-030", "console_read without a console fails", Priority.P0, Fixture.WinForms,
        Tools = "console_read", VerifiedBy = typeof(NoConsoleProcessCheck), Suite = "S15")]
    public Task ConsoleReadWithoutAConsoleFails() => Run(async test =>
    {
        await test.Desktop.StartWinForms();

        await test.Call(
            new ConsoleRead("${fx.winformsPid}"),
            expect: "failure; reason=no-console; processId=${fx.winformsPid}; no text",
            check: ["err", "$text ~ has no console", "$text ~ ${fx.winformsPid}"]);
    });
}
