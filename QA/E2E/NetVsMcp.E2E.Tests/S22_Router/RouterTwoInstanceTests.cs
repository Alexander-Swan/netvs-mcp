using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S22_Router;

/// <summary>Router handoff and settings with two instances.</summary>
public sealed class RouterTwoInstanceTests(RunFixture fixture) : QaSuite(fixture)
{
    private const string FiveInstances =
        "It starts nine Visual Studio instances and moves the router role under load. S22-001 and S22-003 share it.";

    /// <summary>No wrong routing, lost state, hangs or growth beyond budgets.</summary>
    /// <remarks>Verified by: Analyze-Reliability.ps1 output.</remarks>
    [QaCase("S22-001", "Sequential and 80 overlapping master transfers", Priority.P1, Fixture.Multi,
        SlowBecause = FiveInstances)]
    public Task SequentialAnd80OverlappingMasterTransfers() => Contract(async test =>
    {
        try
        {
            var target = await RouterCampaign.FunctionalTargetAsync(test.Run);
            await new RouterCampaign(test, target).TransferTheRole();
        }
        finally
        {
            await new RouterSteps(test).EndAsync();
        }
    });

    /// <summary>No wrong routing, lost state, hangs or growth beyond budgets.</summary>
    /// <remarks>Verified by: Analyze-Reliability.ps1 output.</remarks>
    [QaCase("S22-003", "Join during churn and staggered exits", Priority.P1, Fixture.Multi,
        SlowBecause = FiveInstances)]
    public Task JoinDuringChurnAndStaggeredExits() => Contract(async test =>
    {
        try
        {
            await new RouterCampaign(test, RouterCampaign.OwnTarget(test.Run)).JoinAndLeaveDuringChurn();
        }
        finally
        {
            await new RouterSteps(test).EndAsync();
        }
    });

    /// <summary>The role moves within ten seconds. The calls that were not saved may be lost.</summary>
    /// <remarks>Verified by: The owner of the port in Windows and the database, read without the product.</remarks>
    [QaCase("S22-C001", "Handoff while the usage statistics cannot be saved", Priority.P1, Fixture.Multi)]
    public Task HandoffWhileTheUsageStatisticsCannotBeSaved() => Contract(async test =>
    {
        var router = new RouterSteps(test);

        try
        {
            await router.HandOffWhileStatisticsCannotBeSaved();
        }
        finally
        {
            await router.EndAsync();
        }
    });

    /// <summary>The router still accepts instances, and the role still moves.</summary>
    /// <remarks>Verified by: The registration pipe and the owner of the port in Windows.</remarks>
    [QaCase("S22-C002", "Registration goes on after dropped connections", Priority.P1, Fixture.Multi)]
    public Task RegistrationGoesOnAfterDroppedConnections() => Contract(async test =>
    {
        var router = new RouterSteps(test);

        try
        {
            await router.DropConnectionsToTheRegistrationPipe();
            await router.HandOff($"vs-{router.SecondId}");
        }
        finally
        {
            await router.EndAsync();
        }
    });

    /// <summary>Enough pipes are open for all of them, and the router still answers.</summary>
    /// <remarks>Verified by: The number of open pipes in Windows.</remarks>
    [QaCase("S22-C003", "Several instances can connect to the router at once", Priority.P1, Fixture.Multi)]
    public Task SeveralInstancesCanConnectToTheRouterAtOnce() => Contract(async test =>
    {
        var router = new RouterSteps(test);

        try
        {
            await router.CountTheRegistrationPipes();
        }
        finally
        {
            await router.EndAsync();
        }
    });

    /// <summary>The instance that gets the role back keeps it.</summary>
    /// <remarks>Verified by: The owner of the port in Windows.</remarks>
    [QaCase("S22-C004", "A second handoff request does not end the next turn as router", Priority.P1, Fixture.Multi)]
    public Task ASecondHandoffRequestDoesNotEndTheNextTurnAsRouter() => Contract(async test =>
    {
        var router = new RouterSteps(test);

        try
        {
            await router.KeepTheRoleAfterTwoRequestsToMoveIt();
        }
        finally
        {
            await router.EndAsync();
        }
    });

    /// <summary>Every numbered assertion holds and original settings/ownership are restored.</summary>
    /// <remarks>
    /// Verified by: Recorded listener/PID identities, UI screenshots, settings before/after, logs and cleanup receipt.
    /// </remarks>
    [QaCase("S22-006", "Manual router handoff from status menu and management header", Priority.P1, Fixture.Multi)]
    public Task ManualRouterHandoffFromStatusMenuAndManagementHeader() => Contract(async test =>
    {
        var router = new RouterSteps(test);

        try
        {
            await router.HandOffFromTheInterface();
        }
        finally
        {
            await router.EndAsync();
        }
    });

    /// <summary>Every numbered assertion holds and original settings/ownership are restored.</summary>
    /// <remarks>
    /// Verified by: Recorded listener/PID identities, UI screenshots, settings before/after, logs and cleanup receipt.
    /// </remarks>
    [QaCase("S22-007", "Live settings validation, rollback and panel recovery", Priority.P1, Fixture.Multi)]
    public Task LiveSettingsValidationRollbackAndPanelRecovery() => Contract(async test =>
    {
        var router = new RouterSteps(test);

        try
        {
            await router.ChangeSettings();
        }
        finally
        {
            await router.EndAsync();
        }
    });
}
