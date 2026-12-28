using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S15_Console;

/// <summary>Calls that follow an attach or a detach at once. In the main solution, with its helper program.</summary>
public sealed class AttachTimingTests(RunFixture fixture) : QaSuite(fixture)
{
    private const int Rounds = 3;

    [QaCase("S15-C03", "A program can be terminated right after an attach", Priority.P1, Fixture.Console,
        Tools = "debug_attach debug_status process_terminate")]
    public Task AProgramCanBeTerminatedRightAfterAnAttach() => Contract(async test =>
    {
        for (var round = 1; round <= Rounds; round++)
        {
            var helper = await test.Run.Programs.StartAsync("QaHelper");
            await test.Ok(new DebugAttach(helper.Id));

            var terminated = await test.Try(new ProcessTerminate(helper.Id));

            test.Check(terminated.Succeeded, $"Round {round}: process_terminate works: {terminated.Short()}");
            test.Check(helper.Process.WaitForExit(10_000), $"Round {round}: the program ended.");

            await test.WaitFor(
                "the end of the session",
                async () => Shows((await test.Ok(new DebugStatus())).Get("mode"), "dbgDesignMode") ? "ended" : null);
        }
    });

    [QaCase("S15-C04", "A program can be started right after a detach", Priority.P1, Fixture.Console,
        Tools = "debug_attach debug_start debug_stop process_detach startup_project_set")]
    public Task AProgramCanBeStartedRightAfterADetach() => Contract(async test =>
    {
        await test.Ok(new StartupProjectSet(test.FixtureText("consoleProject")));
        var helper = await test.Run.Programs.StartAsync("QaHelper");

        for (var round = 1; round <= Rounds; round++)
        {
            await test.Ok(new DebugAttach(helper.Id));

            var detached = await test.Try(new ProcessDetach(helper.Id));
            test.Check(detached.Succeeded, $"Round {round}: process_detach works: {detached.Short()}");

            var started = await test.Try(new DebugStart());
            test.Check(started.Succeeded, $"Round {round}: debug_start works: {started.Short()}");

            test.Check(!helper.Process.HasExited, $"Round {round}: the detached program still runs.");
            await test.Ok(new DebugStop());
        }
    });
}
