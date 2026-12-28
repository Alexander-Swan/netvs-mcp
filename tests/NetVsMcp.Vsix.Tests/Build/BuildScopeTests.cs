using System;
using System.Threading.Tasks;
using EnvDTE;
using Microsoft.VisualStudio.Sdk.TestFramework;
using Microsoft.VisualStudio.Shell;
using NetVsMcp.Vsix.Capabilities.Build;
using NetVsMcp.Vsix.Tests.Debugging;
using Task = System.Threading.Tasks.Task;

namespace NetVsMcp.Vsix.Tests.Build;

[Collection(MockedVS.Collection)]
public sealed class BuildScopeTests
{
    public BuildScopeTests(GlobalServiceProvider services) => services.Reset();

    [Theory]
    [InlineData("Debug", "x64", "Debug|x64")]
    [InlineData("Debug", "Any CPU", "Debug|Any CPU")]
    [InlineData("Debug", "", "Debug")]
    [InlineData("Debug", null, "Debug")]
    public void AProjectIsBuiltForTheActivePlatform(string configuration, string? platform, string expected) =>
        Assert.Equal(expected, BuildCapabilityService.BuildConfigurationName(configuration, platform));

    [Theory]
    [InlineData("canceled", "canceled", 0)]
    [InlineData("completed", "built", 1)]
    [InlineData("failed", "built", 1)]
    public async Task ACanceledCleanEndsTheRebuild(string cleanOutcome, string expected, int builds)
    {
        var built = 0;

        var result = await BuildCapabilityService.CleanThenBuildAsync(
            () => Task.FromResult(Result(cleanOutcome)),
            () => { built++; return Task.FromResult(Result("built")); });

        Assert.Equal(expected, result.Outcome);
        Assert.Equal(builds, built);
    }

    [Theory]
    [InlineData(@"App\App.csproj", true)]
    [InlineData(@"Idle\Idle.csproj", false)]
    [InlineData(@"Unknown\Unknown.csproj", true)]
    public async Task AProjectTheConfigurationLeavesOutIsNotBuilt(string project, bool expected)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        SolutionContext[] contexts = [Context(@"App\App.csproj", true), Context(@"Idle\Idle.csproj", false)];
        var all = Fake<SolutionContexts>(name => name == "GetEnumerator" ? contexts.GetEnumerator() : null);
        var configuration = Fake<SolutionConfiguration>(name => name == "get_SolutionContexts" ? all : null);
        var build = Fake<SolutionBuild>(name => name == "get_ActiveConfiguration" ? configuration : null);

        Assert.Equal(expected, BuildCapabilityService.IsBuiltByActiveConfiguration(build, project));
    }

    private static SolutionContext Context(string project, bool built) =>
        Fake<SolutionContext>(name => name == "get_ProjectName" ? project : name == "get_ShouldBuild" ? built : null);

    private static T Fake<T>(Func<string, object?> value) where T : class =>
        DebuggerIntegrationFixture.Proxy<T>.Create(call => value(call.MethodName) ?? throw new NotSupportedException(call.MethodName));

    private static BuildSolutionResult Result(string outcome) =>
        new(new BuildStatusInfo("vsBuildStateDone", 0, "id", outcome, "Debug", "Any CPU", null), 0, "id", outcome, "Debug", "Any CPU", null, null);
}
