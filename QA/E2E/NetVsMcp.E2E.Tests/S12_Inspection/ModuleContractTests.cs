using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S12_Inspection;

/// <summary>Loaded modules and their symbols. In the contract solution.</summary>
public sealed class ModuleContractTests(RunFixture fixture) : InspectionSuite(fixture)
{
    [QaCase("S12-C009", "Debugger: module_list reports loaded symbols and process identity",
        Priority.P0, Fixture.Contracts,
        Tools = "debug_evaluate debug_get_threads module_list process_list_debugged")]
    public Task ModuleListReportsLoadedSymbolsAndProcessIdentity() => Contract(async test =>
    {
        var program = await Pause(test);

        test.Check(
            (await test.Ok(new ProcessListDebugged())).Items().Count(process =>
                process.GetInteger("id") == program.Module.ProcessId) == 1,
            "Module PID does not match the debugged process.");

        var module = FixtureModule(
            test,
            await test.Ok(
                new ModuleList(program.Module.ProcessId, "lIvEfIxTuRe.DlL", includeSymbolLoadInformation: true)));

        test.Check(
            module.Path == program.Module.Path && module.ProcessId == program.Module.ProcessId,
            "Standalone module identity differs from the breakpoint snapshot.");

        test.Check(!string.IsNullOrWhiteSpace(module.SymbolLoad), "Opt-in symbol-search diagnostics are missing.");
        test.Check(await Selection(test) == program.Selected, "Module listing changed the selected thread or frame.");
    });

    [QaCase("S12-C010", "Debugger: an assembly without a PDB reports no loaded symbols", Priority.P0, Fixture.Contracts,
        Tools = "debug_evaluate debug_get_threads module_list")]
    public Task AnAssemblyWithoutAPDBReportsNoLoadedSymbols() => Contract(async test =>
    {
        var program = await Pause(test);

        var listed = await test.Ok(
            new ModuleList(program.Module.ProcessId, "NoSymbolsFixture.dll", includeSymbolLoadInformation: true));

        test.Check(listed.Get("supported") is not false, "Controlled missing-symbol module could not be enumerated.");
        var modules = listed.Items("processes").FirstOrDefault().Items("modules");

        test.Check(
            modules is [var module] && module.GetString("path")!.EndsWith("NoSymbolsFixture.dll"),
            "No-symbols fixture was not loaded.");

        test.Check(
            modules[0].GetString("symbols") is "notLoaded" or "unavailable",
            "Assembly without a PDB incorrectly reports loaded symbols.");

        test.Check(
            string.IsNullOrWhiteSpace(modules[0].GetString("symbolFile")),
            "Assembly without symbols reported a symbol file.");

        test.Check(await Selection(test) == program.Selected, "Missing-symbol inspection changed selection.");
    });

    /// <summary>
    /// Variants: Debugger: debug_snapshot returns filtered modules and symbol diagnostics, Debugger:
    /// debug_wait_for_break returns filtered modules and symbol diagnostics.
    /// </summary>
    [QaCase("S12-C011", "Debugger: $tool returns filtered modules and symbol diagnostics",
        Priority.P0, Fixture.Contracts,
        Tools = "debug_evaluate debug_get_threads")]
    public Task ToolReturnsFilteredModulesAndSymbolDiagnostics() => Contract(async test =>
    {
        var program = await Pause(test);

        foreach (var tool in Snapshots)
        {
            var snapshot = await test.Ok(tool, new
            {
                include = new[] { "callStack", "modules" },
                moduleOptions = new
                {
                    processId = program.Module.ProcessId,
                    name = Path.GetFileName(program.Module.Path),
                    includeSymbolLoadInformation = true
                },
                stackFrame = program.Leaf,
            });

            var module = FixtureModule(test, snapshot.Get("modules"));

            test.Check(
                module.Path == program.Module.Path && module.ProcessId == program.Module.ProcessId,
                "Snapshot returned a different module instance.");

            test.Check(!string.IsNullOrWhiteSpace(module.SymbolLoad), "Snapshot omitted requested symbol diagnostics.");

            test.Check(
                snapshot.Get("callStack") is not null && snapshot.Get("unrecognizedInclude") is null,
                "Modules displaced call-stack inspection or were unrecognized.");

            test.Check(await Selection(test) == program.Selected, "Module snapshot changed the selected frame.");
        }
    });

    /// <summary>
    /// Variants: Debugger: debug_snapshot leaves modules opt-in, Debugger: debug_wait_for_break leaves modules opt-in.
    /// </summary>
    [QaCase("S12-C012", "Debugger: $tool leaves modules opt-in", Priority.P0, Fixture.Contracts,
        Tools = "debug_evaluate debug_get_threads")]
    public Task ToolLeavesModulesOptIn() => Contract(async test =>
    {
        var program = await Pause(test);

        foreach (var tool in Snapshots)
        {
            foreach (var include in new object[] { new { include = Array.Empty<string>() }, new { } })
            {
                test.Check(
                    (await test.Ok(tool, include)).Get("modules") is null,
                    "Snapshot fetched modules without including them.");
            }

            test.Check(await Selection(test) == program.Selected, "Default snapshot changed selection.");
        }
    });

    /// <summary>
    /// Variants: Debugger: module_list distinguishes an unmatched module from missing symbols, Debugger: debug_snapshot
    /// distinguishes an unmatched module from missing symbols, Debugger: debug_wait_for_break distinguishes an
    /// unmatched module from missing symbols.
    /// </summary>
    [QaCase("S12-C013", "Debugger: $tool distinguishes an unmatched module from missing symbols",
        Priority.P0, Fixture.Contracts,
        Tools = "module_list")]
    public Task ToolDistinguishesAnUnmatchedModuleFromMissingSymbols() => Contract(async test =>
    {
        var program = await Pause(test);

        foreach (var tool in ModuleTools)
        {
            var result = await test.Ok(
                tool,
                ModuleQuery(
                    tool,
                    new
                    {
                        processId = program.Module.ProcessId,
                        name = "__missing_module_" + Guid.NewGuid().ToString("N")
                    }));

            if (tool != "module_list")
            {
                result = result.Get("modules");
            }

            test.Check(
                result is not null && result.Get("supported") is not false && result.Items("processes").Count == 0,
                "Unmatched module should return an empty supported result.");
        }
    });

    /// <summary>
    /// Variants: Debugger: module_list rejects an invalid module PID, Debugger: debug_snapshot rejects an invalid
    /// module PID, Debugger: debug_wait_for_break rejects an invalid module PID.
    /// </summary>
    [QaCase("S12-C014", "Debugger: $tool rejects an invalid module PID", Priority.P0, Fixture.Contracts,
        Tools = "debug_evaluate debug_get_threads module_list")]
    public Task ToolRejectsAnInvalidModulePID() => Contract(async test =>
    {
        var program = await Pause(test);

        foreach (var tool in ModuleTools)
        {
            foreach (var processId in new[] { 0, -1 })
            {
                var rejected = await test.Try(tool, ModuleQuery(tool, new { processId }));

                test.Check(
                    !rejected.Succeeded && rejected.ErrorCode == "invalid_request",
                    "Invalid module PID was not rejected before dispatch.");
            }

            test.Check(await Selection(test) == program.Selected, "Invalid module query changed selection.");
        }
    });

    /// <summary>
    /// Variants: Debugger: module_list rejects a process outside the session, Debugger: debug_snapshot rejects a
    /// process outside the session, Debugger: debug_wait_for_break rejects a process outside the session.
    /// </summary>
    [QaCase("S12-C015", "Debugger: $tool rejects a process outside the session", Priority.P0, Fixture.Contracts,
        Tools = "debug_evaluate debug_get_threads module_list")]
    public Task ToolRejectsAProcessOutsideTheSession() => Contract(async test =>
    {
        var program = await Pause(test);

        foreach (var tool in ModuleTools)
        {
            var query = ModuleQuery(tool, new { processId = int.MaxValue, name = "LiveFixture.dll" });

            await test.Refused(
                tool,
                query,
                "The requested process is not available",
                "Module query silently fell back from an unavailable process.");

            test.Check(await Selection(test) == program.Selected, "Unavailable-process query changed selection.");
        }
    });

    private static object ModuleQuery(
        string tool,
        object options) =>
        tool == "module_list" ? options : new { include = new[] { "modules" }, moduleOptions = options };
}
