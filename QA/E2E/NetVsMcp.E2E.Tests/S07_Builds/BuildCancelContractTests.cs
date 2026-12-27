using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S07_Builds;

/// <summary>A cancellation stops the work and is reported only when it did. In the contract solution.</summary>
public sealed class BuildCancelContractTests(RunFixture fixture) : QaSuite(fixture)
{
    private const string Project = """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <OutputType>Exe</OutputType>
            <TargetFramework>net10.0</TargetFramework>
            <DisableFastUpToDateCheck>true</DisableFastUpToDateCheck>
          </PropertyGroup>
          <Target Name="Wait" BeforeTargets="BEFORE">
            <Exec Command="ping -n SECONDS 127.0.0.1 &gt; nul" />
          </Target>
          <Target Name="Mark" AfterTargets="Build">
            <WriteLinesToFile File="built.log" Lines="built" />
          </Target>
        </Project>
        """;

    [QaCase("S07-C008", "Build: a cancellation that comes too late does not turn a success into canceled",
        Priority.P1, Fixture.Contracts, Tools = "build_cancel build_solution build_status output_read")]
    public Task ALateCancellationDoesNotChangeTheResult() => Contract(async test =>
    {
        await OpenAsync(test, "BeforeBuild", seconds: 1);
        var marker = test.Run.Files.PathOf(@"Slow\built.log");

        // How long a build takes, for aiming at its end.
        await test.Build("The slow project does not build.");
        var clock = Stopwatch.StartNew();
        await test.Build("The slow project does not build again.");
        var length = clock.ElapsedMilliseconds;

        for (var round = 0; round < 14; round++)
        {
            File.Delete(marker);
            await test.Ok(new BuildSolution(waitForBuildToFinish: false));
            await WaitForAsync(() => File.Exists(marker), TimeSpan.FromMilliseconds(length * 3));

            // Task.Delay cannot wait for one millisecond.
            var aim = Stopwatch.StartNew();
            SpinWait.SpinUntil(() => aim.ElapsedMilliseconds >= round * 2);
            var cancel = await test.Try(new BuildCancel());
            var ended = await EndAsync(test);
            var summary = await SummaryAsync(test);

            test.Check(cancel.Succeeded, $"Round {round}: the cancellation failed: {cancel.Short()}");

            test.Check(
                ended != "canceled" || !summary.Contains("1 succeeded, 0 failed"),
                $"Round {round}: the build is reported as canceled, but Visual Studio finished it: {summary}");
        }
    });

    [QaCase("S07-C009", "Build: canceling a rebuild while it cleans also stops its build", Priority.P1,
        Fixture.Contracts, Tools = "build_cancel build_status rebuild_solution")]
    public Task CancelingARebuildWhileItCleansStopsIt() => Contract(async test =>
    {
        await OpenAsync(test, "BeforeClean", seconds: 6);
        var marker = test.Run.Files.PathOf(@"Slow\built.log");
        var rebuild = test.Client.CallAsync(new RebuildSolution(waitForBuildToFinish: true), client: "e2e-rebuild");

        await RunningAsync(test);
        await test.Ok(new BuildCancel());
        var reply = await rebuild;

        test.Check(
            reply.Value.GetString("outcome") == "canceled" && !File.Exists(marker),
            $"The rebuild went on after it was canceled: {reply.Short()}");
    });

    [QaCase("S07-C010", "Start: a canceled build is not reported as a failed one", Priority.P1, Fixture.Contracts,
        Tools = "build_cancel build_status debug_start startup_project_set")]
    public Task ACanceledStartIsNotAFailedBuild() => Contract(async test =>
    {
        await OpenAsync(test, "BeforeBuild", seconds: 8);
        await test.Ok(new StartupProjectSet("Slow"));
        var start = test.Client.CallAsync(new DebugStart(), client: "e2e-start");

        await RunningAsync(test);
        await test.Ok(new BuildCancel());
        var reply = await start;

        test.Check(!reply.Succeeded, "The program was started although its build was canceled.");

        test.Check(
            reply.ErrorCode != "build_failed" && !reply.Text.Contains("The build failed"),
            $"The canceled build is reported as a failed one: {reply.Short(600)}");
    });

    private static async Task RunningAsync(ContractSteps test) => await test.WaitFor(
        "the running build",
        async () => await test.Ok(new BuildStatus()) is var status
            && status.GetString("state") == "vsBuildStateInProgress"
            ? status
            : null,
        seconds: 20);

    private static async Task<string?> EndAsync(ContractSteps test)
    {
        var ended = await test.WaitFor(
            "the end of the build",
            async () => await test.Ok(new BuildStatus()) is var status
                && status.GetString("state") != "vsBuildStateInProgress"
                && status.GetString("outcome") is not ("accepted" or "running")
                ? status
                : null);

        return ended.GetString("outcome");
    }

    /// <summary>Visual Studio writes the summary after the build has ended.</summary>
    private static async Task<string> SummaryAsync(ContractSteps test) => await test.WaitFor(
        "the summary of the build",
        async () => ((await test.Ok(new OutputRead("Build"))).GetString("text") ?? "")
            .Split('\n')
            .FirstOrDefault(line => line.Contains("=====") || line.Contains("cancel")),
        seconds: 10);

    private static async Task WaitForAsync(Func<bool> condition, TimeSpan limit)
    {
        var clock = Stopwatch.StartNew();

        while (!condition() && clock.Elapsed < limit)
        {
            await Task.Delay(5);
        }
    }

    /// <summary>Opens a solution whose only project waits in one target. Cleanup returns to the usual one.</summary>
    private static async Task OpenAsync(ContractSteps test, string before, int seconds)
    {
        var folder = test.Run.Files.PathOf("Slow");
        var solution = test.Run.Files.PathOf("Slow.slnx");
        Directory.CreateDirectory(folder);
        var project = Project.Replace("BEFORE", before).Replace("SECONDS", $"{seconds + 1}");
        await File.WriteAllTextAsync(Path.Combine(folder, "Slow.csproj"), project);
        await File.WriteAllTextAsync(Path.Combine(folder, "Program.cs"), "System.Console.ReadLine();");
        await File.WriteAllTextAsync(solution, """<Solution><Project Path="Slow/Slow.csproj" /></Solution>""");
        await test.Ok(new SolutionOpen(solution));

        // The restore after opening must not be part of the case.
        await test.Build("The slow project does not build.");
        File.Delete(Path.Combine(folder, "built.log"));
    }
}
