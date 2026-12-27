namespace NetVsMcp.E2E.Infrastructure.Tests.Steps;

public sealed class TraceStepsTests
{
    private static readonly Dictionary<long, List<object?>> Files = new()
    {
        [7] = RecordFile.Parse(
            [
                """{"kind":"ready"}""",
                """{"kind":"visit","i":90}""",
                """{"kind":"ready"}""",
                """{"kind":"visit","i":0}""",
                """{"kind":"batch-end"}""",
                """{"kind":"ready"}""",
                """{"kind":"visit","i":2}"""
            ]),
        [8] = RecordFile.Parse(["""{"kind":"ready"}""", """{"kind":"visit","i":1}"""]),
        [9] = RecordFile.Parse(["""{"kind":"visit","i":1}"""]),
    };

    private static long?[] Visits(params long[] pids) => [.. TraceSteps.VisitsPerProcess(pids, step => Files[step])
        .SelectMany(items => items)
        .Select(visit => visit.GetInteger("i"))];

    [Fact]
    public void ProcessesWithTheSamePidKeepTheirOwnVisitsInOrder() => Assert.Equal([0, 1, 2], Visits(7, 8, 7));

    [Fact]
    public void VisitsOfAnEarlierRunAreLeftOut() => Assert.Equal([1, 2], Visits(8, 7));

    [Fact]
    public void AProcessThatNeverReportedReadyFails() => Assert.Throws<StepFailedException>(() => Visits(9));
}
