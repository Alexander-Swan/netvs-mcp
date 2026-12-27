using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S13_Breakpoints;

/// <summary>Setting, finding, disabling and removing breakpoints. In the solution with a Unicode path.</summary>
public sealed class BreakpointPathTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>Name ambiguity never acts on several points.</summary>
    [DependsOnLanguage]
    [QaCase("S13-004", "Ambiguous name is rejected", Priority.P0, Fixture.Paths,
        Tools = "breakpoint_enable breakpoint_group_remove breakpoint_list breakpoint_remove breakpoint_set")]
    public Task AmbiguousNameIsRejected() => Run(async test =>
    {
        await test.Call(
            new BreakpointSet("${fx.sharedA}", "${fx.sharedLine}", groupName: "${case.group}"),
            expect: "bound; save its VS-generated name as ${sharedName}",
            check: ["ok", @"$ =~ ${run.line} \d+"],
            capture: ["sharedName", "sharedName=$"]);

        await test.Call(
            new BreakpointSet("${fx.sharedB}", "${fx.sharedLine}", groupName: "${case.group}"),
            expect: "bound in the other Shared.cs; its VS-generated name equals ${sharedName} (same file name, line "
                + "and column)",
            check: ["ok", "$ == ${sharedName}"]);

        await test.Call(
            new BreakpointRemove("${sharedName}"),
            expect: "rejected: the name matches two breakpoints",
            check: ["err:invalid_request", "$text ~ ${sharedName}"]);

        await test.Call(
            new BreakpointEnable(enabled: false, "${sharedName}"),
            expect: "rejected, nothing changed",
            check: ["err:invalid_request"]);

        await test.Call(
            new BreakpointList(),
            expect: "both points still listed and enabled, one per Shared.cs",
            check: ["ok", "$text ~ ${fx.sharedA}", "$text ~ ${fx.sharedB}", """$text !~ "enabled":false"""]);

        await test.Call(
            new BreakpointGroupRemove("${case.group}"),
            expect: "both removed through the case's group",
            check: ["ok", "$ == 2"]);
    });

    /// <summary>Nothing changes on an ambiguous name.</summary>
    /// <remarks>Verified by: breakpoint_list.</remarks>
    [QaCase("REG-014", "Ambiguous breakpoint names are rejected", Priority.P0, Fixture.Paths,
        Tools = "breakpoint_group_remove breakpoint_list breakpoint_remove breakpoint_set",
        VerifiedBy = typeof(BothPointsKeptCheck), Suite = "S13")]
    public Task AmbiguousBreakpointNamesAreRejected() => Run(async test =>
    {
        await test.Call(
            new BreakpointSet("${fx.sharedA}", "${fx.sharedLine}", groupName: "${case.group}"),
            expect: "bound; save its VS-generated name as ${sharedName}",
            check: ["ok", @"$ =~ ${run.line} \d+"],
            capture: ["sharedName", "sharedName=$"]);

        await test.Call(
            new BreakpointSet("${fx.sharedB}", "${fx.sharedLine}", groupName: "${case.group}"),
            expect: "same generated name",
            check: ["ok", "$ == ${sharedName}"]);

        await test.Call(
            new BreakpointRemove("${sharedName}"),
            expect: "rejected",
            check: ["err:invalid_request"]);

        await test.Call(
            new BreakpointList(),
            expect: "both still listed",
            check: ["ok", "$text ~ ${fx.sharedA}", "$text ~ ${fx.sharedB}"]);

        await test.Call(
            new BreakpointGroupRemove("${case.group}"),
            expect: "both removed",
            check: ["ok", "$ == 2"]);
    });
}
