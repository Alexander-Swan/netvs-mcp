using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Runtime.Remoting.Messaging;
using System.Runtime.Remoting.Proxies;
using System.Threading.Tasks;
using EnvDTE;
using Microsoft.VisualStudio.Sdk.TestFramework;
using Microsoft.VisualStudio.Shell;
using NetVsMcp.Vsix.Capabilities.Debugging.Breakpoints;
using NetVsMcp.Vsix.Capabilities.Debugging.Services;
using Manager = NetVsMcp.Vsix.Tests.NativeBreakpointDependenciesTests.Manager;
using Point = NetVsMcp.Vsix.Tests.NativeBreakpointDependenciesTests.Point;

namespace NetVsMcp.Vsix.Tests.Debugging;

[Collection(MockedVS.Collection)]
public sealed class BreakpointDependencyCreationTests
{
    public BreakpointDependencyCreationTests(GlobalServiceProvider services) => services.Reset();

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PrerequisiteMustStopSoNativeHitNotificationIsDelivered(bool stopping)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        var point = Proxy<EnvDTE80.Breakpoint2>.Create(call => call.MethodName == "get_BreakWhenHit"
            ? stopping : throw new NotSupportedException(call.MethodName));
        if (stopping) DebuggerCapabilityService.ValidateBreakpointPrerequisite((Breakpoint)point);
        else Assert.Throws<NotSupportedException>(() => DebuggerCapabilityService.ValidateBreakpointPrerequisite((Breakpoint)point));
    }

    [Theory]
    [InlineData("lookup")]
    [InlineData("setter")]
    [InlineData("configure")]
    [InlineData("reused")]
    [InlineData("multiple")]
    [InlineData("cleanup")]
    [InlineData("success")]
    public async Task SetupPreservesExistingBreakpointsAndRollsBackOwnedOnFailure(string scenario)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        var deleted = 0;
        var configured = false;
        var owned = Proxy<Breakpoint>.Create(call => call.MethodName switch
        {
            "get_Name" => "B",
            "get_FunctionName" => string.Empty,
            "Delete" => Delete(),
            _ => throw new NotSupportedException(call.MethodName)
        });
        object? Delete()
        {
            deleted++;
            if (scenario == "cleanup") throw new InvalidOperationException("cleanup failure");
            return null;
        }
        var callerDeletes = 0;
        var caller = Proxy<Breakpoint>.Create(call => call.MethodName switch
        {
            "get_Name" => "caller",
            "Delete" => ++callerDeletes,
            _ => throw new NotSupportedException(call.MethodName)
        });
        var values = scenario == "multiple" ? new[] { owned, caller } : new[] { owned };
        var created = Proxy<Breakpoints>.Create(call => call.MethodName switch
        {
            "get_Count" => values.Length,
            "GetEnumerator" => ((IEnumerable)values).GetEnumerator(),
            _ => throw new NotSupportedException(call.MethodName)
        });
        var existing = new HashSet<IntPtr> { Identity(caller) };
        if (scenario == "reused") existing.Add(Identity(owned));
        var parent = new Point("A");
        var target = new Point("B") { RejectSet = scenario is "setter" or "cleanup" };
        var manager = scenario == "lookup" ? new Manager(parent) : new Manager(parent, target);
        var adapter = new NativeBreakpointDependencies(manager, typeof(Manager), typeof(Point));
        void Configure()
        {
            configured = true;
            if (scenario == "configure") throw new InvalidOperationException("metadata failure");
        }

        if (scenario == "success")
        {
            DebuggerCapabilityService.ConfigureBreakpointDependency(created, (adapter, parent, existing), Configure);
            Assert.Same(parent, target.PrerequisiteBreakpoint);
            Assert.True(configured);
            Assert.Equal(0, deleted);
        }
        else
        {
            var failure = Assert.Throws<InvalidOperationException>(() =>
                DebuggerCapabilityService.ConfigureBreakpointDependency(created, (adapter, parent, existing), Configure));
            Assert.Equal(scenario == "reused" ? 0 : 1, deleted);
            Assert.Equal(scenario == "configure", configured);
            if (scenario == "cleanup") Assert.IsType<AggregateException>(failure.InnerException);
        }
        Assert.Equal(0, callerDeletes);
    }

    /// <summary>
    /// Keeps the reference it takes. Without one .NET may free the address and give it to the next object, which then
    /// counts as an existing breakpoint. Visual Studio holds its breakpoints itself.
    /// </summary>
    private static IntPtr Identity(object value) => Marshal.GetIUnknownForObject(value);

    private sealed class Proxy<T>(Func<IMethodCallMessage, object?> invoke) : RealProxy(typeof(T)) where T : class
    {
        internal static T Create(Func<IMethodCallMessage, object?> invoke) => (T)new Proxy<T>(invoke).GetTransparentProxy();
        public override IMessage Invoke(IMessage message)
        {
            var call = (IMethodCallMessage)message;
            try { return new ReturnMessage(invoke(call), call.Args, call.ArgCount, call.LogicalCallContext, call); }
            catch (Exception ex) { return new ReturnMessage(ex, call); }
        }
    }
}
