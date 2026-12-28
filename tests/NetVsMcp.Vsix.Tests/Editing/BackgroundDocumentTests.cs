using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Remoting.Messaging;
using System.Runtime.Remoting.Proxies;
using System.Threading.Tasks;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.Sdk.TestFramework;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using NetVsMcp.Vsix.Capabilities.Editing;

namespace NetVsMcp.Vsix.Tests.Editing;

[Collection(MockedVS.Collection)]
public class BackgroundDocumentTests
{
    private const string Path = @"C:\work\Other.cs";
    private readonly List<string> calls = [];

    public BackgroundDocumentTests(GlobalServiceProvider services) => services.Reset();

    [Fact]
    public async Task ShowsTheDocumentWithoutActivatingIt()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        BackgroundDocument.Open(Shell(VSConstants.S_OK, Frame()), Path);

        Assert.Equal(["OpenDocumentViaProject " + Path, "ShowNoActivate"], calls);
    }

    [Fact]
    public async Task ReportsAFileThatCannotBeOpened()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();

        Assert.ThrowsAny<COMException>(() => BackgroundDocument.Open(Shell(VSConstants.E_FAIL, null), Path));
        Assert.Throws<InvalidOperationException>(() => BackgroundDocument.Open(Shell(VSConstants.S_OK, null), Path));
    }

    private IVsWindowFrame Frame() => Fake<IVsWindowFrame>.Create((method, _) =>
    {
        calls.Add(method.Name);
        return VSConstants.S_OK;
    });

    private IVsUIShellOpenDocument Shell(int result, IVsWindowFrame? frame) =>
        Fake<IVsUIShellOpenDocument>.Create((method, arguments) =>
        {
            calls.Add(method.Name + " " + arguments[0]);
            arguments[arguments.Length - 1] = frame;
            return result;
        });

    /// <summary>A Visual Studio interface whose every call goes to one function.</summary>
    private sealed class Fake<T>(Func<MethodBase, object?[], int> answer) : RealProxy(typeof(T))
    {
        public static T Create(Func<MethodBase, object?[], int> answer) => (T)new Fake<T>(answer).GetTransparentProxy();

        public override IMessage Invoke(IMessage message)
        {
            var call = (IMethodCallMessage)message;
            var arguments = (object?[])call.Args.Clone();
            var result = answer(call.MethodBase, arguments);
            return new ReturnMessage(result, arguments, arguments.Length, call.LogicalCallContext, call);
        }
    }
}
