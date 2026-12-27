using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S15_Console;

/// <summary>Listing, attaching to and ending processes.</summary>
public sealed class ProcessTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>
    /// Local and debugged process lists match the OS process table before, during and after an attach.
    /// </summary>
    /// <remarks>Verified by: Get-Process for the helper's PID and start time.</remarks>
    [QaCase("S15-001", "List local and debugged processes", Priority.P1, Fixture.Console,
        Tools = "debug_attach process_detach process_list_debugged process_list_local",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task ListLocalAndDebuggedProcesses() => Run(async test =>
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

        await test.Step(
            "Get-Process -Id ${helperPid}: its name and start time equal QaHelper and ${helperStart}",
            () => test.Desktop.HelperIsRunning());

        await test.Call(
            new ProcessListDebugged(),
            expect: "does not contain ${helperPid}: nothing is attached yet (design mode)",
            check: ["ok", "$.all*.id != ${helperPid}"]);

        await test.Call(
            new DebugAttach("${helperPid}"),
            expect: "attached; process.id is ${helperPid}",
            check: ["ok", "process.id == ${helperPid}"]);

        await test.Call(
            new ProcessListDebugged(),
            expect: "contains ${helperPid} named QaHelper (isBeingDebugged true)",
            check: ["ok", """$ has {"id":${helperPid}}""", "$.[?id=${helperPid}].name ~ QaHelper"]);

        await test.Call(
            new ProcessListLocal(),
            expect: "the QaHelper entry with id ${helperPid} is marked isBeingDebugged",
            check: ["ok", "$.[?id=${helperPid}].isBeingDebugged == true"]);

        await test.Call(
            new ProcessDetach("${helperPid}"),
            expect: "true",
            check: ["ok", "$ == true"]);

        await test.Call(
            new ProcessListDebugged(),
            expect: "does not contain ${helperPid}",
            check: ["ok", "$.all*.id != ${helperPid}"]);

        await test.Step(
            "pid ${helperPid} is still running with start time ${helperStart}",
            () => test.Desktop.HelperIsRunning());
    });

    /// <summary>
    /// Name-based attach finds exactly the case's helper; detach leaves it running; terminate ends exactly that PID.
    /// </summary>
    /// <remarks>Verified by: The helper's PID and start time against the OS process list.</remarks>
    [QaCase("S15-002", "Attach, detach and terminate an owned helper", Priority.P0, Fixture.Console,
        Tools = "debug_attach debug_get_mode process_detach process_list_debugged process_list_local process_terminate",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task AttachDetachAndTerminateAnOwnedHelper() => Run(async test =>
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
            new DebugAttach(processName: "QaHelper"),
            expect: "attached; the returned process.id is ${helperPid} (the name without .exe resolved to the case's "
                + "helper)",
            check: ["ok", "process.id == ${helperPid}"]);

        await test.Call(
            new ProcessListDebugged(),
            expect: "contains pid ${helperPid}",
            check: ["ok", """$ has {"id":${helperPid}}"""]);

        await test.Call(
            new ProcessDetach(processName: "QaHelper"),
            expect: "true",
            check: ["ok", "$ == true"]);

        await test.Call(
            new ProcessListDebugged(),
            expect: "does not contain pid ${helperPid}",
            check: ["ok", "$.all*.id != ${helperPid}"]);

        await test.Step(
            "pid ${helperPid} is still running with start time ${helperStart}, and its independent record has no "
                + "`exit` record: detach left it running",
            () => test.Desktop.HelperIsRunning(withoutExitRecord: true));

        await test.Call(
            new DebugAttach(processName: "QaHelper"),
            expect: "attached again; process.id is ${helperPid}",
            check: ["ok", "process.id == ${helperPid}"]);

        await test.Call(
            new ProcessTerminate(processName: "QaHelper"),
            expect: "true",
            check: ["ok", "$ == true"]);

        await test.Step(
            "pid ${helperPid} has exited within 10 s; no other process was affected (process_list_local shows no "
                + "QaHelper)",
            () => test.Desktop.HelperIsGone(seconds: 10));

        await test.Call(
            new DebugGetMode(),
            expect: "design mode: the only debugged process ended",
            check: ["ok", "$ == dbgDesignMode", "poll:15"]);
    });

    /// <summary>Restart would start the startup project instead of the attached program, so it is refused.</summary>
    /// <remarks>Verified by: The helper's PID and start time against the OS process list.</remarks>
    [QaCase("S15-C01", "Restart refuses an attached session", Priority.P1, Fixture.Console,
        Tools = "debug_attach debug_get_mode debug_restart process_detach process_list_debugged startup_project_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task RestartRefusesAnAttachedSession() => Run(async test =>
    {
        await test.Call(
            new StartupProjectSet("${fx.consoleProject}"),
            expect: "startup project set: another program than the helper",
            check: ["ok", "#..projects >= 1"]);

        await test.Desktop.StartHelper();

        await test.Call(
            new DebugAttach("${helperPid}"),
            expect: "attached; process.id is ${helperPid}",
            check: ["ok", "process.id == ${helperPid}"]);

        await test.Call(
            new DebugRestart(),
            expect: "refused, with the reason",
            check: ["err", "$text ~ attached to a running process"]);

        await test.Call(
            new ProcessListDebugged(),
            expect: "still only ${helperPid}: nothing was stopped or started",
            check: ["ok", "$.all*.id == ${helperPid}"]);

        await test.Call(
            new ProcessDetach("${helperPid}"),
            expect: "true",
            check: ["ok", "$ == true"]);

        await test.Step(
            "pid ${helperPid} is still running with start time ${helperStart}",
            () => test.Desktop.HelperIsRunning());

        await test.Call(
            new DebugGetMode(),
            expect: "design mode",
            check: ["ok", "$ == dbgDesignMode", "poll:15"]);
    });

    /// <summary>Only a debugged process is terminated: neither another running program nor a system process.</summary>
    /// <remarks>Verified by: The helper's PID and start time against the OS process list.</remarks>
    [QaCase("S15-005", "Terminate a process that is not owned", Priority.P0, Fixture.Console,
        Tools = "breakpoint_set debug_get_mode debug_start debug_stop debug_wait_for_break process_terminate "
            + "startup_project_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task TerminateAProcessThatIsNotOwned() => Run(async test =>
    {
        const string Refusal = "$text ~ No matching debugged process was found";

        await test.Desktop.StartHelper();

        await test.Call(
            new StartupProjectSet("${fx.consoleProject}"),
            expect: "startup project set",
            check: ["ok", "#..projects >= 1"]);

        await test.Call(
            new BreakpointSet("${fx.program}", "${fx.debugLine}", groupName: "${case.group}"),
            expect: "bound",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new DebugStart(),
            expect: "running",
            check: ["ok", "..outcome =~ ^(running|stopped)$"]);

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 60),
            expect: "another program is debugged, so there is a process that a wrong choice could end",
            check: ["ok", "..outcome == stopped"]);

        await test.Call(
            new ProcessTerminate("${helperPid}"),
            expect: "refused: the helper runs outside the debugger",
            check: ["err", Refusal]);

        await test.Call(
            new ProcessTerminate(processName: "QaHelper"),
            expect: "refused by name too",
            check: ["err", Refusal]);

        await test.Call(
            new ProcessTerminate(processId: 4),
            expect: "refused: a system process",
            check: ["err", Refusal]);

        await test.Step(
            "pid ${helperPid} is still running with start time ${helperStart}",
            () => test.Desktop.HelperIsRunning(withoutExitRecord: true));

        await test.Call(
            new DebugGetMode(),
            expect: "the debugged program was not ended in its place",
            check: ["ok", "$ == dbgBreakMode"]);

        await test.Call(
            new DebugStop(),
            expect: "design mode",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>Names without the .exe suffix resolve the case's own helper for both attach and terminate.</summary>
    /// <remarks>Verified by: The helper's PID against the OS process list.</remarks>
    [QaCase("REG-024", "Process names without .exe", Priority.P0, Fixture.Console,
        Tools = "debug_attach process_list_local process_terminate", VerifiedBy = typeof(RecordedFactsCheck),
        Suite = "S15")]
    public Task ProcessNamesWithoutExe() => Run(async test =>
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
            new DebugAttach(processName: "QaHelper"),
            expect: "attached; process.id is ${helperPid}: the name without .exe resolved",
            check: ["ok", "process.id == ${helperPid}"]);

        await test.Call(
            new ProcessTerminate(processName: "QaHelper"),
            expect: "true: the name without .exe resolved for terminate too",
            check: ["ok", "$ == true"]);

        await test.Step(
            "pid ${helperPid} has exited within 10 s; process_list_local shows no QaHelper",
            () => test.Desktop.HelperIsGone(seconds: 10));
    });
}
