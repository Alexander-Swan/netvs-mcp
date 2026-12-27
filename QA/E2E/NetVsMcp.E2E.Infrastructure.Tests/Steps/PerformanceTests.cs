namespace NetVsMcp.E2E.Infrastructure.Tests.Steps;

/// <summary>A performance case fails for speed and size only, and always reports what it measured.</summary>
public sealed class PerformanceTests : OfflineRun
{
    private const string Id = "S99-002";

    private string BaselineFolder => Run.Evidence.PathOf("baseline");

    private void WriteBaseline(int runs, double value = 100, string? machine = null)
    {
        for (var run = 1; run <= runs; run++)
        {
            var file = Path.Combine(BaselineFolder, $"{run}", PerformanceResult.FileName);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);

            File.WriteAllText(
                file,
                Json.Write(
                    new
                    {
                        @case = Id,
                        machine = machine ?? Environment.MachineName,
                        name = "read",
                        value,
                        unit = "ms",
                    }) + "\n");
        }
    }

    private async Task<(string? Failure, object? Row)> MeasureAsync(
        double value,
        bool correct = true,
        bool judge = true)
    {
        string? failure = null;

        try
        {
            await new CaseRunner(Run).RunAsync(
                new QaCaseAttribute(Id, "offline", Priority.P1, Fixture.Console) { Area = "performance" },
                async test =>
                {
                    var steps = new ContractSteps(test);
                    steps.Performance.Measure("read", value, "ms", noise: 20);
                    steps.Performance.Measure("rate", 7, "hits/s");
                    steps.Performance.Count("records", 5, correct ? 5 : 4);
                    await steps.Ok("document_read");
                    steps.Check(correct, "Every record arrived.");

                    if (judge)
                    {
                        steps.Performance.Judge(steps, visualStudio: false, BaselineFolder);
                    }
                });
        }
        catch (Exception exception) when (exception is CaseFailedException or BlockedException)
        {
            failure = exception.Message;
        }

        return (failure, Ledger[^1]);
    }

    [Theory]
    [InlineData(100, CaseStatus.Passed)]
    [InlineData(150, CaseStatus.Passed)]
    [InlineData(151, CaseStatus.Failed)]
    public async Task OnlyAnExceededLimitFails(double value, string status)
    {
        WriteBaseline(runs: 3);
        var (failure, row) = await MeasureAsync(value);

        Assert.Equal(status, row.GetString("status"));

        if (status == CaseStatus.Failed)
        {
            Assert.Contains("read: 151 ms, baseline 100, limit 150", failure);
        }
    }

    /// <summary>Half as much again is no regression when it is only a few milliseconds.</summary>
    [Theory]
    [InlineData(22, CaseStatus.Passed)]
    [InlineData(23, CaseStatus.Failed)]
    public async Task ADifferenceWithinTheNoisePasses(double value, string status)
    {
        WriteBaseline(runs: 3, value: 2);
        Assert.Equal(status, (await MeasureAsync(value)).Row.GetString("status"));
    }

    [Fact]
    public async Task WrongDataMakesTheMeasurementInvalidAndIsStillReported()
    {
        WriteBaseline(runs: 3);
        var (failure, row) = await MeasureAsync(500, correct: false);

        Assert.Contains("S99-002 invalid: Every record arrived.", failure);
        Assert.Equal(CaseStatus.Invalid, row.GetString("status"));
        Assert.False(File.Exists(Run.Evidence.PathOf(PerformanceResult.FileName)), "It must never become a baseline.");

        var report = RunReport.Create(Ledger, []).ToMarkdown();
        Assert.Contains("## S99-002: invalid", report);
        Assert.Contains("| records | 5 | 4 |", report);
        Assert.Contains("| read | 500 | ms | - | - |", report);
    }

    [Fact]
    public async Task ARefusedCallMakesTheMeasurementInvalid()
    {
        Studio.Refuse("document_read", "\"no\"");
        Assert.Equal(CaseStatus.Invalid, (await MeasureAsync(1)).Row.GetString("status"));
    }

    [Theory]
    [InlineData(0, null, "does not exist")]
    [InlineData(2, null, "has 2 runs of 'read', 3 are needed")]
    [InlineData(3, "OTHER", "another computer")]
    public async Task WithoutAUsableBaselineNothingPasses(int runs, string? machine, string reason)
    {
        WriteBaseline(runs, machine: machine);
        var (failure, row) = await MeasureAsync(100);

        Assert.Contains(reason, failure);
        Assert.Equal(CaseStatus.Blocked, row.GetString("status"));
        Assert.True(File.Exists(Run.Evidence.PathOf(PerformanceResult.FileName)), "Kept for a baseline.");
    }

    [Fact]
    public async Task ACaseThatComparesNothingDoesNotPass()
    {
        var (failure, row) = await MeasureAsync(100, judge: false);

        Assert.Contains("No measurement was compared", failure);
        Assert.Equal(CaseStatus.Blocked, row.GetString("status"));
    }

    [Fact]
    public async Task TheReportHasTimeMemoryHandlesDataAndLimits()
    {
        WriteBaseline(runs: 3);
        await MeasureAsync(100);
        var report = RunReport.Create(Ledger, []).ToMarkdown();

        Assert.Contains("## S99-002: passed", report);
        Assert.Matches(@"Time: [\d.]+ s", report);
        Assert.Matches(@"\| Private memory, MiB \| [\d.]+ \| [\d.]+ \| [\d.]+ \|", report);
        Assert.Matches(@"\| Handles \| \d+ \| \d+ \| \d+ \|", report);
        Assert.Contains("| records | 5 | 5 |", report);
        Assert.Contains("| read | 100 | ms | 100 | 150 |", report);
        Assert.Contains("| rate | 7 | hits/s | - | - |", report);
    }

    [Fact]
    public async Task TheWatchSeesMemoryThatIsGoneAgain()
    {
        await using var watch = new ResourceWatch(Environment.ProcessId);
        var memory = System.Runtime.InteropServices.Marshal.AllocHGlobal(300 * 1024 * 1024);

        try
        {
            Assert.True(watch.PeakGrowth > 200, $"{watch.PeakGrowth} MiB");
        }
        finally
        {
            System.Runtime.InteropServices.Marshal.FreeHGlobal(memory);
        }

        Assert.True(watch.PeakGrowth > 200, "The peak stays.");
    }

    [Fact]
    public async Task OtherCasesReportNoPerformance()
    {
        Assert.Null(await RunCaseAsync(test =>
        {
            new ContractSteps(test).Check(true, "Something held.");

            return Task.CompletedTask;
        }));

        Assert.Null(Ledger[0].Get("performance"));
    }
}
