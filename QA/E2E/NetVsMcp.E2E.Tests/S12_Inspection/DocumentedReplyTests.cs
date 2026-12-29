using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S12_Inspection;

/// <summary>The form of the debugger replies. In the contract solution.</summary>
public sealed class DocumentedReplyTests(RunFixture fixture) : InspectionSuite(fixture)
{
    [QaCase("S12-C022", "Expansion: the reply has the tree of members, its next offset and context", Priority.P1,
        Fixture.Contracts, Tools = "debug_expand")]
    public Task TheReplyHasTheTreeOfMembers() => Contract(async test =>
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

        static object? Root(object? reply) => reply.Get("expansion").Get("root");

        static string Members(object? reply) => string.Join(
            ", ",
            Root(reply).Items("children").Select(child => $"{child.GetString("name")}={child.GetString("value")}"));

        var all = await Expand(maxChildren: 10);

        test.Check(
            Members(all) == "[0]=11, [1]=22, [2]=33" && Root(all).GetInteger("nextOffset") is null,
            "The tree does not have exactly the three members: " + Json.Write(all));

        var part = await Expand(maxChildren: 1);

        test.Check(
            Members(part) == "[0]=11"
                && Root(part).GetInteger("nextOffset") == 1
                && Root(part).GetString("truncationReason") == "childLimit",
            "A part of the members does not say where it goes on: " + Json.Write(part));

        var withContext = await Expand(maxChildren: 10, includeContext: true);

        test.Check(
            Members(withContext) == "[0]=11, [1]=22, [2]=33"
                && withContext.Get("context").GetInteger("frameIndex") == program.Caller,
            "The requested context does not come with the tree: " + Json.Write(withContext));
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
