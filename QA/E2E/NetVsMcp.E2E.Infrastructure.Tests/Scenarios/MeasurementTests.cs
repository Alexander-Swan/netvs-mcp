namespace NetVsMcp.E2E.Infrastructure.Tests.Scenarios;

/// <summary>The parts of the measurements that need no Visual Studio, run for real.</summary>
public sealed class MeasurementTests : OfflineRun
{
    private ContractSteps Steps() => new(new TestCase("S99-001", "FX-FULL", Run));

    [Fact]
    public async Task AnalyticsDriverStoresEveryCall()
    {
        var driver = await UnitTests.BuildAsync(Run, "QA/harness/drivers/NetVsMcp.Analytics.Qa");
        var output = Run.Evidence.PathOf("analytics");

        var result =
            await ProcessRunner.RunAsync(Path.Combine(driver, "NetVsMcp.Analytics.Qa.exe"), [output, "delete", "500"]);

        Assert.True(result.ExitCode == 0, result.Output);
        var database = Path.Combine(output, "analytics.db");
        Assert.Equal(501, AnalyticsDatabase.CountCalls(database));
        Assert.Equal(501, AnalyticsDatabase.CountCalls(database, "document_read"));
        Assert.Equal(0, AnalyticsDatabase.CountCalls(database, "vs_ping"));
        Assert.Equal("ok", AnalyticsDatabase.CheckIntegrity(database));
    }

    [Fact]
    public async Task ColdStartsAreMeasured()
    {
        var steps = Steps();

        var unjudged =
            await Assert.ThrowsAsync<BlockedException>(() => new Measurements(steps).TimeColdStarts(baseline: ""));

        Assert.Contains("no baseline", unjudged.Message);
        Assert.Equal(new DataCount("host starts", 5, 5), Assert.Single(steps.Performance.Data));
        Assert.Equal(5, steps.Performance.Measurements.Count);
        Assert.All(steps.Performance.Measurements, measured => Assert.True(measured.Value > 0, measured.Name));

        Assert.Equal(
            5,
            RecordFile.Read(Run.Evidence.PathOf("perf/startup.jsonl")).Count(record =>
                record.Get("startupMs") is not null));
    }

    [Fact]
    public async Task TheFunctionalCaseStartsTheHostOnceAndJudgesNoTime()
    {
        var steps = Steps();
        await new Measurements(steps).StartHost();

        Assert.Single(RecordFile.Read(Run.Evidence.PathOf("perf/startup.jsonl")));
        Assert.False(steps.Performance.IsJudged);
    }

    /// <summary>
    /// A read leaves the file closed, so closing it is refused, as in every recorded run of the former script.
    /// </summary>
    [Theory]
    [InlineData(false, true)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    [InlineData(true, false)]
    public async Task ReadingPayloadsNeedsNothingToClose(bool cut, bool repeated)
    {
        Studio.Answer("document_read", arguments =>
        {
            var text = File.ReadAllText(arguments.GetString("path")!);

            return (true, Json.Write(new { text = cut ? text[..^1] : text, source = "disk" }));
        });

        Studio.Refuse("document_close", """{"error":"Document is not open in Visual Studio."}""");
        // The first step after the documents that needs a debugger ends the case here.
        Studio.Refuse("startup_project_set", "\"no debugger\"");
        var measurements = new Measurements(Steps());
        var failure = await Assert.ThrowsAsync<StepFailedException>(
            repeated ? measurements.ReadGrowingPayloads : measurements.ReadCompletePayloads);

        Assert.Contains("no debugger", failure.Message);
        Assert.Equal(!cut ? 0 : repeated ? 24 : 3, measurements.Problems.Count);
        Assert.Equal(3, Studio.CountOf("document_close"));
    }
}
