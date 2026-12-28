using System;
using System.Collections;
using System.Linq;
using System.Runtime.Remoting.Messaging;
using System.Runtime.Remoting.Proxies;
using System.Threading.Tasks;
using EnvDTE;
using Microsoft.VisualStudio.Sdk.TestFramework;
using Microsoft.VisualStudio.Shell;
using NetVsMcp.Vsix.Capabilities.Projects;

namespace NetVsMcp.Vsix.Tests.Projects;

[Collection(MockedVS.Collection)]
public sealed class ProjectEnumerationTests
{
    public ProjectEnumerationTests(GlobalServiceProvider services) => services.Reset();

    [Fact]
    public async Task MiscellaneousFilesIsNotAProjectOfTheSolution()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        var app = Project("App", "{9A19103F-16F7-4668-BE54-9A1E7A4F7556}");
        var misc = Project("Miscellaneous Files", EnvDTE.Constants.vsProjectKindMisc);
        var projects = Proxy<EnvDTE.Projects>.Create(call => call.MethodName == "GetEnumerator"
            ? ((IEnumerable)new[] { app, misc }).GetEnumerator() : throw new NotSupportedException(call.MethodName));
        var solution = Proxy<Solution>.Create(call => call.MethodName == "get_Projects" ? projects : throw new NotSupportedException(call.MethodName));

        Assert.Same(app, Assert.Single(SolutionCapabilityService.EnumerateProjects(solution).ToArray()));
    }

    private static Project Project(string name, string kind) => Proxy<Project>.Create(call => call.MethodName switch
    {
        "get_Kind" => kind,
        "get_Name" => name,
        "Equals" => false,
        _ => throw new NotSupportedException(call.MethodName)
    });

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
