using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S11_Debugger;

/// <summary>A start while Visual Studio still loads the projects. In the C++ solution, which loads slowly.</summary>
public sealed class EarlyStartTests(RunFixture fixture) : QaSuite(fixture)
{
    [QaCase("S11-C019", "Start right after a solution opened", Priority.P1, Fixture.Cpp,
        Tools = "debug_start debug_stop solution_close solution_open")]
    public Task StartRightAfterASolutionOpened() => Contract(async test =>
    {
        // The project is the only one of the solution, so it is the startup project. The first start builds it.
        await test.Ok(new DebugStart());
        await test.Ok(new DebugStop());

        for (var round = 1; round <= 3; round++)
        {
            await test.Ok(new SolutionClose());
            await test.Ok(new SolutionOpen(test.Run.Files.PathOf("QaNative.slnx")));

            var started = await test.Try(new DebugStart());

            test.Check(started.Succeeded, $"Round {round}: debug_start works: {started.Short()}");
            await test.Ok(new DebugStop());
        }
    });
}
