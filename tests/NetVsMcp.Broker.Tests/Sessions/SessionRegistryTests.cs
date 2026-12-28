using NetVsMcp.Broker.Services;
using NetVsMcp.Contracts.Debugging;
using NetVsMcp.Contracts.Routing;
using NetVsMcp.Contracts.Sessions;

namespace NetVsMcp.Broker.Tests.Sessions;

public sealed class SessionRegistryTests
{
    [Fact]
    public void SelectorMatchesIdsNamesPathsAndRejectsAmbiguity()
    {
        var registry = new SessionRegistry();
        registry.Register(CreateRegistration("vs-1", "Shared", @"C:\Code\One\Shared.sln", isActive: true));
        registry.Register(CreateRegistration("vs-2", "Shared", @"C:\Code\Two\Shared.sln", isActive: false));
        Assert.Equal("vs-2", registry.ResolveSelector("VS-2").Session!.SessionId);
        Assert.Equal("vs-1", registry.ResolveSelector("C:/Code/One/Shared.sln").Session!.SessionId);
        Assert.Equal(RouteFailureReason.Ambiguous, registry.ResolveSelector("Shared").FailureReason);
        Assert.False(registry.ResolveSelector("missing").Success);
        Assert.False(registry.ResolveSelector(" ").Success);
        Assert.Equal("vs-1", registry.ResolveSelector(null).Session!.SessionId);
        registry.Register(CreateRegistration("vs-3", "vs-2", @"C:\Code\Three\App.sln", isActive: false));
        Assert.Equal(RouteFailureReason.Ambiguous, registry.ResolveSelector("vs-2").FailureReason);
    }

    [Fact]
    public void Resolve_ReturnsNoRegisteredSessions_WhenRegistryIsEmpty()
    {
        var registry = new SessionRegistry();

        var result = registry.Resolve(new RoutingTarget());

        Assert.False(result.Success);
        Assert.Equal(RouteFailureReason.NoRegisteredSessions, result.FailureReason);
    }

    [Fact]
    public void Resolve_UsesExplicitSessionIdBeforeOtherTargets()
    {
        var registry = new SessionRegistry();
        registry.Register(CreateRegistration("vs-1", "Shared", @"C:\Code\One\Shared.sln", isActive: true));
        registry.Register(CreateRegistration("vs-2", "Shared", @"C:\Code\Two\Shared.sln", isActive: false));

        var result = registry.Resolve(new RoutingTarget(SessionId: "vs-2", SolutionName: "Shared"));

        Assert.True(result.Success);
        Assert.Equal("vs-2", result.Session?.SessionId);
    }

    [Fact]
    public void Resolve_UsesSolutionPathBeforeSolutionName()
    {
        var registry = new SessionRegistry();
        registry.Register(CreateRegistration("vs-1", "Shared", @"C:\Code\One\Shared.sln", isActive: false));
        registry.Register(CreateRegistration("vs-2", "Shared", @"C:\Code\Two\Shared.sln", isActive: true));

        var result = registry.Resolve(new RoutingTarget(
            SolutionName: "Shared",
            SolutionPath: @"C:\Code\One\Shared.sln"));

        Assert.True(result.Success);
        Assert.Equal("vs-1", result.Session?.SessionId);
    }

    [Fact]
    public void Resolve_MatchesNormalizedSolutionPath()
    {
        var registry = new SessionRegistry();
        registry.Register(CreateRegistration("vs-1", "Shared", @"C:/Code/One/../One/Shared.sln", isActive: false));
        registry.Register(CreateRegistration("vs-2", "Other", @"C:\Code\Other\Other.sln", isActive: true));

        var result = registry.Resolve(new RoutingTarget(SolutionPath: @"c:\code\one\shared.sln"));

        Assert.True(result.Success);
        Assert.Equal("vs-1", result.Session?.SessionId);
        Assert.Equal(@"C:\Code\One\Shared.sln", result.Session?.SolutionPath);
    }

    [Fact]
    public void Resolve_UsesProcessIdBeforeSolutionPath()
    {
        var registry = new SessionRegistry();
        registry.Register(CreateRegistration("vs-1", "Shared", @"C:\Code\One\Shared.sln", isActive: false, processId: 1001));
        registry.Register(CreateRegistration("vs-2", "Shared", @"C:\Code\Two\Shared.sln", isActive: false, processId: 1002));

        var result = registry.Resolve(new RoutingTarget(
            SolutionPath: @"C:\Code\One\Shared.sln",
            ProcessId: 1002));

        Assert.True(result.Success);
        Assert.Equal("vs-2", result.Session?.SessionId);
    }

    [Fact]
    public void Resolve_UsesWorkspacePathToFindNearestSolution()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "NetVsMcp.Registry.Tests", Guid.NewGuid().ToString("N"));
        var projectDirectory = Path.Combine(tempRoot, "src", "App");
        Directory.CreateDirectory(projectDirectory);
        var solutionPath = Path.Combine(tempRoot, "App.slnx");
        File.WriteAllText(solutionPath, string.Empty);

        try
        {
            var registry = new SessionRegistry();
            registry.Register(CreateRegistration("vs-1", "App", solutionPath, isActive: false));

            var result = registry.Resolve(new RoutingTarget(WorkspacePath: projectDirectory));

            Assert.True(result.Success);
            Assert.Equal("vs-1", result.Session?.SessionId);
        }
        finally
        {
            Directory.Delete(tempRoot, recursive: true);
        }
    }

    [Fact]
    public void Update_StoresNormalizedSolutionPath()
    {
        var registry = new SessionRegistry();
        registry.Register(CreateRegistration("vs-1", "Old", @"C:\Code\Old\Old.sln", isActive: true));

        var response = registry.Update(new VsSessionUpdate(
            SessionId: "vs-1",
            SolutionName: "New",
            SolutionPath: @"C:/Code/New/../New/New.slnx",
            ActiveDocument: "Program.cs",
            DebuggerMode: DebuggerMode.Design,
            IsActiveWindow: true));

        Assert.True(response.Success);
        Assert.Equal(@"C:\Code\New\New.slnx", registry.ListSessions().Single().SolutionPath);
    }

    [Fact]
    public void Register_RaisesSessionConnectedOnlyForNewSession()
    {
        var registry = new SessionRegistry();
        var connected = new List<VsSessionInfo>();
        registry.SessionConnected += (_, args) => connected.Add(args.Session);

        registry.Register(CreateRegistration("vs-1", "One", @"C:\Code\One\One.sln", isActive: true));
        registry.Register(CreateRegistration("vs-1", "One", @"C:\Code\One\One.sln", isActive: true));
        registry.Register(CreateRegistration("vs-2", "Two", @"C:\Code\Two\Two.sln", isActive: false));

        Assert.Equal(["vs-1", "vs-2"], connected.Select(session => session.SessionId));
    }

    [Fact]
    public void Resolve_UsesSolutionName_WhenPathIsNotProvided()
    {
        var registry = new SessionRegistry();
        registry.Register(CreateRegistration("vs-1", "One", @"C:\Code\One\One.sln", isActive: false));
        registry.Register(CreateRegistration("vs-2", "Two", @"C:\Code\Two\Two.sln", isActive: true));

        var result = registry.Resolve(new RoutingTarget(SolutionName: "one"));

        Assert.True(result.Success);
        Assert.Equal("vs-1", result.Session?.SessionId);
    }

    [Fact]
    public void Resolve_UsesSingleActiveSession_WhenNoTargetIsProvided()
    {
        var registry = new SessionRegistry();
        registry.Register(CreateRegistration("vs-1", "One", @"C:\Code\One\One.sln", isActive: false));
        registry.Register(CreateRegistration("vs-2", "Two", @"C:\Code\Two\Two.sln", isActive: true));

        var result = registry.Resolve(null);

        Assert.True(result.Success);
        Assert.Equal("vs-2", result.Session?.SessionId);
    }

    [Fact]
    public void Resolve_UsesOnlyRegisteredSession_WhenNoTargetOrActiveSessionIsProvided()
    {
        var registry = new SessionRegistry();
        registry.Register(CreateRegistration("vs-1", "One", @"C:\Code\One\One.sln", isActive: false));

        var result = registry.Resolve(null);

        Assert.True(result.Success);
        Assert.Equal("vs-1", result.Session?.SessionId);
    }

    [Fact]
    public void Resolve_ReturnsAmbiguous_WhenMultipleSessionsHaveNoSingleActiveWindow()
    {
        var registry = new SessionRegistry();
        registry.Register(CreateRegistration("vs-1", "One", @"C:\Code\One\One.sln", isActive: false));
        registry.Register(CreateRegistration("vs-2", "Two", @"C:\Code\Two\Two.sln", isActive: false));

        var result = registry.Resolve(null);

        Assert.False(result.Success);
        Assert.Equal(RouteFailureReason.Ambiguous, result.FailureReason);
        Assert.Equal(2, result.Candidates.Count);
    }

    [Fact]
    public void Resolve_UsesOnlyConnectedSession_WhenStaleSessionWouldOtherwiseBeAmbiguous()
    {
        var now = DateTimeOffset.Parse("2026-07-22T20:00:00Z");
        var registry = new SessionRegistry(() => now);
        registry.Register(CreateRegistration("vs-stale", "Old", @"C:\Code\Old\Old.sln", isActive: true));
        now = now.AddMinutes(1);
        registry.Register(CreateRegistration("vs-connected", "New", @"C:\Code\New\New.sln", isActive: false));

        var result = registry.Resolve(null);

        Assert.True(result.Success);
        Assert.Equal("vs-connected", result.Session?.SessionId);
    }

    [Fact]
    public void Resolve_ReturnsAmbiguous_WhenMultipleSessionsMatchSolutionName()
    {
        var registry = new SessionRegistry();
        registry.Register(CreateRegistration("vs-1", "Shared", @"C:\Code\One\Shared.sln", isActive: false));
        registry.Register(CreateRegistration("vs-2", "Shared", @"C:\Code\Two\Shared.sln", isActive: false));

        var result = registry.Resolve(new RoutingTarget(SolutionName: "Shared"));

        Assert.False(result.Success);
        Assert.Equal(RouteFailureReason.Ambiguous, result.FailureReason);
        Assert.Equal(2, result.Candidates.Count);
    }

    [Fact]
    public void Resolve_ExcludesStaleSessionFromAutoSelection_WhenNoTargetIsProvided()
    {
        var now = DateTimeOffset.Parse("2026-07-22T20:00:00Z");
        var registry = new SessionRegistry(() => now);
        registry.Register(CreateRegistration("vs-1", "One", @"C:\Code\One\One.sln", isActive: false));
        now = now.AddSeconds(60);
        registry.Register(CreateRegistration("vs-2", "Two", @"C:\Code\Two\Two.sln", isActive: false));

        var result = registry.Resolve(null);

        Assert.True(result.Success);
        Assert.Equal("vs-2", result.Session?.SessionId);
    }

    [Fact]
    public void Resolve_ExcludesStaleSessionFromActiveWindowFallback()
    {
        var now = DateTimeOffset.Parse("2026-07-22T20:00:00Z");
        var registry = new SessionRegistry(() => now);
        registry.Register(CreateRegistration("vs-1", "One", @"C:\Code\One\One.sln", isActive: true));
        now = now.AddSeconds(60);
        registry.Register(CreateRegistration("vs-2", "Two", @"C:\Code\Two\Two.sln", isActive: false));

        var result = registry.Resolve(null);

        Assert.True(result.Success);
        Assert.Equal("vs-2", result.Session?.SessionId);
    }

    [Fact]
    public void Resolve_ReturnsNoRegisteredSessions_WhenAllSessionsAreStale()
    {
        var now = DateTimeOffset.Parse("2026-07-22T20:00:00Z");
        var registry = new SessionRegistry(() => now);
        registry.Register(CreateRegistration("vs-1", "One", @"C:\Code\One\One.sln", isActive: true));
        now = now.AddMinutes(1);

        var result = registry.Resolve(null);

        Assert.False(result.Success);
        Assert.Equal(RouteFailureReason.NoRegisteredSessions, result.FailureReason);
    }

    [Fact]
    public void Resolve_ByExplicitSessionId_IgnoresStaleness()
    {
        var now = DateTimeOffset.Parse("2026-07-22T20:00:00Z");
        var registry = new SessionRegistry(() => now);
        registry.Register(CreateRegistration("vs-1", "One", @"C:\Code\One\One.sln", isActive: true));
        now = now.AddMinutes(1);

        var result = registry.Resolve(new RoutingTarget(SessionId: "vs-1"));

        Assert.True(result.Success);
        Assert.Equal("vs-1", result.Session?.SessionId);
    }

    [Fact]
    public void ListSessionStatuses_MarksOldSessionsAsStale()
    {
        var registry = new SessionRegistry();
        registry.Register(CreateRegistration("vs-1", "One", @"C:\Code\One\One.sln", isActive: true));

        var status = registry.ListSessionStatuses(DateTimeOffset.UtcNow.AddMinutes(1)).Single();

        Assert.Equal(SessionHealth.Stale, status.Health);
    }

    [Fact]
    public void RemoveStaleSessions_RemovesOldSessions()
    {
        var now = DateTimeOffset.Parse("2026-07-22T20:00:00Z");
        var registry = new SessionRegistry(() => now);
        registry.Register(CreateRegistration("vs-1", "One", @"C:\Code\One\One.sln", isActive: true));

        var removed = registry.RemoveStaleSessions(now.AddMinutes(1));

        Assert.Equal(1, removed);
        Assert.Empty(registry.ListSessions());
    }

    [Fact]
    public void ActiveDispatch_KeepsSessionConnected_WhenHeartbeatIsLate()
    {
        var now = DateTimeOffset.Parse("2026-07-22T20:00:00Z");
        var registry = new SessionRegistry(() => now);
        registry.Register(CreateRegistration("vs-1", "One", @"C:\Code\One\One.sln", isActive: true));

        using var lease = registry.BeginDispatch("vs-1");
        now = now.AddMinutes(1);

        var status = registry.ListSessionStatuses().Single();

        Assert.Equal(SessionHealth.Connected, status.Health);
        Assert.True(status.Age > TimeSpan.FromSeconds(30));
    }

    [Fact]
    public void RemoveStaleSessions_DoesNotRemoveActiveDispatch()
    {
        var now = DateTimeOffset.Parse("2026-07-22T20:00:00Z");
        var registry = new SessionRegistry(() => now);
        registry.Register(CreateRegistration("vs-1", "One", @"C:\Code\One\One.sln", isActive: true));

        using (registry.BeginDispatch("vs-1"))
        {
            now = now.AddMinutes(1);

            var removed = registry.RemoveStaleSessions();

            Assert.Equal(0, removed);
            Assert.Single(registry.ListSessions());
        }

        Assert.Equal(1, registry.RemoveStaleSessions());
        Assert.Empty(registry.ListSessions());
    }

    [Fact]
    public void UpdateSolution_RoutesBySolutionPathAtOnce()
    {
        var registry = new SessionRegistry();
        registry.Register(CreateRegistration("vs-1", "Full", @"C:\Code\Full.slnx", isActive: true));

        Assert.True(registry.UpdateSolution("vs-1", "Other", @"C:\Code\Dup\Other.slnx"));

        Assert.Equal("vs-1", registry.Resolve(new RoutingTarget(SolutionPath: @"c:\code\dup\other.slnx")).Session?.SessionId);
        Assert.False(registry.Resolve(new RoutingTarget(SolutionPath: @"C:\Code\Full.slnx")).Success);
        Assert.False(registry.UpdateSolution("vs-404", "X", @"C:\X.slnx"));
    }

    private static VsSessionRegistration CreateRegistration(
        string sessionId,
        string solutionName,
        string solutionPath,
        bool isActive,
        int? processId = null)
    {
        return new VsSessionRegistration(
            SessionId: sessionId,
            ProcessId: processId ?? Random.Shared.Next(1000, 9999),
            VisualStudioVersion: "18.0",
            Edition: "Enterprise",
            SolutionName: solutionName,
            SolutionPath: solutionPath,
            ActiveDocument: "Program.cs",
            DebuggerMode.Design,
            IsActiveWindow: isActive,
            Capabilities: [VsCapability.Editor, VsCapability.Navigation]);
    }
}
