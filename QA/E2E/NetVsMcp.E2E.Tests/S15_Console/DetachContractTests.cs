using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S15_Console;

/// <summary>Starting after a detach. In the main solution, whose helper program it attaches to.</summary>
public sealed class DetachContractTests(RunFixture fixture) : QaSuite(fixture)
{
    [QaCase("S15-C02", "Start does not wait for a program that was detached and goes on", Priority.P1,
        Fixture.Console,
        Tools = "debug_attach debug_break debug_continue debug_start debug_stop process_detach startup_project_set")]
    public Task StartDoesNotWaitForADetachedProgram() => Contract(async test =>
    {
        await test.Ok(new StartupProjectSet(test.FixtureText("consoleProject")));

        // The first start also builds. The second is the usual one.
        await StartAsync(test);
        var usual = await StartAsync(test);

        var helper = await test.Run.Programs.StartAsync("QaHelper");
        await test.Ok(new DebugAttach(helper.Id));
        await test.Ok(new DebugBreak());
        await test.Ok(new DebugContinue(timeoutSeconds: 0));
        await test.Ok(new ProcessDetach(helper.Id));
        var afterDetach = await StartAsync(test);

        test.Check(!helper.Process.HasExited, "The detached program ended.");

        test.Check(
            afterDetach < usual + 5_000,
            $"The start took {afterDetach} ms after a detach, and {usual} ms after a stop.");
    });

    private static async Task<long> StartAsync(ContractSteps test)
    {
        var clock = Stopwatch.StartNew();
        await test.Ok(new DebugStart());
        var time = clock.ElapsedMilliseconds;
        await test.Ok(new DebugStop());

        return time;
    }
}
