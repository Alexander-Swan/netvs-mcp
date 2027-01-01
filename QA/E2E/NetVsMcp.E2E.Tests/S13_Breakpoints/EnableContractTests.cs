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
