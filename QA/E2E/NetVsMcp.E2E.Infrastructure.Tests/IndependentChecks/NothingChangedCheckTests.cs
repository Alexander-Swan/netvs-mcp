namespace NetVsMcp.E2E.Infrastructure.Tests.IndependentChecks;

/// <summary>A rejected call may not change anything after all.</summary>
public sealed class NothingChangedCheckTests : OfflineRun
{
    private static readonly string Rejection = Json.Write(
        new { error = "The parameter 'enabled' is required.", metadata = new { error_code = "invalid_request" } });

    protected override void Prepare() => Studio.Refuse("breakpoint_enable", Rejection);

    [Fact]
    public async Task AMalformedCallCaseNeedsAStructuredErrorAndAnUnchangedState()
    {
        Task<string?> Judge() =>
            RunCaseAsync(
                test =>
                    test.Call("breakpoint_enable", check: ["err:invalid_request", "$text =~ (enabled)"], route: false),
                typeof(NothingChangedCheck));

        Assert.Null(await Judge());

        Assert.DoesNotContain(
            "sessionId",
            Studio.Received.Last(request => request.Tool == "breakpoint_enable").Arguments.Keys);

        // The rejected call changed something after all: first in Visual Studio, then on disk.
        Studio.Answer("breakpoint_enable", _ =>
        {
            Studio.Answer("startup_project_get", "\"Other\"");

            return (false, Rejection);
        });

        Assert.Contains("changed startup_project_get", await Judge());

        Studio.Answer("breakpoint_enable", _ =>
        {
            File.AppendAllText(Run.Files.PathOf("QaConsole/Shapes.cs"), "//");

            return (false, Rejection);
        });

        Assert.Contains("changed QaConsole/Shapes.cs", await Judge());
        Studio.Answer("breakpoint_enable", "{}");
        Assert.Contains("expected an error, got success", await Judge());
    }
}
