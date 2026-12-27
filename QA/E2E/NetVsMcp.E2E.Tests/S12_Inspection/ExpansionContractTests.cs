using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S12_Inspection;

/// <summary>Members and elements of a value. In the contract solution.</summary>
public sealed class ExpansionContractTests(RunFixture fixture) : InspectionSuite(fixture)
{
    [QaCase("S12-C006", "Debugger: bounded expansion uses pause guard and child paging", Priority.P0, Fixture.Contracts,
        Tools = "debug_expand debug_status")]
    public Task BoundedExpansionUsesPauseGuardAndChildPaging() => Contract(async test =>
    {
        var program = await Pause(test);

        DebugExpand PageAt(string stopId) =>
            new(
                "expansionItems",
                stopId,
                program.State.RequiredNumber("generation"),
                childOffset: 1,
                maxChildren: 1,
                stackFrame: program.Caller,
                includeContext: true);

        var result = await test.Ok(PageAt(program.State.RequiredText("stopId")));
        var page = new ExpandedValue(result);

        test.Check(
            result.Find("allowFunctionEvaluation") is false && page.Members.Single().Name == "[1]",
            "Expansion policy or child bound was not preserved.");

        test.Check(page.NextOffset == 2, "Expansion paging cursor is incorrect.");

        test.Check(
            (result.Get("context") ?? result.Find("$context") ?? result.Get("$expansion").Get("context"))
                .GetInteger("frameIndex") == program.Caller
                && result.Find("stopId") is var stopId
                && (stopId is null || Same(stopId, program.State.Get("stopId"))),
            "Expansion lost its caller/pause identity.");

        await test.Refused(
            PageAt("stale-live-stop"),
            "stale_debugger_context",
            "Stale expansion context was accepted.");
    });
}
