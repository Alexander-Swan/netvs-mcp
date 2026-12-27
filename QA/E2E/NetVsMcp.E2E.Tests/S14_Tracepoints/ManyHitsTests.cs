namespace NetVsMcp.E2E.Tests.S14_Tracepoints;

/// <summary>No record is lost, repeated or changed under load. The long option uses thousands of hits.</summary>
public sealed class ManyHitsTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>Checks the records that the performance case S14-I01 only measures.</summary>
    /// <remarks>Verified by: The program's own record file.</remarks>
    [QaCase("S14-I04", "Every hit is recorded once, on one and four threads", Priority.P1, Fixture.Tracepoints,
        Tools = "tracepoint_data tracepoint_remove tracepoint_set")]
    public Task EveryHitIsRecordedOnce() => Contract(test => new TracepointLoad(test).RecordEveryHit());

    /// <summary>Checks the records that the performance case S14-I02 only measures.</summary>
    /// <remarks>Verified by: The program's own record file.</remarks>
    [QaCase("S14-I05", "Reads and dumps miss nothing during hits", Priority.P1, Fixture.Tracepoints,
        Tools = "tracepoint_data tracepoint_data_clear tracepoint_remove tracepoint_set")]
    public Task ReadsAndDumpsMissNothingDuringHits() => Contract(test => new TracepointLoad(test).ReadDuringHits());
}
