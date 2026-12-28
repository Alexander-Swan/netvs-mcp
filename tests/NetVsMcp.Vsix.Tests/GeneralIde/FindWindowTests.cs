using System;
using System.Threading.Tasks;
using EnvDTE;
using EnvDTE80;
using Microsoft.VisualStudio.Sdk.TestFramework;
using Microsoft.VisualStudio.Shell;
using NetVsMcp.Vsix.Capabilities.GeneralIde;
using NetVsMcp.Vsix.Tests.Debugging;
using Task = System.Threading.Tasks.Task;

namespace NetVsMcp.Vsix.Tests.GeneralIde;

[Collection(MockedVS.Collection)]
public sealed class FindWindowTests
{
    public FindWindowTests(GlobalServiceProvider services) => services.Reset();

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public async Task OnlyACallerThatNeedsTheWindowCreatesIt(bool open, int created)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        var creations = 0;
        var window = Fake<Window>(_ => null);
        var windows = Fake<EnvDTE.Windows>(name =>
        {
            if (name == "GetEnumerator") return Array.Empty<Window>().GetEnumerator();
            if (name != "Item") return null;
            creations++;
            return window;
        });
        var dte = Fake<DTE2>(name => name == "get_Windows" ? windows : null);

        var found = GeneralIdeCapabilityService.FindWindow(dte, "Bookmarks", null, open);

        Assert.Equal(created, creations);
        Assert.Equal(open, found is not null);
    }

    private static T Fake<T>(Func<string, object?> value) where T : class =>
        DebuggerIntegrationFixture.Proxy<T>.Create(call => value(call.MethodName) ?? throw new NotSupportedException(call.MethodName));
}
