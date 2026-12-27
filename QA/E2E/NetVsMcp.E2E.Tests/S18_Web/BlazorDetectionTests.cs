using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S18_Web;

/// <summary>How the hosting model of a Blazor page is recognized.</summary>
public sealed class BlazorDetectionTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>
    /// The browser keeps a limited list of loaded files, and a page can empty it. The page itself still names its
    /// script, with a hash in the file name.
    /// </summary>
    [QaCase("S18-007", "Blazor WASM is recognized without the list of loaded files", Priority.P1, Fixture.Blazor,
        Tools = "web_blazor_inspect web_connect web_disconnect web_js_execute")]
    public Task WasmIsRecognizedWithoutTheListOfLoadedFiles() => Run(async test =>
    {
        await test.Browser.Open("${fx.wasmUrl}");

        await test.Call(
            new WebConnect("${fx.wasmUrl}", "${run.cdpEndpoint}"),
            expect: "connected to the page",
            check: ["ok", "value.metadata.url ~ ${fx.wasmUrl}"]);

        await test.Call(
            new WebJsExecute(PageScripts.WaitUntilInteractive()),
            expect: "'ready'",
            check: ["ok", "value.text == ready", "poll:5"]);

        await test.Call(
            new WebJsExecute("performance.clearResourceTimings(); 'cleared'"),
            expect: "'cleared'",
            check: ["ok", "value.text == cleared"]);

        await test.Call(
            new WebBlazorInspect(),
            expect: "detected=true; hostingModel=webassembly",
            check: ["ok", "value.text.detected == true", "value.text.hostingModel == webassembly"]);

        await test.Call(
            new WebDisconnect(),
            expect: "success",
            check: ["ok", "value.success == true"]);
    });
}
