namespace NetVsMcp.E2E.Tests.S14_Tracepoints;

/// <summary>
/// Judge speed and resources only. Never part of a default run. <see cref="ManyHitsTests"/> checks the records.
/// </summary>
public sealed class LoadTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section I row I01.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-I01", "Overhead per hit vs native VS", Priority.P1, Fixture.Tracepoints, Area = "performance")]
    public Task OverheadPerHitVsNativeVS() => Contract(test => new TracepointLoad(test).MeasureOverhead());

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section I row I02.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-I02", "Rate and message-size sweep", Priority.P2, Fixture.Tracepoints, Area = "performance")]
    public Task RateAndMessageSizeSweep() => Contract(test => new TracepointLoad(test).SweepSizesAndRates());

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section I row I03.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-I03", "Four-hour bounded growth", Priority.P2, Fixture.Tracepoints, Area = "performance")]
    public Task FourHourBoundedGrowth() => Contract(test => new TracepointLoad(test).GrowsWithinBounds());
}
