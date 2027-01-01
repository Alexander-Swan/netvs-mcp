using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S13_Breakpoints;

/// <summary>Enabling and disabling by place, and going on afterwards. In the contract solution.</summary>
public sealed class EnableContractTests(RunFixture fixture) : QaSuite(fixture)
{
    private const string Source = """
        using System;
        internal static class Program
        {
            static void Main()
            {
                for (int i = 0; i < 3; i++)
                {
                    Console.WriteLine(i); // ONE
                    Console.WriteLine(i); // TWO
                }
                Console.WriteLine("end"); // END
            }
        }
        """;

    [QaCase("S13-C013", "Breakpoints: one is enabled and disabled by its file and line", Priority.P1,
        Fixture.Contracts, Tools = "breakpoint_enable breakpoint_list breakpoint_set")]
    public Task OneIsEnabledAndDisabledByItsFileAndLine() => Contract(async test =>
    {
        var path = await PrepareAsync(test);
        var (one, two) = (LineOf(Source, "// ONE"), LineOf(Source, "// TWO"));

        foreach (var file in new[] { path, "Program.cs" })
        {
            await Change(file, one, enabled: false, found: true);
            test.Check(await Disabled() is [var off] && off == one, "Not exactly the named line was disabled.");

            await Change(file, LineOf(Source, "// END"), enabled: false, found: false);
            test.Check(await Disabled() is [var still] && still == one, "A line without a breakpoint changed another.");

            await Change(file, one, enabled: true, found: true);
            test.Check(await Disabled() is [], "The named line was not enabled again.");
        }

        var unplaced = await test.Try(new BreakpointEnable(enabled: false, line: two));
        test.Check(!unplaced.Succeeded, "A line without a file was accepted.");
        test.Check(await Disabled() is [], "The refused call disabled a breakpoint.");

        async Task Change(string file, int line, bool enabled, bool found)
        {
            var reply = await test.Try(new BreakpointEnable(enabled, documentPath: file, line: line));

            test.Check(
                reply.Succeeded && (reply.Value is true || reply.Value.IsTrue("updated")) == found,
                $"{file}:{line} was answered with {reply.Short()}");
        }

        async Task<int[]> Disabled() =>
        [
            .. (await test.Ok(new BreakpointList())).Items()
                .Where(point => point.Get("enabled") is false)
                .Select(point => int.Parse(point.GetString("location")!.Split(':')[1]))
        ];
    });

    [QaCase("S13-C014", "Breakpoints: disabling a group can let the program go on", Priority.P1, Fixture.Contracts,
        Tools = "breakpoint_group_enable breakpoint_list breakpoint_set debug_start debug_status "
            + "debug_wait_for_break")]
    public Task DisablingAGroupCanLetTheProgramGoOn() => Contract(async test =>
    {
        var path = await PrepareAsync(test);
        await test.Ok(new BreakpointSet(path, LineOf(Source, "// END"), groupName: test.Group + "-end"));
        await test.Ok(new DebugStart());
        var first = await test.WaitForBreak();

        var disabled = await test.Ok(
            new BreakpointGroupEnable(
                test.Group,
                enabled: false,
                continueExecution: true,
                settleTimeoutMilliseconds: 10_000));

        test.Check(
            disabled.GetInteger("matched") == 2 && disabled.GetInteger("updated") == 2,
            $"Not both points of the group were disabled: {Json.Write(disabled)}");

        var pause = await test.Ok(new DebugWaitForBreak(timeoutSeconds: 10));
        var location = pause.Get("callStack").Items("frames")[0].GetString("location");

        test.Check(
            pause.Get("state").GetString("stopId") != first.RequiredText("stopId")
                && $"{location}:".StartsWith($"Program.cs:{LineOf(Source, "// END")}:"),
            $"The program stopped at {location}, not at the point of the other group.");

        test.Check(
            Json.Write(disabled).Contains(pause.Get("state").RequiredText("stopId")),
            $"The reply does not tell where the program went: {Json.Write(disabled)}");

        // The option is for disabling only.
        await test.Ok(new BreakpointGroupEnable(test.Group, enabled: true, continueExecution: true));

        test.Check(
            (await test.Ok(new DebugStatus())).GetString("stopId") == pause.Get("state").GetString("stopId"),
            "Enabling a group let the program go on.");
    });

    /// <summary>Builds the program and sets the two points of its loop.</summary>
    private static async Task<string> PrepareAsync(ContractSteps test)
    {
        var path = test.PathOf("Program.cs");
        await test.Write(path, Source, save: true);
        await test.Build("Breakpoint fixture did not build.");

        foreach (var marker in new[] { "// ONE", "// TWO" })
        {
            await test.Ok(new BreakpointSet(path, LineOf(Source, marker), groupName: test.Group));
        }

        return path;
    }
}
