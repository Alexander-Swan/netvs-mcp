using NetVsMcp.Vsix.Capabilities.Build;

namespace NetVsMcp.Vsix.Tests.Build;

public sealed class BuildOutputCompletionTests
{
    private const string Earlier =
        "Build started at 10:30 AM...\r\n1>------ Build started: Project: App, Configuration: Debug Any CPU ------\r\n" +
        "1>App -> C:\\App\\bin\\Debug\\App.dll\r\n========== Build: 1 succeeded, 0 failed, 0 up-to-date, 0 skipped ==========\r\n";

    // Regression (review): unchanged output of an earlier build, summary included, is not this
    // build's output, however long it stays unchanged.
    [Fact]
    public void AnEarlierBuildsSummaryIsNotTheCurrentBuilds()
    {
        Assert.False(BuildOutputCompletion.HasSummary(BuildOutputCompletion.Added(Earlier, Earlier)));
        var running = Earlier + "Build started at 10:31 AM...\r\n1>------ Build started: Project: App ------\r\n";
        Assert.False(BuildOutputCompletion.HasSummary(BuildOutputCompletion.Added(Earlier, running)));
    }

    [Fact]
    public void ASummaryAppendedAfterTheBaselineCompletesTheBuild()
    {
        var finished = Earlier + "========== Build: 0 succeeded, 0 failed, 1 up-to-date, 0 skipped ==========\r\n";
        Assert.True(BuildOutputCompletion.HasSummary(BuildOutputCompletion.Added(Earlier, finished)));
    }

    [Fact]
    public void AClearedPaneCountsAsTheCurrentBuildsOutput()
    {
        const string cleared = "1>------ Build started ------\r\n========== Rebuild All: 1 succeeded, 0 failed, 0 skipped ==========\r\n";
        Assert.Equal(cleared, BuildOutputCompletion.Added(Earlier, cleared));
        Assert.True(BuildOutputCompletion.HasSummary(cleared));
        Assert.False(BuildOutputCompletion.HasSummary("1>------ Build started ------\r\n"));
    }

    // The summary's fences are not translated; its words are.
    [Theory]
    [InlineData("========== Сборка: успешно: 1, с ошибками: 0, без изменений: 0, пропущено: 0 ==========")]
    [InlineData("========== Erstellen: 1 erfolgreich, 0 fehlerhaft, 0 aktuell, 0 übersprungen ==========")]
    [InlineData("========== Build completed at 10:31 AM and took 02.345 seconds ==========")]
    public void SummariesInAnyDisplayLanguageAreRecognized(string summary) =>
        Assert.True(BuildOutputCompletion.HasSummary("1>done\n" + summary + "\n"));

    [Theory]
    [InlineData("1>========== not a summary ==========")]
    [InlineData("====================")]
    [InlineData("")]
    public void OtherLinesAreNotSummaries(string text) =>
        Assert.False(BuildOutputCompletion.HasSummary(text));

    [Fact]
    public void AMissingBaselineMeansEverythingIsNew() =>
        Assert.Equal(Earlier, BuildOutputCompletion.Added(null, Earlier));
}
