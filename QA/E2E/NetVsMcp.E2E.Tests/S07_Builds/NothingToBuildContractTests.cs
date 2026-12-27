using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S07_Builds;

/// <summary>
/// A configuration may leave out every project. Such a build must not take over the result of the one before.
/// </summary>
public sealed class NothingToBuildContractTests(RunFixture fixture) : QaSuite(fixture)
{
    private const string Solution = """
        <Solution>
          <Configurations>
            <BuildType Name="Debug" />
            <BuildType Name="Idle" />
          </Configurations>
          <Project Path="LiveFixture.csproj">
            <BuildType Solution="Idle|*" Project="Debug" />
            <Build Solution="Idle|*" Project="false" />
          </Project>
          <Project Path="NoSymbols/NoSymbolsFixture.csproj">
            <BuildType Solution="Idle|*" Project="Debug" />
            <Build Solution="Idle|*" Project="false" />
          </Project>
        </Solution>
        """;

    [QaCase("S07-C006", "Build: nothing to build after a failed build is no failure", Priority.P1, Fixture.Contracts,
        Tools = "build_and_get_errors build_configuration_set build_solution solution_open")]
    public Task NothingToBuildIsNoFailure() => Contract(async test =>
    {
        await FailABuildAsync(test);
        await test.Ok(new BuildConfigurationSet("Idle"));
        var build = await test.Ok(new BuildSolution(waitForBuildToFinish: true));

        test.Check(
            build.GetString("outcome") == "completed" && build.GetInteger("lastBuildInfo") == 0,
            $"A build of nothing reports the failure of the build before: {Json.Write(build)}");
    });

    [QaCase("S07-C007", "Start: a program its configuration does not build is not built", Priority.P1,
        Fixture.Contracts,
        Tools = "build_configuration_set build_solution debug_start debug_stop solution_open")]
    public Task AProgramThatIsNotBuiltStarts() => Contract(async test =>
    {
        var path = await FailABuildAsync(test);
        await test.Ok(new BuildConfigurationSet("Idle"));

        // The program of the last good build is still there.
        test.Check(
            File.Exists(test.PathOf(@"bin\Debug\net10.0\LiveFixture.exe")),
            $"The program to start is missing, although {Path.GetFileName(path)} was built before.");

        var started = await test.Try(new DebugStart());

        test.Check(
            started.Succeeded,
            $"The start built a project that the active configuration leaves out: {started.Short()}");
    });

    private static async Task<string> FailABuildAsync(ContractSteps test)
    {
        var solution = test.PathOf("Idle.slnx");
        await File.WriteAllTextAsync(solution, Solution);
        await test.Ok(new SolutionOpen(solution));
        var good = await test.Ok(new BuildAndGetErrors());

        test.Check(
            good.Get("build").GetInteger("lastBuildInfo") == 0,
            $"The solution does not build: {Json.Write(good)}");

        var path = test.PathOf("Program.cs");
        await test.Write(path, "class Broken { Missing Value; }", save: true);
        var failed = await test.Ok(new BuildSolution(waitForBuildToFinish: true));
        test.Check(failed.GetString("outcome") == "failed", "The broken program was built.");

        return path;
    }
}
