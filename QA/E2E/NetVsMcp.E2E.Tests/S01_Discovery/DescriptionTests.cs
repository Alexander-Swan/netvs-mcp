using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S01_Discovery;

/// <summary>Tool descriptions name what the tools return.</summary>
public sealed class DescriptionTests(RunFixture fixture) : QaSuite(fixture)
{
    [QaCase("S01-C002", "Tool list: descriptions name the fields of the reply", Priority.P2, Fixture.None,
        Tools = "netvs_doctor")]
    public Task DescriptionsNameTheReply() => Contract(async test =>
    {
        string Description(string tool) => test.Client.Inventory.Tools[tool].Description;

        var checks = (await test.Ok(new NetvsDoctor())).Items("checks");
        test.Check(checks.Any(check => check.Get("passed") is true), "The doctor returns successful checks.");
        test.Check(!Description("netvs_doctor").Contains("omitted"), "Its description does not call them omitted.");

        var binding = Description("diagnostics_binding_errors");

        test.Check(
            binding.Contains("metadata.matches") && !binding.Contains("grouped"),
            "diagnostics_binding_errors is described as text with metadata.matches.");

        var debug = Description("test_debug");

        test.Check(
            debug.Contains("processId") && debug.Contains("metadata.nextActions")
                && !debug.Contains("runId/outcome/backend"),
            "test_debug is described with outcome, processId and metadata.nextActions.");
    });
}
