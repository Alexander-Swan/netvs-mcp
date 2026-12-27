using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S13_Breakpoints;

/// <summary>Groups of breakpoints.</summary>
public sealed class BreakpointGroupTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>
    /// Group operations act on exactly the group's members, in any casing, and never on another group.
    /// </summary>
    /// <remarks>Verified by: breakpoint_group_list and breakpoint_list before and after each operation.</remarks>
    [QaCase("S13-003", "Breakpoint groups", Priority.P1, Fixture.Console,
        Tools = "breakpoint_group_enable breakpoint_group_list breakpoint_group_remove breakpoint_list breakpoint_set",
        VerifiedBy = typeof(PointGroupsCheck))]
    public Task BreakpointGroups() => Run(async test =>
    {
        await test.Call(
            new BreakpointSet("${fx.program}", "${fx.debugLine}", groupName: "qa-grp-s13003"),
            expect: "bound",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new BreakpointSet("${fx.program}", "${fx.debugLine2}", groupName: "qa-grp-s13003"),
            expect: "bound",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new BreakpointSet("${fx.program}", "${fx.hotLine}", groupName: "qa-ctl-s13003"),
            expect: "bound (control group)",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new BreakpointGroupList(groupName: "qa-grp-s13003"),
            expect: "exactly 2 points (debugLine, debugLine2), both enabled",
            check:
            [
                "ok",
                """#["qa-grp-s13003"] == 2""",
                "$text ~ :${fx.debugLine}:",
                "$text ~ :${fx.debugLine2}:",
                """$text !~ "enabled":false"""
            ]);

        await test.Call(
            new BreakpointGroupList(groupName: "qa-ctl-s13003"),
            expect: "exactly 1 point (hotLine), enabled",
            check: ["ok", """#["qa-ctl-s13003"] == 1""", "$text ~ :${fx.hotLine}:", """$text !~ "enabled":false"""]);

        await test.Call(
            new BreakpointGroupEnable("QA-GRP-S13003", enabled: false),
            expect: "matched 2, updated 2: the casing variant selects the group (ordinal, case-insensitive)",
            check: ["ok", "matched == 2", "updated == 2"]);

        await test.Call(
            new BreakpointGroupList(groupName: "qa-grp-s13003"),
            expect: "both disabled",
            check: ["ok", """#["qa-grp-s13003"] == 2""", """["qa-grp-s13003"].all*.enabled == false"""]);

        await test.Call(
            new BreakpointGroupList(groupName: "qa-ctl-s13003"),
            expect: "still 1 point, still enabled: the control group is untouched",
            check: ["ok", """#["qa-ctl-s13003"] == 1""", """$text !~ "enabled":false"""]);

        await test.Call(
            new BreakpointGroupRemove("Qa-Grp-S13003"),
            expect: "matched 2: both test points removed through another casing",
            check: ["ok", "$ == 2"]);

        await test.Call(
            new BreakpointList(),
            expect: "no point at debugLine or debugLine2; the control point at hotLine is still there and enabled",
            check:
            [
                "ok",
                "$text !~ Program.cs:${fx.debugLine}:",
                "$text !~ Program.cs:${fx.debugLine2}:",
                "$text ~ Program.cs:${fx.hotLine}:",
                """$text !~ "enabled":false"""]);

        await test.Call(
            new BreakpointGroupRemove("qa-ctl-s13003"),
            expect: "matched 1: the control point removed",
            check: ["ok", "$ == 1"]);
    });
}
