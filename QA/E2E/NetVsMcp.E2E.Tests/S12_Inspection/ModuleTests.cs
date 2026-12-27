using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S12_Inspection;

/// <summary>Loaded modules and their symbols.</summary>
public sealed class ModuleTests(RunFixture fixture) : InspectionSuite(fixture)
{
    /// <summary>Symbol state is accurate.</summary>
    [QaCase("S12-007", "Modules", Priority.P1, Fixture.Console,
        Tools = "breakpoint_set debug_start debug_stop debug_wait_for_break module_list startup_project_set")]
    public Task Modules() => Run(async test =>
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
            new ModuleList(includeSymbolLoadInformation: true, maxItems: 20),
            expect: "fixture module with symbols loaded",
            check:
            [
                "ok",
                "#processes.[0].modules >= 1",
                "#processes.[0].modules <= 20",
                "$text ~ symbolLoadInformation"
            ]);

        await test.Call(
            new ModuleList(name: "${fx.consoleProject}"),
            expect: "single module",
            check:
            [
                "ok",
                "#processes.[0].modules == 1",
                "processes.[0].modules.[0].path ~ QaConsole.dll",
                "processes.[0].modules.[0].symbols ~ .pdb"
            ]);

        await test.Call(
            new DebugStop(),
            expect: "design mode",
            check: ["ok", "..mode == dbgDesignMode"]);
    });
}
