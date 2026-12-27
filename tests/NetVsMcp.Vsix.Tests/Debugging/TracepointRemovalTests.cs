using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.Sdk.TestFramework;
using Microsoft.VisualStudio.Shell;
using NetVsMcp.Contracts.Debugging;
using NetVsMcp.Vsix.Capabilities.Debugging.Services;
using NetVsMcp.Vsix.Capabilities.Debugging.Tracepoints;

namespace NetVsMcp.Vsix.Tests.Debugging;

[Collection(MockedVS.Collection)]
public sealed class TracepointRemovalTests
{
    public TracepointRemovalTests(GlobalServiceProvider services) => services.Reset();
    private static TracepointResultsStore Store(DebuggerIntegrationFixture fixture) =>
        (TracepointResultsStore)typeof(DebuggerCapabilityService).GetField("tracepointResults", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(fixture.Service)!;

    [Fact]
    public async Task MixedGroupDumpsAllMemoryDataBeforeRemovalAndPreservesStoppingPoints()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        using var fixture = new DebuggerIntegrationFixture();
        var dumpPath = Path.GetTempFileName();
        var existing = Path.GetTempFileName();
        try
        {
            File.WriteAllText(existing, "existing file-backed data");
            var line = fixture.AddTracepoint("memory", "pricing", onDelete: () => Assert.Equal(601, File.ReadAllLines(dumpPath).Length));
            fixture.AddTracepoint("disk", "pricing", filePath: existing);
            fixture.AddTracepoint("stop", "pricing", stopping: true);
            fixture.AddTracepoint("other", "other");
            var store = Store(fixture);
            for (var i = 0; i < 601; i++) store.Capture(new("memory", "pricing", fixture.Source, line, "message"), "hit=" + i, 1, 1, 1);
            var result = await fixture.Service.RemoveTracepointsAsync(new(GroupName: "PRICING", FilePath: dumpPath), CancellationToken.None);
            Assert.Equal(2, result.Removed);
            Assert.Equal(601, result.DumpedRecords);
            Assert.Equal(601L, result.ThroughSequence);
            Assert.Equal(601, store.Read(new()).RetainedRecords);
            Assert.Equal("existing file-backed data", File.ReadAllText(existing));
            Assert.Equal(0, (await fixture.Service.RemoveTracepointsAsync(new(Name: "stop"), CancellationToken.None)).Removed);
            Assert.Equal(1, (await fixture.Service.RemoveTracepointsAsync(new(Name: "other"), CancellationToken.None)).Removed);
        }
        finally { File.Delete(dumpPath); File.Delete(existing); }
    }

    [Fact]
    public async Task DumpFailureLeavesTracepointAndRetainedDataIntact()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        using var fixture = new DebuggerIntegrationFixture();
        var line = fixture.AddTracepoint("memory", "pricing");
        var store = Store(fixture);
        store.Capture(new("memory", "pricing", fixture.Source, line, "message"), "retained", 1, 1, 1);
        using (new FileStream(fixture.Source, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            await Assert.ThrowsAnyAsync<IOException>(() => fixture.Service.RemoveTracepointsAsync(
                new(Name: "memory", FilePath: fixture.Source), CancellationToken.None));
        }

        Assert.Single(store.Read(new()).Records);
        Assert.Equal(1, (await fixture.Service.RemoveTracepointsAsync(new(Name: "memory"), CancellationToken.None)).Removed);
    }

    [Fact]
    public async Task FileBackedPointIgnoresDumpPathAndOnlyRemovesThePoint()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        using var fixture = new DebuggerIntegrationFixture();
        fixture.AddTracepoint("disk", "pricing", filePath: "C:/existing.jsonl");
        var result = await fixture.Service.RemoveTracepointsAsync(new(Name: "disk", FilePath: "not-an-absolute-path"), CancellationToken.None);
        Assert.Equal(1, result.Removed);
        Assert.Null(result.FilePath);
        Assert.Equal(0, result.DumpedRecords);
    }

    [Fact]
    public async Task ExactNameMustBeUnique()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        using var fixture = new DebuggerIntegrationFixture();
        fixture.AddTracepoint("duplicate", "pricing");
        fixture.AddTracepoint("duplicate", "other");
        await Assert.ThrowsAsync<ArgumentException>(() => fixture.Service.RemoveTracepointsAsync(new(Name: "duplicate"), CancellationToken.None));
        Assert.Equal(1, (await fixture.Service.RemoveTracepointsAsync(new(GroupName: "pricing"), CancellationToken.None)).Removed);
    }
}
