using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S03_Status;

/// <summary>Status, logs, usage counters and capabilities. In the contract solution.</summary>
public sealed class StatusContractTests(RunFixture fixture) : QaSuite(fixture)
{
    [QaCase("S03-C001", "Automation: capability discovery and coherent snapshot watermark",
        Priority.P0, Fixture.Contracts,
        Tools = "debug_snapshot netvs_doctor vs_events vs_get_session vs_get_status")]
    public Task CapabilityDiscoveryAndCoherentSnapshotWatermark() => Contract(async test =>
    {
        var doctor = await test.Ok(new NetvsDoctor());
        var broker = await test.Ok(new VsGetStatus());
        var session = await test.Ok(new VsGetSession());

        test.Check(
            broker.GetString("version") is { Length: > 0 }
                && session.Get("session").GetString("sessionId") == test.SessionId,
            "Broker version or routed session evidence is missing.");

        test.Check(doctor is not null, "Routed health evidence is missing.");
        var cursor = await test.EventCursor();
        var after = await test.Ok(new VsEvents(cursor.RequiredText("epoch"), cursor.RequiredNumber("watermark")));
        test.Check(!after.IsTrue("requiresReconciliation"), "Snapshot watermark was not imported before returning.");
    });
}
