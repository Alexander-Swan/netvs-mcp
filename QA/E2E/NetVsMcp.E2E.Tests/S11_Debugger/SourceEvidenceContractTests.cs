using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S11_Debugger;

/// <summary>Does the running code match the source?</summary>
public sealed class SourceEvidenceContractTests(RunFixture fixture) : QaSuite(fixture)
{
    private const string Source = """
        using System;
        using System.Threading;
        internal static class Program
        {
            static void Main()
            {
                int value = Environment.TickCount; // PAUSE
                while (value != int.MinValue) Thread.Sleep(25);
            }
        }
        """;

    private const string Edited = Source + "\r\n// unsaved source evidence";

    [QaCase("S11-C009", "Source: active instruction checksums match exact disk and editor bytes",
        Priority.P0, Fixture.Contracts,
        Tools = "debug_source_evidence")]
    public Task ActiveInstructionChecksumsMatchExactDiskAndEditorBytes() => Contract(async test =>
    {
        var (evidence, _) = await Start(test);
        var result = await test.Ok(evidence);

        test.Check(result.GetString("location")?.StartsWith($"Program.cs:{LineOf(Source, "// PAUSE")}:") == true
            && result.Items("expectedChecksums").Count > 0, "No engine-supplied source checksum was captured at the "
                + "expected location.");

        test.Check(
            Disk(result) == "match" && Editor(result) == "match",
            "Baseline source did not match the loaded symbols.");
    });

    [QaCase("S11-C010", "Source: unsaved editor mismatch remains distinct from matching disk",
        Priority.P0, Fixture.Contracts,
        Tools = "debug_source_evidence document_write")]
    public Task UnsavedEditorMismatchRemainsDistinctFromMatchingDisk() => Contract(async test =>
    {
        var (evidence, _) = await Start(test);
        await test.Write(test.PathOf("Program.cs"), Edited);
        var result = await test.Ok(evidence);

        test.Check(
            Disk(result) == "match"
                && Editor(result) == "mismatch"
                && result.Get("editor").Get("textVersion") is not null,
            "Unsaved source was hidden by disk-only or filename evidence.");
    });

    [QaCase("S11-C011", "Source: saved edits mismatch the original loaded symbols without resuming",
        Priority.P0, Fixture.Contracts,
        Tools = "debug_source_evidence debug_status document_save")]
    public Task SavedEditsMismatchTheOriginalLoadedSymbolsWithoutResuming() => Contract(async test =>
    {
        var (evidence, stopId) = await Start(test);
        await test.Write(test.PathOf("Program.cs"), Edited);
        await test.Ok(new DocumentSave(test.PathOf("Program.cs")));
        var result = await test.Ok(evidence);

        test.Check(
            Disk(result) == "mismatch"
                && Editor(result) == "mismatch"
                && (await test.Ok(new DebugStatus())).GetString("stopId") == stopId,
            "Saved source mismatch was not exposed against the unchanged pause.");
    });

    [QaCase("S11-C012", "Source: resumed execution rejects the previous pause without replay",
        Priority.P0, Fixture.Contracts,
        Tools = "debug_continue debug_source_evidence document_write")]
    public Task ResumedExecutionRejectsThePreviousPauseWithoutReplay() => Contract(async test =>
    {
        var (evidence, _) = await Start(test);
        await test.Ok(new DebugContinue(timeoutSeconds: 0));
        var rejected = await test.Try(evidence);

        test.Check(
            !rejected.Succeeded && rejected.ErrorCode == "stale_debugger_context",
            "Stale source inspection was accepted or silently rebound.");
    });

    private static string? Disk(object? evidence) => evidence.Get("disk").GetString("status");

    private static string? Editor(object? evidence) => evidence.Get("editor").GetString("status");

    /// <summary>Pauses the program and returns the arguments that ask about exactly this pause.</summary>
    private static async Task<(DebugSourceEvidence Evidence, string StopId)> Start(ContractSteps test)
    {
        var documentPath = test.PathOf("Program.cs");
        await test.Write(documentPath, Source, save: true);
        await test.Build("Source evidence fixture did not build.");
        await test.Ok(new BreakpointSet(documentPath, LineOf(Source, "// PAUSE"), groupName: test.Group));
        await test.Ok(new DebugStart());
        var pause = await test.WaitForBreak();
        var processes = (await test.Ok(new ProcessListDebugged())).Items();

        test.Check(
            pause.GetString("mode") == "dbgBreakMode" && processes.Count == 1,
            "Expected a single paused source evidence process.");

        var evidence = new DebugSourceEvidence(
            pause.RequiredText("stopId"),
            pause.RequiredNumber("generation"),
            processes[0].RequiredNumber("id"),
            includeChecksums: true);

        return (evidence, pause.GetString("stopId")!);
    }
}
