namespace NetVsMcp.E2E.Infrastructure.Tests.VisualStudio;

/// <summary>A run only takes over the very process an earlier run left open, and only if it fits.</summary>
public sealed class KeptInstanceTests : OfflineRun
{
    private static readonly Candidate Build = new("a.vsix", "1", "a.dll", "11", "1.0");

    private RunSettings Settings => Run.Settings with
    {
        RunsDirectory = Path.Combine(Path.GetDirectoryName(Run.Evidence.Root)!, "kept"),
        KeepOpen = true,
    };

    /// <summary>The test process stands in for Visual Studio.</summary>
    private static ProcessIdentity Running => ProcessFacts.Find(Environment.ProcessId)!;

    [Fact]
    public void TheSameProcessIsTakenOnce()
    {
        Assert.Null(KeptInstance.Take(Settings, Build));
        KeptInstance.Save(Settings, Build, Running);

        Assert.Equal(new KeptInstance(Running, Reusable: true), KeptInstance.Take(Settings, Build));
        Assert.Null(KeptInstance.Take(Settings, Build));
    }

    [Fact]
    public void AnotherBuildLanguageOrHiveNeedsAFreshInstance()
    {
        Assert.False(Reusable(Settings, Build with { InstalledDllSha256 = "22" }));
        Assert.False(Reusable(Settings with { Lcid = 1049 }, Build));
        Assert.False(Reusable(Settings with { RootSuffix = "OtherQa" }, Build));
        Assert.False(Reusable(Settings with { Visible = !Settings.Visible }, Build));
        Assert.False(Reusable(Settings with { KeepOpen = false }, Build));

        bool Reusable(RunSettings settings, Candidate candidate)
        {
            KeptInstance.Save(Settings, Build, Running);

            return KeptInstance.Take(settings, candidate)!.Reusable;
        }
    }

    [Fact]
    public void AnotherProcessWithTheSamePidIsNotTaken()
    {
        KeptInstance.Save(Settings, Build, Running with { StartTimeUtc = Running.StartTimeUtc.AddSeconds(-1) });
        Assert.Null(KeptInstance.Take(Settings, Build));
    }
}
