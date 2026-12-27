using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S14_Tracepoints;

/// <summary>Tracepoints in a .NET Framework program that unloads application domains meanwhile.</summary>
public sealed class AppDomainTests(RunFixture fixture) : QaSuite(fixture)
{
    private const int Hits = 300;

    [QaCase("S14-C15", "Unloading an application domain loses no pending message", Priority.P1, Fixture.Contracts,
        Tools = "debug_start solution_open tracepoint_data tracepoint_set")]
    public Task UnloadingADomainLosesNoPendingMessage() => Contract(async test =>
    {
        const string Project = """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <OutputType>Exe</OutputType>
                <TargetFramework>net48</TargetFramework>
                <DebugType>portable</DebugType>
              </PropertyGroup>
            </Project>
            """;

        const string Source = """
            using System;
            using System.Threading;
            internal static class Program
            {
                static volatile bool done;
                static void Main()
                {
                    var unloader = new Thread(() =>
                    {
                        while (!done) AppDomain.Unload(AppDomain.CreateDomain("qa"));
                    });
                    unloader.Start();
                    for (int number = 1; number <= 300; number++)
                    {
                        GC.KeepAlive(number); // TRACE
                    }
                    done = true;
                    unloader.Join();
                    Thread.Sleep(2000);
                }
            }
            """;

        var folder = test.Run.Files.PathOf("Domains");
        var program = Path.Combine(folder, "Program.cs");
        var solution = test.Run.Files.PathOf("Domains.slnx");
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, "Domains.csproj"), Project);
        await File.WriteAllTextAsync(program, Source);
        await File.WriteAllTextAsync(solution, """<Solution><Project Path="Domains/Domains.csproj" /></Solution>""");
        await test.Ok(new SolutionOpen(solution));
        await test.Build("The .NET Framework program does not build.");

        // A method call is evaluated by Visual Studio itself, so its message arrives after the hit.
        await test.Ok(
            new TracepointSet(program, LineOf(Source, "// TRACE"), "n={number.ToString()}", groupName: test.Group));

        await test.Ok(new DebugStart());

        await test.WaitFor(
            "the end of the program",
            async () => await test.Client.InDesignModeAsync() ? "ended" : null,
            seconds: 50);

        var data = await test.Ok(new TracepointData(maxRecords: 500, groupName: test.Group));
        var texts = data.Items("records")
            .Select(record => JsonValue.Text(record))
            .ToArray();

        var good = Enumerable.Range(1, Hits).Count(number =>
            texts.Any(text => text.Contains($"n={number}\"") || text.Contains($"n=\\\"{number}\\\"")));

        test.Check(
            good == Hits,
            $"{good} of {Hits} messages arrived. A bad one: {texts.FirstOrDefault(text => text.Contains("error"))}");
    });
}
