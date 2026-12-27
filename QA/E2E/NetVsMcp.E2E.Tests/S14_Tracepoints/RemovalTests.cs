using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S14_Tracepoints;

/// <summary>Removing tracepoints.</summary>
public sealed class RemovalTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section G row G01.</summary>
    /// <remarks>
    /// Verified by: Independent breakpoint snapshots before/after rejection, removal or the deliberately uncertain
    /// request; no debuggee is run.
    /// </remarks>
    [DependsOnLanguage]
    [QaCase("S14-G01", "Removal selectors", Priority.P0, Fixture.Tracepoints,
        Tools = "breakpoint_group_list tracepoint_remove tracepoint_set", VerifiedBy = typeof(PointsUnchangedCheck))]
    public Task RemovalSelectors() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "a", groupName: "${case.group}"),
            check: ["ok", @"$ =~ ${run.line} \d+"],
            capture: ["tpName", "tpName=$"]);

        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine2}", "b", groupName: "${case.group}"),
            expect: "point created",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new TracepointRemove("${tpName}"),
            expect: "only the first removed",
            check: ["ok", "matched == 1", "removed == 1"]);

        await test.Call(
            new BreakpointGroupList(groupName: "${case.group}"),
            expect: "1 point left",
            check: ["ok", """#["${case.group}"] == 1"""]);

        await test.Call(
            new TracepointRemove(groupName: "${case.group}"),
            expect: "the rest removed",
            check: ["ok", "removed == 1"]);

        await test.Call(
            new TracepointRemove(),
            expect: "rejected: needs name or groupName",
            check: ["err:invalid_request"]);
    });

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section G row G07.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-G07", "R03: case-insensitive group dump", Priority.P0, Fixture.Tracepoints,
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_remove tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task R03CaseInsensitiveGroupDump() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "p{i}", groupName: "${case.group}-Pricing"),
            expect: "point created",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine2}", "o{i}", groupName: "${case.group}-other"),
            expect: "point created",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Gate.Create();

        await test.Call(
            new StartupProjectSet("${fx.tpProject}"),
            expect: "startup project set",
            check: ["ok", "#..projects >= 1"]);

        await test.Call(
            new DebugStart(),
            expect: "outcome running",
            check: ["ok", "..outcome =~ ^(running|stopped)$"],
            capture: ["generation"]);

        await test.Gate.WaitReady();
        await test.Gate.Run("run 5");

        await test.Call(
            new TracepointRemove(groupName: "${case.group}-Pricing"),
            expect: "the Pricing point removed; its 5 records stay retained",
            check: ["ok", "removed == 1", "dumpedRecords == 0"]);

        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "P{i}", groupName: "${case.group}-PRICING"),
            expect: "the same location recreated in group spelled PRICING (same generated name)",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Gate.Run("run 5");

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "${case.group}-pRiCiNg"),
            expect: "10 records: p0..p4 then P0..P4",
            check: ["ok", "#records == 10"]);

        await test.Call(
            new TracepointRemove(groupName: "${case.group}-PRICING", filePath: "${run.root}/g07.jsonl"),
            expect: "dumpedRecords 10 with the live point's exact spelling (the defect dumped 5)",
            check: ["ok", "dumpedRecords == 10"]);

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "${case.group}-other"),
            expect: "the other group's 10 records (o0..o4 twice) remain",
            check: ["ok", "#records == 10", @"records.all*.message =~ ^o\d$"]);

        await test.Step(
            "compare: g07.jsonl has 10 lines, p0..p4 (groupName as first spelled) then P0..P4, and no o records; the "
                + "i values match the visits of the independent record's two batches",
            () => test.Traces.FileHas("g07.jsonl", ("p{i}", 0), ("P{i}", 1)));

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);

        await test.Call(
            new TracepointRemove(groupName: "${case.group}-other"),
            expect: "removed",
            check: ["ok", "removed == 1"]);
    });

    /// <summary>Dump holds the history of both group spellings of the same point and excludes other groups.</summary>
    /// <remarks>Verified by: JSONL lines against the independent record batches.</remarks>
    [QaCase("REG-003", "Case-insensitive group dump", Priority.P0, Fixture.Tracepoints,
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_remove tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck), Suite = "S14")]
    public Task CaseInsensitiveGroupDump() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "p{i}", groupName: "reg003-Pricing"),
            expect: "point created",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine2}", "o{i}", groupName: "reg003-other"),
            expect: "point created",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Gate.Create();

        await test.Call(
            new StartupProjectSet("${fx.tpProject}"),
            expect: "startup project set",
            check: ["ok", "#..projects >= 1"]);

        await test.Call(
            new DebugStart(),
            expect: "outcome running",
            check: ["ok", "..outcome =~ ^(running|stopped)$"],
            capture: ["generation"]);

        await test.Gate.WaitReady();
        await test.Gate.Run("run 5");

        await test.Call(
            new TracepointRemove(groupName: "reg003-Pricing"),
            expect: "the Pricing point removed; its 5 records stay retained",
            check: ["ok", "removed == 1", "dumpedRecords == 0"]);

        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "P{i}", groupName: "reg003-PRICING"),
            expect: "the same location recreated in group spelled PRICING (same generated name)",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Gate.Run("run 5");

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "reg003-pRiCiNg"),
            expect: "10 records: p0..p4 then P0..P4",
            check: ["ok", "#records == 10"]);

        await test.Call(
            new TracepointRemove(groupName: "reg003-PRICING", filePath: "${run.root}/reg003.jsonl"),
            expect: "dumpedRecords 10 with the live point's exact spelling (the defect dumped 5)",
            check: ["ok", "dumpedRecords == 10"]);

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "reg003-other"),
            expect: "the other group's 10 records (o0..o4 twice) remain",
            check: ["ok", "#records == 10", @"records.all*.message =~ ^o\d$"]);

        await test.Step(
            "compare: reg003.jsonl has 10 lines, p0..p4 (groupName as first spelled) then P0..P4, and no o records; "
                + "the i values match the visits of the independent record's two batches",
            () => test.Traces.FileHas("reg003.jsonl", ("p{i}", 0), ("P{i}", 1)));

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);

        await test.Call(
            new TracepointRemove(groupName: "reg003-other"),
            expect: "removed",
            check: ["ok", "removed == 1"]);
    });

    /// <summary>
    /// Only the removed group's records are in the dump, though both groups share the generated name.
    /// </summary>
    /// <remarks>Verified by: JSONL lines against the independent record batches.</remarks>
    [QaCase("REG-026", "Dump exports only the removed group", Priority.P0, Fixture.Tracepoints,
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_remove tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck), Suite = "S14")]
    public Task DumpExportsOnlyTheRemovedGroup() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "a{i}", groupName: "reg026-a"),
            expect: "point created",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Gate.Create();

        await test.Call(
            new StartupProjectSet("${fx.tpProject}"),
            expect: "startup project set",
            check: ["ok", "#..projects >= 1"]);

        await test.Call(
            new DebugStart(),
            expect: "outcome running",
            check: ["ok", "..outcome =~ ^(running|stopped)$"],
            capture: ["generation"]);

        await test.Gate.WaitReady();
        await test.Gate.Run("run 5");

        await test.Call(
            new TracepointRemove(groupName: "reg026-a"),
            expect: "removed; its 5 records stay retained",
            check: ["ok", "removed == 1", "dumpedRecords == 0"]);

        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "b{i}", groupName: "reg026-b"),
            expect: "the same location in another group: the same VS-generated name",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Gate.Run("run 5");

        await test.Call(
            new TracepointRemove(groupName: "reg026-b", filePath: "${run.root}/reg026.jsonl"),
            expect: "dumpedRecords 5: only group b",
            check: ["ok", "dumpedRecords == 5"]);

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "reg026-a"),
            expect: "group a's 5 records are still retained",
            check: ["ok", "#records == 5", @"records.all*.message =~ ^a\d$"]);

        await test.Step(
            "compare with the independent record: reg026.jsonl has exactly b0..b4, no a records",
            () => test.Traces.FileHas("reg026.jsonl", ("b{i}", 1)));

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });
}
