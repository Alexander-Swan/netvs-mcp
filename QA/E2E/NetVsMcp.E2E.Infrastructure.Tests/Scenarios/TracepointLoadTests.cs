namespace NetVsMcp.E2E.Infrastructure.Tests.Scenarios;

/// <summary>How the records of many hits are compared with what the program did.</summary>
public sealed class TracepointLoadTests : OfflineRun
{
    [Fact]
    public async Task OverheadStatesThatTheNativeTracepointWasNotMeasured()
    {
        // Without a real debugger the case fails; the statement is made first.
        Studio.Refuse("startup_project_set", "\"no\"");

        Assert.NotNull(
            await RunCaseAsync(test => new TracepointLoad(new ContractSteps(test)).MeasureOverhead(), id: "S14-I01"));

        Assert.Equal(TracepointLoad.NoNativeVariant, Assert.Single(Ledger[0].Items("notCovered")));

        Assert.Contains(
            RecordFile.Read(Run.Evidence.PathOf("perf/tracepoints.jsonl")),
            record => record.Get("measured") is false);
    }

    [Theory]
    // Alternating threads: every hit stopped.
    [InlineData("1212121212", 0)]
    // Thread 1 ran five visits through while thread 2 still had some to make: only one of them stopped.
    [InlineData("1111122", 4)]
    // The last thread alone does not skip.
    [InlineData("1222222", 0)]
    public void SkippedStopsAreCounted(string threads, int expected) =>
        Assert.Equal(
            expected,
            TracepointLoad.MissedStops([.. threads.Select(thread => Json.From(new { osTid = thread - '0' }))]));

    [Theory]
    [InlineData("0a 0b 1a 1b", "0b 0a 1b 1a", 0, 0, 0)]
    // The thread ran on: the skipped hits show its next value. Visual Studio may drop one of them.
    [InlineData("0a 1a 2a 3a", "0a 3a 3a 3a", 2, 0, 0)]
    [InlineData("0a 1a 2a 3a", "0a 3a 3a", 1, 1, 0)]
    // Missing without a repeated value, also at the end.
    [InlineData("0a 1a 2a 3a", "0a 3a", 0, 2, 0)]
    [InlineData("0a 1a 2a", "0a", 0, 2, 0)]
    // Repeated without a gap, after another thread's gap, or never visited.
    [InlineData("0a 1a", "0a 1a 1a", 0, 0, 1)]
    [InlineData("0a 1a 0b 1b", "1a 0b 1b 1b", 0, 1, 1)]
    [InlineData("0a 1a", "0a 1a 7a", 0, 0, 1)]
    // An earlier value explains nothing.
    [InlineData("0a 1a 2a", "0a 0a 2a", 0, 1, 1)]
    public void LateValuesAreToldFromLostAndRepeatedOnes(
        string visits,
        string recorded,
        int late,
        int missing,
        int repeated)
    {
        static IEnumerable<string> Spaced(string text) => text.Split(' ').Select(part => $"{part[0]} {part[1]}");
        Assert.Equal((late, missing, repeated), TracepointLoad.LateValues(Spaced(visits), Spaced(recorded)));
    }

    [Theory]
    [InlineData(2, 160, false, false)]
    [InlineData(3, 160, false, true)]
    [InlineData(100, 10_000, false, false)]
    [InlineData(101, 10_000, false, true)]
    // The program counted what Visual Studio evaluated.
    [InlineData(3, 160, true, false)]
    [InlineData(16, 160, true, false)]
    [InlineData(17, 160, true, true)]
    public void AFewMissingHitsAreVisualStudiosOwn(int missing, int visits, bool countsEvaluations, bool tooMany) =>
        Assert.Equal(tooMany, TracepointLoad.MissesTooMany(missing, visits, countsEvaluations));

    [Fact]
    public void ARecordWithAnErrorInPlaceOfItsValuesIsReported()
    {
        Assert.Null(TracepointLoad.WithoutValues(["1 tp-worker-0", "2 tp-worker-0"]));

        Assert.StartsWith(
            "1 of 2 records hold an evaluation error: <error: error CS0103",
            TracepointLoad.WithoutValues(["1 tp-worker-0", "<error: error CS0103: x> <error: y>"]));
    }

    [Theory]
    [InlineData(20_000, 307, true)]
    [InlineData(19_693, 307, true)]
    [InlineData(19_800, 307, false)]
    [InlineData(20_001, 0, false)]
    public void ACountIsCompleteOrMissesExactlyTheSkippedStops(int records, int missed, bool complete) =>
        Assert.Equal(complete, TracepointLoad.IsComplete(records, 20_000, missed));
}
