using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S11_Debugger;

/// <summary>Start builds first and returns compiler errors instead of meeting Visual Studio's dialog.</summary>
public sealed class StartBuildContractTests(RunFixture fixture) : QaSuite(fixture)
{
    private const string Good = """
        using System;
        internal static class Program
        {
            static void Main()
            {
                int start = Environment.TickCount;
                Console.WriteLine(start); // STOP
            }
        }
        """;

    [QaCase("S11-C016", "Start: a failed build returns the compiler errors and starts nothing",
        Priority.P0, Fixture.Contracts,
        Tools = "breakpoint_set debug_start debug_status debug_wait_for_break dialog_list document_write")]
    public Task AFailedBuildReturnsTheCompilerErrors() => Contract(async test =>
    {
        var path = test.PathOf("Program.cs");
        var broken = Good.Replace("(start); // STOP", "(missing); // STOP");
        await test.Write(path, broken, save: true);

        var refused = await test.Try(new DebugStart());

        test.Check(
            !refused.Succeeded && refused.ErrorCode == "build_failed",
            "A start with a compile error was not reported as a failed build.");

        var error = refused.Json.Items("errors").Single();

        test.Check(
            error.GetString("position")?.StartsWith($"Program.cs:{LineOf(broken, "// STOP")}:") == true
                && error.GetString("description")?.StartsWith("CS0103") == true,
            "The reply does not name the compiler error and its line.");

        test.Check(
            (await test.Ok(new DialogList())).Items("dialogs").Count == 0,
            "Visual Studio opened a dialog.");

        test.Check(
            (await test.Ok(new DebugStatus())).GetString("mode") == "dbgDesignMode",
            "Something was started although the build failed.");

        await test.Write(path, Good, save: true);
        await test.Ok(new BreakpointSet(path, LineOf(Good, "// STOP"), groupName: test.Group));
        await test.Ok(new DebugStart());
        var pause = await test.WaitForBreak();

        test.Check(
            pause.GetString("breakReason") == "breakpoint",
            "The corrected program did not start without a separate build.");
    });

    [QaCase("S11-C018", "Restart: a failed build returns the compiler errors", Priority.P1, Fixture.Contracts,
        Tools = "breakpoint_set debug_restart debug_start debug_status debug_wait_for_break dialog_list "
            + "document_write")]
    public Task ARestartWithAFailedBuildReturnsTheCompilerErrors() => Contract(async test =>
    {
        var path = test.PathOf("Program.cs");
        await test.Write(path, Good, save: true);
        await test.Ok(new BreakpointSet(path, LineOf(Good, "// STOP"), groupName: test.Group));
        await test.Ok(new DebugStart());
        await test.WaitForBreak();

        // A new file on disk. An edit in the editor could make Visual Studio apply it by Hot Reload, with a dialog.
        var broken = test.PathOf("Broken.cs");
        await File.WriteAllTextAsync(broken, "internal static class Broken { static int Value => missing; }");
        ToolReply refused;

        try
        {
            refused = await test.Try(new DebugRestart());
        }
        finally
        {
            File.Delete(broken);
        }

        test.Check(
            !refused.Succeeded && refused.ErrorCode == "build_failed",
            "A restart with a compile error was not reported as a failed build.");

        test.Check(
            refused.Json.Items("errors").Single().GetString("description")?.StartsWith("CS0103") == true,
            "The reply does not name the compiler error.");

        test.Check(
            (await test.Ok(new DialogList())).Items("dialogs").Count == 0,
            "Visual Studio opened a dialog.");

        test.Check(
            (await test.Ok(new DebugStatus())).GetString("mode") == "dbgDesignMode",
            "Something was started although the build failed.");
    });

    [QaCase("S11-C017", "Start: an error in a project the program does not need is no obstacle",
        Priority.P1, Fixture.Contracts,
        Tools = "breakpoint_set debug_start debug_wait_for_break document_write solution_add_project")]
    public Task AnErrorInAnotherProjectIsNoObstacle() => Contract(async test =>
    {
        var path = test.PathOf("Program.cs");
        await test.Write(path, Good, save: true);

        // Cleanup removes files the fixture does not have.
        var folder = test.Run.Files.PathOf("Unrelated");
        var project = Path.Combine(folder, "Unrelated.csproj");
        Directory.CreateDirectory(folder);

        await File.WriteAllTextAsync(
            project,
            """<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework>"""
                + "</PropertyGroup></Project>");

        await File.WriteAllTextAsync(Path.Combine(folder, "Broken.cs"), "class Broken { Missing Value; }");
        await test.Ok(new SolutionAddProject(project));
        await test.Ok(new BreakpointSet(path, LineOf(Good, "// STOP"), groupName: test.Group));

        await test.Ok(new DebugStart());
        var pause = await test.WaitForBreak();

        test.Check(
            pause.GetString("breakReason") == "breakpoint",
            "An error in another project kept the program from starting.");
    });
}
