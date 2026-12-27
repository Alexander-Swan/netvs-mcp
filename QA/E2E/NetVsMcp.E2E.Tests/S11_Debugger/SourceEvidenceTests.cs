using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S11_Debugger;

/// <summary>Does the running code match the source?</summary>
public sealed class SourceEvidenceTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>Checksum equals the on-disk source hash.</summary>
    /// <remarks>Verified by: Hash the file.</remarks>
    [QaCase("S11-007", "Source evidence", Priority.P0, Fixture.Console,
        Tools = "breakpoint_set debug_source_evidence debug_start debug_stop debug_wait_for_break startup_project_set",
        VerifiedBy = typeof(LoadedSourceCheck))]
    public Task SourceEvidence() => Run(async test =>
    {
        await test.Call(
            new StartupProjectSet("${fx.consoleProject}"),
            expect: "startup project set",
            check: ["ok", "#..projects >= 1"]);

        await test.Call(
            new BreakpointSet("${fx.program}", "${fx.debugLine}", groupName: "${case.group}"),
            expect: "bound",
            check: ["ok", @"$ =~ ${run.line} \d+"],
            capture: ["name"]);

        await test.Call(
            new DebugStart(),
            expect: "running",
            check: ["ok", "..outcome =~ ^(running|stopped)$"]);

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 60),
            expect: "stopped at debugLine in Main (i = 0)",
            check:
            [
                "ok",
                "..outcome == stopped",
                "..breakReason == breakpoint",
                "..stopId exists",
                "..frames.[0].location =~ ^${fx.program}:${fx.debugLine}:"
            ],
            capture: ["stopId", "generation", "processId"]);

        await test.Call(
            new DebugSourceEvidence("${stopId}", "${generation}", "${processId}", includeChecksums: true),
            expect: "file, line, checksum match",
            check:
            [
                "ok",
                "location =~ ^${fx.program}:${fx.debugLine}:",
                "checksumAlgorithm == SHA256",
                "disk.status == match",
                "#expectedChecksums >= 1"
            ]);

        await test.Call(
            new DebugStop(),
            expect: "design mode",
            check: ["ok", "..mode == dbgDesignMode"]);
    });
}
