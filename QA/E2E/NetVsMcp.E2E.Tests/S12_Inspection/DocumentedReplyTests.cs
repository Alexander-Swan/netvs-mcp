using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S12_Inspection;

/// <summary>Replies as docs/compact-debugger-output.md describes them. In the contract solution.</summary>
public sealed class DocumentedReplyTests(RunFixture fixture) : InspectionSuite(fixture)
{
    [QaCase("S12-C022", "Expansion: members come directly, a part of them with its continuation", Priority.P1,
        Fixture.Contracts, Tools = "debug_expand")]
    public Task MembersComeDirectly() => Contract(async test =>
    {
        var program = await Pause(test);

        async Task<object?> Expand(int maxChildren, bool? includeContext = null) =>
            (await test.Reply(
                "debug_expand",
                new DebugExpand(
                    "expansionItems",
                    program.State.RequiredText("stopId"),
                    program.State.RequiredNumber("generation"),
                    maxChildren: maxChildren,
                    stackFrame: program.Caller,
                    includeContext: includeContext).Arguments)).Json;

        var all = await Expand(maxChildren: 10);

        test.Check(
            Shows(all.Get("[0]"), "11") && Shows(all.Get("[1]"), "22") && Shows(all.Get("[2]"), "33"),
            "The members are not the reply itself: " + Json.Write(all));

        var part = await Expand(maxChildren: 1);

        test.Check(
            Shows(part.Get("$value").Get("[0]"), "11")
                && part.Get("$expansion").Items("continuations").Any(item => item.GetInteger("nextOffset") == 1),
            "A part of the members has no $value and $expansion: " + Json.Write(part));

        var withContext = await Expand(maxChildren: 10, includeContext: true);

        test.Check(
            Shows(withContext.Get("$value").Get("[0]"), "11") && withContext.Get("$context") is not null,
            "The requested context does not come as $value and $context: " + Json.Write(withContext));
    });

    [QaCase("S12-C023", "Stops: a location has the column of the statement", Priority.P2, Fixture.Contracts,
        Tools = "debug_step debug_wait_for_break")]
    public Task ALocationHasTheColumnOfTheStatement() => Contract(async test =>
    {
        var source = await SharedFile.ReadAllTextAsync(test.PathOf("Program.cs"));
        var line = LineOf(source, "REGRESSION_BREAKPOINT");

        string At(int number) =>
            $"Program.cs:{number}:{source.Split('\n')[number - 1].TakeWhile(char.IsWhiteSpace).Count() + 1}";

        var program = await Pause(test, selectCaller: false);
        var stopped = program.Frames[0].GetString("location");
        var stepped = (await test.Ok(new DebugStep("Over"))).GetString("location");

        test.Check(
            stopped == At(line) && stepped == At(line + 1),
            $"The locations are {stopped} and {stepped} instead of {At(line)} and {At(line + 1)}.");
    });
}
