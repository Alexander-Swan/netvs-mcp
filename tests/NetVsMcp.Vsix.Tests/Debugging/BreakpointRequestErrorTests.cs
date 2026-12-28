using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.VisualStudio.Sdk.TestFramework;
using Microsoft.VisualStudio.Shell;
using NetVsMcp.Vsix.Capabilities.Debugging.Models;
using Task = System.Threading.Tasks.Task;

namespace NetVsMcp.Vsix.Tests.Debugging;

// S13-005: what the caller can correct is an invalid request. A busy Visual Studio is not.
[Collection(MockedVS.Collection)]
public sealed class BreakpointRequestErrorTests
{
    public BreakpointRequestErrorTests(GlobalServiceProvider services) => services.Reset();

    [Fact]
    public async Task ALocationVisualStudioRejectsIsARequestError()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        using var fixture = new DebuggerIntegrationFixture();
        fixture.OnAddBreakpoint = () => throw new COMException("Unspecified error", unchecked((int)0x80004005));

        var error = await Assert.ThrowsAsync<ArgumentException>(() => fixture.Service.SetBreakpointAsync(
            new BreakpointSetRequest { DocumentPath = fixture.Source, Line = 999999 }, CancellationToken.None));

        Assert.Contains(fixture.Source + ":999999", error.Message);
        Assert.Contains("Unspecified error", error.Message);
    }

    [Theory]
    [InlineData(unchecked((int)0x80010001))] // RPC_E_CALL_REJECTED
    [InlineData(unchecked((int)0x8001010A))] // RPC_E_SERVERCALL_RETRYLATER
    public async Task ABusyVisualStudioIsNotARequestError(int code)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        using var fixture = new DebuggerIntegrationFixture();
        fixture.OnAddBreakpoint = () => throw new COMException("Busy", code);

        var error = await Assert.ThrowsAnyAsync<Exception>(() => fixture.Service.SetBreakpointAsync(
            new BreakpointSetRequest { DocumentPath = fixture.Source, Line = 2 }, CancellationToken.None));

        Assert.IsNotAssignableFrom<ArgumentException>(error);
        Assert.Contains("setting a breakpoint at", error.Message);
    }

    [Theory]
    [InlineData("missing-folder\\trace.jsonl")]
    [InlineData("")] // The folder itself: access is denied.
    public async Task AnUnusableTraceFileIsARequestErrorAndAddsNothing(string name)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        using var fixture = new DebuggerIntegrationFixture();
        var added = false;
        fixture.OnAddBreakpoint = () => added = true;
        var folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));

        try
        {
            var error = await Assert.ThrowsAsync<ArgumentException>(() => fixture.Service.SetBreakpointAsync(
                new BreakpointSetRequest
                {
                    DocumentPath = fixture.Source, Line = 2, ActionMessage = "x", ContinueAfterAction = true,
                    TracepointFilePath = Path.Combine(folder.FullName, name)
                }, CancellationToken.None));

            Assert.Contains("filePath", error.Message);
            Assert.False(added);
        }
        finally { folder.Delete(recursive: true); }
    }
}
