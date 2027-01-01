using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S14_Tracepoints;

/// <summary>Clearing the records of one point or one place. In the contract solution.</summary>
public sealed class RecordScopeContractTests(RunFixture fixture) : QaSuite(fixture)
{
    private const int Rounds = 5;

    private const string Source = """
        using System;
        internal static class Program
        {
            static void Main()
            {
                for (int i = 0; i < 5; i++)
                {
                    Console.WriteLine(i); // ONE
                    Console.WriteLine(i); // TWO
                    Console.WriteLine(i); // THREE
                    Other.Show(i);
                }
                Console.WriteLine("end"); // END
            }
        }
        """;

    private const string OtherSource = """
        using System;
        internal static class Other
        {
            public static void Show(int i)
            {
                Console.WriteLine(i); // OTHER
            }
        }
        """;

    [QaCase("S14-E09", "Clear by name, line and file", Priority.P0, Fixture.Contracts,
        Tools = "breakpoint_list breakpoint_set debug_start debug_wait_for_break tracepoint_data "
            + "tracepoint_data_clear tracepoint_set")]
    public Task ClearByNameLineAndFile() => Contract(async test =>
    {
        var (path, other) = (test.PathOf("Program.cs"), test.PathOf("Other.cs"));
        await File.WriteAllTextAsync(other, OtherSource);
        await test.Write(path, Source, save: true);
        await test.Build("Record scope fixture did not build.");

        async Task<string> Trace(string file, string source, string marker) => (string)(await test.Ok(
            new TracepointSet(file, LineOf(source, marker), "{i}", groupName: test.Group)))!;

        var one = await Trace(path, Source, "// ONE");
        var two = await Trace(path, Source, "// TWO");
        var three = await Trace(path, Source, "// THREE");
        var elsewhere = await Trace(other, OtherSource, "// OTHER");
        await test.Ok(new BreakpointSet(path, LineOf(Source, "// END"), groupName: test.Group));
        await test.Ok(new DebugStart());
        await test.WaitForBreak();

        async Task<int> Count(string name) =>
            (await test.Ok(new TracepointData(name, maxRecords: 100))).Items("records").Count;

        async Task Left(string step, params int[] expected)
        {
            int[] found = [await Count(one), await Count(two), await Count(three), await Count(elsewhere)];

            test.Check(
                found.SequenceEqual(expected),
                $"After {step} the four points have {string.Join(", ", found)} records, "
                    + $"not {string.Join(", ", expected)}.");
        }

        await Left("the run", Rounds, Rounds, Rounds, Rounds);

        await test.Refused(
            new TracepointDataClear(line: LineOf(Source, "// ONE")),
            "invalid_request",
            "A line without a file was accepted.");

        await test.Refused(
            new TracepointDataClear(one, documentPath: path),
            "invalid_request",
            "Two scopes at once were accepted.");

        await Left("the refused calls", Rounds, Rounds, Rounds, Rounds);

        await Clear(new TracepointDataClear(one), Rounds);
        await Left("clearing by name", 0, Rounds, Rounds, Rounds);

        await Clear(new TracepointDataClear(documentPath: path, line: LineOf(Source, "// TWO")), Rounds);
        await Left("clearing by line", 0, 0, Rounds, Rounds);

        await Clear(new TracepointDataClear(documentPath: path), Rounds);
        await Left("clearing by file", 0, 0, 0, Rounds);

        await Clear(new TracepointDataClear(one), 0);

        var points = (await test.Ok(new BreakpointList())).Items()
            .Count(point => point.GetString("groupName") == test.Group);

        test.Check(points == 5, $"Clearing records left {points} of 5 points.");

        async Task Clear(ToolCall clear, int expected)
        {
            var removed = (await test.Ok(clear)).GetInteger("removed");
            test.Check(removed == expected, $"{removed} records were removed, not {expected}.");
        }
    });
}
