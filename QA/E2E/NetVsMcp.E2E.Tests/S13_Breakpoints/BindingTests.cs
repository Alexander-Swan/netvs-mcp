using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S13_Breakpoints;

/// <summary>Whether Visual Studio could bind a breakpoint.</summary>
public sealed class BindingTests(RunFixture fixture) : QaSuite(fixture)
{
    private const string MarkerFile = "NoSymbols/Marker.cs";

    private const string Source = """
        using System;
        using System.Threading;
        internal static class Program
        {
            static void Main()
            {
                int initial = NoSymbolsMarker.Value;
                int value = initial + 1; // PAUSE
                while (value != int.MinValue) Thread.Sleep(25);
            }
            static void Disabled() { Console.WriteLine("disabled"); } // DISABLED
        }
        """;

    private const string MarkerSource = """
        public static class NoSymbolsMarker
        {
            public static int Value
            {
                get { return 73; } // NO_SYMBOLS
            }
        }
        """;

    [QaCase("S13-C001", "Breakpoints: design-time state does not claim enabled breakpoints are bound",
        Priority.P0, Fixture.Contracts,
        Tools = "breakpoint_diagnostics")]
    public Task DesignTimeStateDoesNotClaimEnabledBreakpointsAreBound() => Contract(async test =>
    {
        await SetPoints(test);
        var result = await test.Ok(new BreakpointDiagnostics(maxItems: 1));

        test.Check(
            result.Get("state").GetString("mode") == "dbgDesignMode"
                && result.Items("breakpoints")[0].GetString("bindingState") == "notDebugging"
                && result.Get("nextOffset") is not null,
            "Design-time binding or page boundaries were misreported.");
    });

    [QaCase("S13-C002", "Breakpoints: loaded source binds while disabled and missing-symbol roots remain distinct",
        Priority.P0, Fixture.Contracts,
        Tools = "breakpoint_diagnostics")]
    public Task LoadedSourceBindsWhileDisabledAndMissingSymbolRootsRemainDistinct() => Contract(async test =>
    {
        var (loaded, disabled, unbound) = await SetPoints(test);
        await Start(test);
        var rows = (await test.Ok(new BreakpointDiagnostics())).Items("breakpoints");

        object? Row(object? name) =>
            rows.Count(row => JsonValue.AreEqual(row.Get("name"), name)) == 1
                ? rows.Single(row => JsonValue.AreEqual(row.Get("name"), name))
                : null;

        test.Check(
            Row(loaded).GetString("bindingState") == "bound"
                && Row(loaded).GetInteger("totalBoundLocations") > 0
                && Row(loaded).Items("boundLocations").Count > 0,
            "The loaded source has no observed bound child location.");

        test.Check(
            Row(disabled).GetString("bindingState") == "disabled",
            "Disabled state was hidden by a binding claim.");

        test.Check(
            Row(unbound).GetString("bindingState") == "pending",
            "A missing-symbol breakpoint was falsely reported bound.");
    });

    [DependsOnLanguage]
    [QaCase("S13-C003", "Breakpoints: engine warning evidence is available without claiming current root correlation",
        Priority.P0, Fixture.Contracts,
        Tools = "breakpoint_diagnostics")]
    public Task EngineWarningEvidenceIsAvailableWithoutClaimingCurrentRootCorrelation() => Contract(async test =>
    {
        await SetPoints(test);
        await Start(test);
        var result = await test.Ok(new BreakpointDiagnostics());
        var notes = result.Items("errorNotifications");

        test.Check(
            result.IsTrue("errorObservationAvailable") && notes.Count > 0,
            "No live breakpoint error/warning notification was observed.");

        test.Check(
            notes.Any(note =>
                note.GetString("message") is { Length: > 0 }
                    && JsonValue.AreEqual(note.Get("generation"), result.Get("state").Get("generation"))),
            "Notification message or generation was lost.");

        test.Check(
            notes.Any(note => note.GetString("errorType") is "warning" or "error" && note.Get("rawFlags") is not null),
            "Engine flag combinations were not normalized with raw flags preserved.");

        test.Check(
            result.GetString("message")?.Contains("not correlated") == true,
            "Historical warnings were not distinguished from current root errors.");
    });

    [QaCase("S13-C004", "Breakpoints: running inspection preserves execution and caller breakpoints",
        Priority.P0, Fixture.Contracts,
        Tools = "breakpoint_diagnostics breakpoint_list debug_continue")]
    public Task RunningInspectionPreservesExecutionAndCallerBreakpoints() => Contract(async test =>
    {
        await SetPoints(test);
        await Start(test);
        var before = (await test.Ok(new BreakpointList())).Items().Count;

        await test.Ok(new DebugContinue(timeoutSeconds: 0));
        var result = await test.Ok(new BreakpointDiagnostics());
        var after = (await test.Ok(new BreakpointList())).Items().Count;

        test.Check(
            result.Get("state").GetString("mode") == "dbgRunMode" && before == after,
            "Binding inspection paused execution or mutated breakpoints.");
    });

    /// <summary>
    /// Builds the program and sets one point that binds, one that is disabled and one in an assembly without symbols.
    /// </summary>
    private static async Task<(object? Loaded, object? Disabled, object? Unbound)> SetPoints(ContractSteps test)
    {
        await test.Write(test.PathOf("Program.cs"), Source, save: true);
        await test.Write(test.PathOf(MarkerFile), MarkerSource, save: true);
        await test.Build("Binding fixture did not build.");

        Task<object?> Set(
            string file,
            string source,
            string marker) =>
            test.Ok(new BreakpointSet(test.PathOf(file), LineOf(source, marker), groupName: test.Group));

        var loaded = await Set("Program.cs", Source, "// PAUSE");
        var disabled = await Set("Program.cs", Source, "// DISABLED");
        await test.Ok(new BreakpointEnable(enabled: false, name: (string)disabled!));

        return (loaded, disabled, await Set(MarkerFile, MarkerSource, "// NO_SYMBOLS"));
    }

    private static async Task Start(ContractSteps test)
    {
        await test.Ok(new DebugStart());
        await test.WaitForBreak();
    }
}
