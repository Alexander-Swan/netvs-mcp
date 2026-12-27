namespace NetVsMcp.E2E.Infrastructure.Tests.Running;

/// <summary>What the area of a case decides.</summary>
public sealed class QaCaseAttributeTests
{
    [Theory]
    [InlineData("SMK-001", null, 10)]
    [InlineData("S01-001", null, 60)]
    [InlineData("S21-001", "performance", null)]
    public void PerformanceCasesHaveNoTimeLimit(string id, string? area, int? seconds)
    {
        var info = area is null
            ? new QaCaseAttribute(id, "offline", Priority.P1, Fixture.Console)
            : new QaCaseAttribute(id, "offline", Priority.P1, Fixture.Console) { Area = area };

        Assert.Equal(seconds, info.TimeLimit?.TotalSeconds);
    }

    /// <summary>A live run leaves out performance cases and nothing else.</summary>
    [Fact]
    public void OnlyPerformanceCasesAreSkippedInALiveRun()
    {
        string[] areas = ["functional", "smoke", "regression", "data"];

        Assert.All(areas, area => Assert.Null(QaCaseAttribute.SkipReason(area)));
        Assert.SkipWhen(RunSettings.PerformanceEnabled, "This run has the performance cases.");
        Assert.Contains(RunSettings.PerformanceVariable, QaCaseAttribute.SkipReason("performance"));
    }
}
