using System;
using NetVsMcp.Vsix.Capabilities.Projects;

namespace NetVsMcp.Vsix.Tests.Projects;

public sealed class ProjectFileReloadTests
{
    [Theory]
    [InlineData(0.0, 2000)]
    [InlineData(0.6, 1400)]
    [InlineData(2.0, 0)]
    [InlineData(5.0, 0)]
    [InlineData(-60.0, 2000)]
    public void ProjectEditsWaitForAnEditOnDiskToReload(double secondsSinceWrite, int expectedMilliseconds)
    {
        var written = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        var delay = SolutionCapabilityService.ProjectFileReloadDelay(written, written.AddSeconds(secondsSinceWrite));

        Assert.Equal(expectedMilliseconds, (int)Math.Round(delay.TotalMilliseconds));
    }
}
