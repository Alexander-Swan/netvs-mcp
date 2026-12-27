namespace NetVsMcp.E2E.Infrastructure.Tests.VisualStudio;

/// <summary>A session belongs to the run only with its process and its solution.</summary>
public sealed class VisualStudioInstanceTests
{
    [Fact]
    public void ASessionOfAnotherProcessIsRefused()
    {
        var session = Json.From(new { sessionId = "vs-1", processId = 1, solution = @"C:\a\b.slnx" });
        Assert.True(VisualStudioInstance.Owns(session, 1, @"c:\A\x\..\B.slnx"));
        Assert.False(VisualStudioInstance.Owns(session, 1, @"C:\a\c.slnx"));
        Assert.Throws<BlockedException>(() => VisualStudioInstance.Owns(session, 2, @"C:\a\b.slnx"));
    }
}
