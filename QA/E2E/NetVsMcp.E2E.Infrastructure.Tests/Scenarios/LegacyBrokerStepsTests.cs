namespace NetVsMcp.E2E.Infrastructure.Tests.Scenarios;

/// <summary>The program that stands in for an old broker.</summary>
public sealed class LegacyBrokerStepsTests : OfflineRun
{
    /// <summary>The stand-in for an old broker runs, and names its build where the extension reads it.</summary>
    [Fact]
    public void TheStandInForAnOldBrokerRuns()
    {
        var folder = Run.Evidence.PathOf("stand-in");
        using var process = LegacyBrokerSteps.Start(folder, "Debug");

        try
        {
            Assert.False(process.WaitForExit(300));
            Assert.Equal("NetVsMcp.Broker", process.ProcessName);

            var configuration = FileVersionInfo.GetVersionInfo(Path.Combine(folder, "NetVsMcp.Broker.dll"));
            Assert.Equal("NetVsMcp.Broker.dll", Path.GetFileName(configuration.FileName));
        }
        finally
        {
            process.Kill();
            process.WaitForExit();
        }
    }
}
