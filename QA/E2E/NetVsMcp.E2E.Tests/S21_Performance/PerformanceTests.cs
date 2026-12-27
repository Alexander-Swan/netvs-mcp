namespace NetVsMcp.E2E.Tests.S21_Performance;

/// <summary>
/// Judge speed and resources only. Never part of a default run. <see cref="PayloadTests"/> checks the data.
/// </summary>
public sealed class PerformanceTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>Medians of 3 runs within budgets or 'baseline not established'.</summary>
    /// <remarks>Verified by: Raw latency/resource rows.</remarks>
    [QaCase("S21-001", "Read throughput 1/2/5 instances x 1/4/8/16 clients", Priority.P1, Fixture.Multi,
        Area = "performance", MainSolution = true)]
    public Task ReadThroughput125InstancesX14816Clients() =>
        Contract(async test =>
            await new RouterCampaign(test, await RouterCampaign.ReleaseTargetAsync(test.Run)).MeasureThroughput());

    /// <summary>Medians of 3 runs within budgets or 'baseline not established'.</summary>
    /// <remarks>Verified by: Raw latency/resource rows.</remarks>
    [QaCase("S21-002", "Workflow timings (open, search, edit/build/test, debug, UI/web)", Priority.P1, Fixture.Multi,
        Area = "performance", MainSolution = true)]
    public Task WorkflowTimingsOpenSearchEditBuildTestDebugUIWeb() =>
        Contract(test => new Measurements(test).TimeWorkflows());

    /// <summary>Medians of 3 runs within budgets or 'baseline not established'.</summary>
    /// <remarks>Verified by: Raw latency/resource rows.</remarks>
    [QaCase("S21-003", "Payload scaling: documents, results, batches, tracepoint messages", Priority.P1, Fixture.Multi,
        Area = "performance", MainSolution = true)]
    public Task PayloadScalingDocumentsResultsBatchesTracepointMessages() =>
        Contract(test => new Measurements(test).ReadGrowingPayloads());

    /// <summary>Medians of 3 runs within budgets or 'baseline not established'.</summary>
    /// <remarks>Verified by: Raw latency/resource rows.</remarks>
    [QaCase("S21-004", "Cold and warm startup, 5 owned launches", Priority.P1, Fixture.Multi,
        Area = "performance", MainSolution = true)]
    public Task ColdAndWarmStartup5OwnedLaunches() => Contract(test => new Measurements(test).TimeColdStarts());
}
