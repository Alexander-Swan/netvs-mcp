using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S11_Debugger;

/// <summary>A program for .NET Framework, in a solution of its own.</summary>
public sealed class NetFrameworkContractTests(RunFixture fixture) : QaSuite(fixture)
{
    private const string Project = """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <OutputType>Exe</OutputType>
            <TargetFramework>net472</TargetFramework>
          </PropertyGroup>
        </Project>
        """;

    private const string Source = """
        using System;
        internal static class Program
        {
            static void Main()
            {
                int value = 20;
                value = Twice(value); // STOP
                Console.WriteLine(value); // NEXT
            }
            static int Twice(int number)
            {
                return number * 2; // TRACE
            }
        }
        """;

    [QaCase("S11-C021", "Debugging a .NET Framework program", Priority.P1, Fixture.Contracts,
        Tools = "breakpoint_set build_solution debug_continue debug_evaluate debug_start debug_step "
            + "debug_wait_for_break module_list solution_open tracepoint_data tracepoint_set")]
    public Task DebuggingANetFrameworkProgram() => Contract(async test =>
    {
        // Cleanup removes files the fixture does not have, and returns to the usual solution.
        var folder = Directory.CreateDirectory(test.Run.Files.PathOf("Classic")).FullName;
        var solution = test.Run.Files.PathOf("Classic.slnx");
        var program = Path.Combine(folder, "Program.cs");
        await File.WriteAllTextAsync(Path.Combine(folder, "Classic.csproj"), Project);
        await File.WriteAllTextAsync(program, Source);
        await File.WriteAllTextAsync(solution, """<Solution><Project Path="Classic/Classic.csproj" /></Solution>""");
        await test.Ok(new SolutionOpen(solution));
        await test.Build("The .NET Framework program did not build.");

        await test.Ok(new BreakpointSet(program, LineOf(Source, "// STOP"), groupName: test.Group));

        await test.Ok(
            new TracepointSet(program, LineOf(Source, "// TRACE"), "number={number}", groupName: test.Group));

        await test.Ok(new DebugStart());

        var pause = await test.Ok(new DebugWaitForBreak(timeoutSeconds: 60, new[] { "callStack", "locals" }));

        test.Check(
            pause.Get("callStack").Items("frames")[0].GetString("location")!
                .StartsWith($"Classic/Program.cs:{LineOf(Source, "// STOP")}:"),
            $"The program did not stop at its breakpoint: {Json.Write(pause)}");

        test.Check(Shows(pause.Get("locals").Get("value"), "20"), "The local variable has another value.");

        var version = (await test.Ok(new DebugEvaluate("System.Environment.Version.Major"))).Get("expression");

        test.Check(
            Shows(version.Get("System.Environment.Version.Major"), "4"),
            $"The program does not run on .NET Framework: {Json.Write(version)}");

        test.Check(
            Json.Write(await test.Ok(new ModuleList(name: "Classic.exe"))).Contains(".pdb"),
            "The symbols of the program are not listed as loaded.");

        await test.Ok(new DebugStep("over"));
        await test.Ok(new DebugStep("over"));
        var value = (await test.Ok(new DebugEvaluate("value"))).Get("expression");
        test.Check(Shows(value.Get("value"), "40"), $"Stepping did not run the statement: {Json.Write(value)}");

        var records = (await test.Ok(new TracepointData(groupName: test.Group))).Items("records");

        test.Check(
            records is [var record] && record.GetString("message") == "number=20",
            $"The tracepoint recorded {Json.Write(records)}");

        var ended = await test.Ok(new DebugContinue());
        test.Check(ended.GetString("outcome") == "exited", $"The program did not end: {Json.Write(ended)}");
    });
}
