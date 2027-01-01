using System.Net;
using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S07_Builds;

/// <summary>What a build covers: the active platform, and the restore before it. In the contract solution.</summary>
public sealed class BuildScopeContractTests(RunFixture fixture) : QaSuite(fixture)
{
    [QaCase("S07-C011", "Build: a project is built for the active platform", Priority.P1, Fixture.Contracts,
        Tools = "build_configuration_set build_project solution_open")]
    public Task AProjectIsBuiltForTheActivePlatform() => Contract(async test =>
    {
        const string Solution = """
            <Solution>
              <Configurations>
                <Platform Name="Any CPU" />
                <Platform Name="x64" />
              </Configurations>
              <Project Path="Platforms/Platforms.csproj">
                <Platform Solution="*|x64" Project="x64" />
              </Project>
            </Solution>
            """;

        const string Project = """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
                <Platforms>AnyCPU;x64</Platforms>
                <DisableFastUpToDateCheck>true</DisableFastUpToDateCheck>
              </PropertyGroup>
              <Target Name="Mark" AfterTargets="Build">
                <WriteLinesToFile File="built.log" Lines="$(Configuration) $(Platform)" />
              </Target>
            </Project>
            """;

        var folder = await OpenAsync(test, "Platforms", Project, Solution);
        var marker = Path.Combine(folder, "built.log");

        foreach (var (platform, expected) in new[] { ("x64", "x64"), ("Any CPU", "AnyCPU"), ("x64", "x64") })
        {
            await test.Ok(new BuildConfigurationSet("Debug", platform));
            File.Delete(marker);
            var build = await test.Ok(new BuildProject("Platforms", waitForBuildToFinish: true));
            test.Check(build.GetString("outcome") == "completed", "The project does not build.");

            var built = File.Exists(marker)
                ? SharedFile.ReadAllLines(marker).Last()
                : "nothing";

            test.Check(built == "Debug " + expected, $"With {platform} active the tool built {built}.");
        }
    });

    [QaCase("S07-C012", "Build: a slow restore is part of the build, not its end", Priority.P1, Fixture.Contracts,
        Tools = "build_cancel build_solution build_status solution_open")]
    public Task ASlowRestoreIsPartOfTheBuild() => Contract(async test =>
    {
        const string Project = """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>
              <!-- PACKAGE -->
            </Project>
            """;

        using var source = new SlowPackageSource(TimeSpan.FromSeconds(12));
        // Visual Studio reads the settings of the solution's folder.
        await File.WriteAllTextAsync(
            test.Run.Files.PathOf("nuget.config"),
            $"""
            <configuration>
              <packageSources>
                <clear />
                <add key="slow" value="{source.Address}" allowInsecureConnections="true" />
              </packageSources>
            </configuration>
            """);

        const string Solution = """<Solution><Project Path="Restore/Restore.csproj" /></Solution>""";
        var package = $"Qa.{Guid.NewGuid():N}";
        var missing = $"""<ItemGroup><PackageReference Include="{package}" Version="1.0.0" /></ItemGroup>""";
        await OpenAsync(test, "Restore", Project.Replace("<!-- PACKAGE -->", missing), Solution);

        // The opened solution starts its restore. A build now has to wait for it.
        await test.WaitFor("the restore", () => Task.FromResult(source.Requests > 0 ? "started" : null), seconds: 30);
        var accepted = await test.Ok(new BuildSolution(waitForBuildToFinish: false));
        var buildId = accepted.GetString("buildId");
        var clock = Stopwatch.StartNew();

        while (clock.Elapsed < TimeSpan.FromSeconds(8))
        {
            var status = await test.Ok(new BuildStatus());

            test.Check(
                status.GetString("buildId") == buildId && status.GetString("outcome") is ("accepted" or "running"),
                $"The build ended before its restore: {Json.Write(status)}");

            await Task.Delay(1_000);
        }

        await test.Ok(new BuildCancel());

        var ended = await test.WaitFor(
            "the end of the build",
            async () => await test.Ok(new BuildStatus()) is var status
                && status.GetString("outcome") is not ("accepted" or "running")
                ? status
                : null,
            seconds: 40);

        test.Check(
            ended.GetString("outcome") == "canceled",
            $"A build canceled during its restore is reported as {Json.Write(ended)}");
    });

    [QaCase("S07-C013", "Build: every framework of a project is built, and an error in one is reported",
        Priority.P1, Fixture.Contracts,
        Tools = "build_and_get_errors build_project project_info solution_open")]
    public Task EveryFrameworkOfAProjectIsBuilt() => Contract(async test =>
    {
        const string Project = """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><TargetFrameworks>net10.0;net472</TargetFrameworks></PropertyGroup>
            </Project>
            """;

        const string Source = """
            public static class Target
            {
            #if NETFRAMEWORK
                public static int Value => BROKEN;
            #endif
            }
            """;

        const string Solution = """<Solution><Project Path="Targets/Targets.csproj" /></Solution>""";
        var folder = await OpenAsync(test, "Targets", Project, Solution);
        var source = Path.Combine(folder, "Target.cs");
        await File.WriteAllTextAsync(source, Source);

        var info = Json.Write(await test.Ok(new ProjectInfo("Targets")));

        test.Check(
            info.Contains("net10.0") && info.Contains("net472"),
            $"Not both frameworks of the project are named: {info}");

        var failed = await test.Ok(new BuildAndGetErrors());

        test.Check(
            failed.Get("build").GetInteger("lastBuildInfo") == 1
                && Json.Write(failed).Contains("CS0103")
                && Json.Write(failed).Contains("Target.cs:4:"),
            $"The error in the code for .NET Framework is not reported: {Json.Write(failed)}");

        await test.Write(source, Source.Replace("BROKEN", "4"), save: true);
        var build = await test.Ok(new BuildProject("Targets", waitForBuildToFinish: true));

        test.Check(
            build.GetString("outcome") == "completed" && build.GetInteger("lastBuildInfo") == 0,
            $"The corrected project does not build: {Json.Write(build)}");

        foreach (var framework in new[] { "net10.0", "net472" })
        {
            test.Check(
                File.Exists(Path.Combine(folder, "bin", "Debug", framework, "Targets.dll")),
                $"The build made no library for {framework}.");
        }
    });

    private static async Task<string> OpenAsync(ContractSteps test, string name, string project, string solution)
    {
        // Cleanup removes files the fixture does not have, and returns to the usual solution.
        var folder = test.Run.Files.PathOf(name);
        var solutionPath = test.Run.Files.PathOf(name + ".slnx");
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, name + ".csproj"), project);
        await File.WriteAllTextAsync(solutionPath, solution);
        await test.Ok(new SolutionOpen(solutionPath));

        return folder;
    }

    /// <summary>A package source on this computer that answers late, and knows no package.</summary>
    private sealed class SlowPackageSource : IDisposable
    {
        private readonly HttpListener _listener = new();
        private readonly TimeSpan _delay;
        private int _requests;

        public SlowPackageSource(TimeSpan delay)
        {
            _delay = delay;

            using (var free = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0))
            {
                free.Start();
                Address = $"http://127.0.0.1:{((IPEndPoint)free.LocalEndpoint).Port}/";
            }

            _listener.Prefixes.Add(Address);
            _listener.Start();
            _ = ServeAsync();
        }

        public string Address { get; }

        public int Requests => _requests;

        public void Dispose() => _listener.Close();

        private async Task ServeAsync()
        {
            try
            {
                while (true)
                {
                    var context = await _listener.GetContextAsync();
                    Interlocked.Increment(ref _requests);

                    _ = Task.Delay(_delay).ContinueWith(_ =>
                    {
                        context.Response.StatusCode = 404;
                        context.Response.Close();
                    });
                }
            }
            catch (Exception exception) when (exception is HttpListenerException or ObjectDisposedException)
            {
                // The case has ended.
            }
        }
    }
}
