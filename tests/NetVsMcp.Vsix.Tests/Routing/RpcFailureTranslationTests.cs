using System;
using System.Reflection;
using System.Threading.Tasks;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Vsix.Capabilities.Shared;
using StreamJsonRpc;

// The tested task is completed directly by the RPC boundary, not a joinable UI operation.
#pragma warning disable VSTHRD003

namespace NetVsMcp.Vsix.Tests.Routing;

public class RpcFailureTranslationTests
{
    [Theory]
    [InlineData("debugger", VsRpcErrorCodes.StaleDebuggerContext)]
    [InlineData("action", VsRpcErrorCodes.StaleAction)]
    [InlineData("arguments", VsRpcErrorCodes.InvalidRequest)]
    [InlineData("debuggerState", VsRpcErrorCodes.InvalidRequest)]
    [InlineData("unsupported", VsRpcErrorCodes.FeatureUnavailable)]
    [InlineData("history", VsRpcErrorCodes.HistoryUnavailable)]
    [InlineData("inspection", VsRpcErrorCodes.InspectionUnavailable)]
    public async Task RpcBoundaryPreservesKnownFailureKinds(string kind, int expected)
    {
        Exception exception = kind switch
        {
            "debugger" => new StaleDebugContextException("stale pause"),
            "action" => new StaleActionException("stale action"),
            "arguments" => new ArgumentException("invalid arguments"),
            "debuggerState" => new InvalidDebuggerStateException("debugger is not paused"),
            "history" => new HistoryUnavailableException("expired history"),
            "inspection" => new InspectionUnavailableException("frame unavailable"),
            _ => new NotSupportedException("unsupported engine")
        };
        Func<Task<string>> operation = () => Task.FromException<string>(exception);
        var target = new VisualStudioCapabilityRpcTarget(new VisualStudioCapabilityCatalog(null!, null!, null!, null!, null!, null!, null!, null!), null!);
        var method = typeof(VisualStudioCapabilityRpcTarget).GetMethod("InvokeAsync", BindingFlags.Instance | BindingFlags.NonPublic)!.MakeGenericMethod(typeof(string));
        var task = (Task<string>)method.Invoke(target, new object[] { operation, "Probe" })!;
        var failure = await Assert.ThrowsAsync<LocalRpcException>(() => task);
        Assert.Equal(expected, failure.ErrorCode);
    }

    [Fact]
    public async Task TargetRetainsMutationOwnershipAndPauseWhenRouterDisconnects()
    {
        var target = new VisualStudioCapabilityRpcTarget(new VisualStudioCapabilityCatalog(null!, null!, null!, null!, null!, null!, null!, null!), null!);
        var method = typeof(VisualStudioCapabilityRpcTarget).GetMethod("InvokeAsync", BindingFlags.Instance | BindingFlags.NonPublic)!.MakeGenericMethod(typeof(string));
        Task<string> InvokeAsync(Func<Task<string>> work, string name) => (Task<string>)method.Invoke(target, new object[] { work, name })!;
        var finish = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var original = InvokeAsync(() => finish.Task, "BuildSolutionAsync");
        var running = await target.SessionAutomationControlAsync(null, default);
        Assert.Equal("BuildSolutionAsync", running.ActiveMethod);
        // A new router calls the same target; the abandoned original request still owns its lease.
        var conflict = await Assert.ThrowsAsync<LocalRpcException>(() => InvokeAsync(() => Task.FromResult("duplicate"), "BuildSolutionAsync"));
        Assert.Equal(VsRpcErrorCodes.MutationConflict, conflict.ErrorCode);
        Assert.Equal("read", await InvokeAsync(() => Task.FromResult("read"), "BuildStatusAsync"));
        finish.SetResult("complete");
        await original;
        await target.SessionAutomationControlAsync(true, default);
        var paused = await Assert.ThrowsAsync<LocalRpcException>(() => InvokeAsync(() => Task.FromResult("blocked"), "DebugContinueAsync"));
        Assert.Equal(VsRpcErrorCodes.MutationConflict, paused.ErrorCode);
        Assert.Equal("cancel", await InvokeAsync(() => Task.FromResult("cancel"), "BuildCancelAsync"));
        await target.SessionAutomationControlAsync(false, default);
        Assert.Equal("resumed", await InvokeAsync(() => Task.FromResult("resumed"), "DebugContinueAsync"));
    }
}
