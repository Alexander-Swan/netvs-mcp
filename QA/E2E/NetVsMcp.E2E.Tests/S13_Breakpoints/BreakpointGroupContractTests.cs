using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S13_Breakpoints;

/// <summary>Groups of breakpoints. In the contract solution.</summary>
public sealed class BreakpointGroupContractTests(RunFixture fixture) : QaSuite(fixture)
{
    [QaCase("S13-C005", "Debugger: group mutations preserve colocated caller breakpoints",
        Priority.P0, Fixture.Contracts,
        Tools = "breakpoint_group_enable breakpoint_group_remove breakpoint_list breakpoint_set")]
    public Task GroupMutationsPreserveColocatedCallerBreakpoints() => Contract(async test =>
    {
        var line = LineOf(await SharedFile.ReadAllTextAsync(test.PathOf("Program.cs")), "REGRESSION_BREAKPOINT");

        var (owned, caller) = (test.Group + "-owned", test.Group + "-caller");
        await test.Ok(new BreakpointSet("Program.cs", line, condition: "leafLocal == 7", groupName: owned));
        await test.Ok(new BreakpointSet("Program.cs", line, condition: "leafLocal == 8", groupName: caller));

        async Task<List<object?>> CallerPoints() =>
            [.. (await test.Ok(new BreakpointList())).Items().Where(breakpoint =>
                breakpoint.GetString("groupName") == caller)];

        var before = await CallerPoints();

        test.Check(
            before is [var point] && point.Get("enabled") is not false,
            "Colocated caller breakpoint was not created independently.");

        await test.Ok(new BreakpointGroupEnable(owned, enabled: false));

        test.Check(
            JsonValue.AreEqual(await CallerPoints(), before),
            "Disabling an owned group changed the caller breakpoint.");

        test.Check(await test.Ok(new BreakpointGroupRemove(owned)) is 1L, "Owned group removal was not exact.");

        test.Check(
            JsonValue.AreEqual(await CallerPoints(), before),
            "Removing an owned group changed the caller breakpoint.");
    });
}
