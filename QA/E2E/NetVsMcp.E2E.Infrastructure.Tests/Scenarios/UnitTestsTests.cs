namespace NetVsMcp.E2E.Infrastructure.Tests.Scenarios;

/// <summary>A unit test that a case names has to run and pass.</summary>
public sealed class UnitTestsTests : OfflineRun
{
    private ContractSteps Steps() => new(new TestCase("S99-001", "FX-FULL", Run));

    [Fact]
    public async Task NamedUnitTestHasToRun()
    {
        await UnitTests.Passed(Steps(), UnitTests.Broker, "TestCultureTests", "RequestedCultureIsInEffect");

        var missing =
            await Assert.ThrowsAsync<StepFailedException>(() =>
                UnitTests.Passed(Steps(), UnitTests.Broker, "TestCultureTests", "NoSuchTest"));

        Assert.Contains("did not run", missing.Message);
    }
}
