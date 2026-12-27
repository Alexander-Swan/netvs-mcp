using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S07_Builds;

/// <summary>Errors, warnings and binding failures.</summary>
public sealed class BuildDiagnosticsTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>All diagnostic tools agree on code, file and line.</summary>
    /// <remarks>Verified by: dotnet build output.</remarks>
    [QaCase("S07-005", "Errors and warnings from an intentional diagnostic", Priority.P0, Fixture.Console,
        Tools = "build_and_get_errors diagnostics_for_document document_diagnostics document_write errors_list",
        VerifiedBy = typeof(CompilerAgreesCheck))]
    public Task ErrorsAndWarningsFromAnIntentionalDiagnostic() => Run(async test =>
    {
        await test.Call(
            new DocumentWrite("${fx.diagFile}", """class D { void M() { int x = "s"; } }""", saveAfterWrite: true),
            check: ["ok"]);

        await test.Call(
            new BuildAndGetErrors(includeWarnings: true, maxItems: 50),
            expect: "CS0029 at the exact line",
            check:
            [
                "ok",
                "build.outcome == failed",
                """errors has {"position":"${fx.diagFile}:1:30"}""",
                "errors.[0].description ~ CS0029"
            ]);

        await test.Call(
            new ErrorsList(includeWarnings: true),
            expect: "same diagnostic",
            check: ["ok", "errors ~ Cannot implicitly convert type 'string' to 'int'", "errors ~ ${fx.diagFile}:1:30"]);

        await test.Call(
            new DiagnosticsForDocument("${fx.diagFile}"),
            expect: "same diagnostic",
            check:
            [
                "ok",
                "documentPath == ${fx.diagFile}",
                "errors ~ Cannot implicitly convert type 'string' to 'int'",
                "errors ~ :1:30"
            ]);

        await test.Call(
            new DocumentDiagnostics("${fx.diagFile}", includeWarnings: true),
            expect: "same diagnostic with text version",
            check:
            [
                "ok",
                "textVersion =~ ^sha256-utf16:",
                """errors has {"id":"CS0029","start":"1:30","end":"1:33"}"""
            ]);
    });

    /// <summary>The intentional binding error is reported with its path while the app is debugged.</summary>
    /// <remarks>Verified by: QaWpf source: exactly one broken binding, Binding("DoesNotExist").</remarks>
    [QaCase("S07-008", "Binding diagnostics for a WPF target", Priority.P1, Fixture.Wpf,
        Tools = "debug_start debug_stop diagnostics_binding_errors startup_project_set",
        VerifiedBy = typeof(BrokenBindingCheck))]
    public Task BindingDiagnosticsForAWPFTarget() => Run(async test =>
    {
        await test.Call(
            new StartupProjectSet("QaWpf"),
            expect: "startup project set",
            check: ["ok", "#..projects >= 1"]);

        await test.Call(
            new DebugStart(),
            expect: "running: QaWpf under the debugger (binding failures are traced to VS's Debug output only then)",
            check: ["ok", "..outcome == running"]);

        await test.Step(
            "wait for a new `ready` record in QaWpf/oracle-wpf-<pid>.jsonl (the window and its bindings are created)",
            () => test.Records.NewProcessIsReady("QaWpf", "oracle-wpf-*.jsonl"),
            check: []);

        await test.Call(
            new DiagnosticsBindingErrors("${fx.wpfProcess}", timeoutMilliseconds: 5000),
            expect: "a binding diagnostic for path `DoesNotExist` (the fixture's one deliberately broken binding, a "
                + "TextBlock.Text binding); no other binding error",
            check:
            [
                "ok",
                "text ~ BindingExpression path error: 'DoesNotExist'",
                "text ~ target element is 'TextBlock'",
                "text ~ target property is 'Text'",
                @"text =~ (?s)^(?!.*Data Error: \d+.*Data Error: \d+)"]);

        await test.Call(
            new DebugStop(),
            expect: "design mode; QaWpf ends",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>VB diagnostics are reported like C#, with code, file and position.</summary>
    /// <remarks>Verified by: dotnet build of the same text.</remarks>
    [QaCase("S07-009", "VB build diagnostics", Priority.P1, Fixture.VisualBasic,
        Tools = "build_and_get_errors document_write", VerifiedBy = typeof(CompilerAgreesCheck))]
    public Task VBBuildDiagnostics() => Run(async test =>
    {
        await test.Call(
            new DocumentWrite(
                "${fx.vbDiagFile}",
                "' Scratch file: S07-009 writes a VB compile error (BC30311) here and restores this content "
                    + "afterwards.\nFriend Module VbDiag\n    Sub Bad()\n        Dim value As Integer = New "
                    + "System.Text.StringBuilder() ' QA:BC30311\n    End Sub\nEnd Module\n",
                saveAfterWrite: true),
            expect: "written (the scratch file now has a known conversion error on line 4)",
            check: ["ok"]);

        await test.Call(
            new BuildAndGetErrors(),
            expect: """build failed; exactly one error: BC30311 "Value of type 'StringBuilder' cannot be converted """
                + """to 'Integer'" in ${fx.vbDiagFile} at line 4, column 32 (verified offline with dotnet build)""",
            check:
            [
                "ok",
                "build.outcome == failed",
                "#errors == 1",
                "errors.[0].description ~ BC30311",
                "errors.[0].description ~ Value of type 'StringBuilder' cannot be converted to 'Integer'",
                "errors.[0].position == ${fx.vbDiagFile}:4:32"]);

        await test.Call(
            new DocumentWrite(
                "${fx.vbDiagFile}",
                "' Scratch file: S07-009 writes a VB compile error (BC30311) here and restores this content "
                    + "afterwards.\nFriend Module VbDiag\nEnd Module\n",
                saveAfterWrite: true),
            expect: "restored",
            check: ["ok"]);

        await test.Call(
            new BuildAndGetErrors(),
            expect: "build succeeded; no errors",
            check: ["ok", "build.outcome == completed", "errors !exists"]);
    });
}
