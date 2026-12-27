using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S07_Builds;

/// <summary>Errors, warnings and binding failures. In the contract solution.</summary>
public sealed class BuildDiagnosticsContractTests(RunFixture fixture) : QaSuite(fixture)
{
    [QaCase("S07-C003", "Automation: compiler diagnostics page exact unsaved versions", Priority.P0, Fixture.Contracts,
        Tools = "document_diagnostics document_write")]
    public Task CompilerDiagnosticsPageExactUnsavedVersions() => Contract(async test =>
    {
        await test.Write(Scratch, "#error first\n#error second\nclass Example {}");

        var first = await test.WaitFor(
            "Roslyn compiler diagnostics for live version",
            () => test.Ok(new DocumentDiagnostics(Scratch, maxItems: 1)));

        var version = first.Get("textVersion");

        test.Check(
            version is not null && first.Items("errors").Count == 1 && first.GetInteger("nextOffset") == 1,
            "Compiler diagnostic version or paging is incorrect.");

        var guarded = new { expectedTextVersion = version };
        var second = await test.Ok(new DocumentDiagnostics(Scratch, offset: 1, maxItems: 1).With(guarded));

        test.Check(
            JsonValue.AreEqual(second.Get("textVersion"), version)
                && second.Items("errors").Count == 1
                && second.Get("nextOffset") is null,
            "Diagnostic pages changed source version or page boundaries.");

        await test.Write(Scratch, "class Example {} // changed");

        var stale = await test.WaitFor(
            "stale diagnostic version rejection",
            async () =>
            {
                var reply = await test.Try(new DocumentDiagnostics(Scratch, maxItems: 1).With(guarded));

                return reply is { Succeeded: false, ErrorCode: "stale_document" } ? reply : null;
            });

        test.Check(
            !JsonValue.AreEqual(stale.Json.Get("metadata").Get("textVersion"), version),
            "Stale-version rejection did not identify the changed text.");
    });

    [QaCase("S07-C004", "Current contracts: build-owned diagnostics", Priority.P0, Fixture.Contracts,
        Tools = "build_and_get_errors")]
    public Task BuildOwnedDiagnostics() => Contract(async test =>
    {
        await test.Reset("#error CurrentBuildDiagnostic\r\nclass Example {}");
        var build = await test.Ok(new BuildAndGetErrors());
        test.Check(build.Get("build").GetString("outcome") == "failed", "Controlled invalid build did not fail.");

        test.Check(
            Mentions(build, "CurrentBuildDiagnostic") > 0,
            $"Build diagnostics missing: {build.Get("diagnosticsUnavailable")}");

        await test.Reset("#error NextBuildDiagnostic\r\nclass Example {}");
        var next = await test.Ok(new BuildAndGetErrors());

        test.Check(
            next.Get("build").GetString("outcome") == "failed" && Mentions(next, "NextBuildDiagnostic") == 1,
            $"Second build diagnostics missing: {next.Get("diagnosticsUnavailable")}");

        test.Check(
            Mentions(next, "CurrentBuildDiagnostic") == 0,
            "Second build included a diagnostic from the first build.");
    });

    [QaCase("S07-C005", "Documents: diagnostics filter the document before limiting results",
        Priority.P0, Fixture.Contracts,
        Tools = "build_and_get_errors build_solution diagnostics_for_document document_close document_save "
            + "document_write")]
    public Task DiagnosticsFilterTheDocumentBeforeLimitingResults() => Contract(async test =>
    {
        await test.Reset();
        var (other, target) = (test.PathOf("OtherErrors.cs"), test.PathOf("TargetErrors.cs"));
        await File.WriteAllLinesAsync(other, Enumerable.Range(1, 160).Select(i => $"#error unrelated-{i}"));

        await File.WriteAllTextAsync(
            target,
            "#warning target-warning\r\n#error target-first\r\n#error target-second\r\n");

        await test.Ok(new BuildSolution(waitForBuildToFinish: true));

        var found = await test.WaitFor("target build diagnostics", async () =>
        {
            var diagnostics = await test.Ok(new DiagnosticsForDocument(target, includeWarnings: false, maxItems: 1));

            return diagnostics.Items("errors") is [var error] ? error : null;
        });

        test.Check(
            found.GetString("position")!.StartsWith("TargetErrors.cs:")
                && found.GetString("description")!.Contains("target-"),
            "Limited result contains another document or a warning.");

        var relative =
            await test.Ok(new DiagnosticsForDocument("TargetErrors.cs", includeWarnings: false, maxItems: 1));

        test.Check(
            relative.Items("errors") is [var only] && only.GetString("position")!.StartsWith("TargetErrors.cs:"),
            "Relative document path was not resolved.");

        // The files stay in the project, so errors that outlive the repair of both show up here.
        foreach (var path in new[] { other, target })
        {
            await test.SaveAndClose(path, "// Diagnostic fixture completed.");
        }

        await test.WaitFor(
            "SDK project reevaluation after repairing the diagnostic fixtures",
            async () =>
                await test.Ok(new BuildAndGetErrors()) is var build
                    && build.Get("build").GetInteger("lastBuildInfo") == 0
                    ? build
                    : null,
            seconds: 45);
    });

    private static int Mentions(
        object? build,
        string text) => build.Items("errors").Count(error => error.GetString("description")?.Contains(text) == true);
}
