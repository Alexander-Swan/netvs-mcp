using System;
using System.Collections;
using System.Threading.Tasks;
using EnvDTE;
using EnvDTE80;
using Microsoft.VisualStudio.Sdk.TestFramework;
using Microsoft.VisualStudio.Shell;
using NetVsMcp.Vsix.Capabilities.Debugging.Execution;
using Task = System.Threading.Tasks.Task;

namespace NetVsMcp.Vsix.Tests.Debugging;

[Collection(MockedVS.Collection)]
public sealed class StartupExecutableTests
{
    private const string UniqueName = @"App\App.csproj";

    public StartupExecutableTests(GlobalServiceProvider services) => services.Reset();

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public async Task TheStartupProjectIsFoundInsideSolutionFolders(int folderDepth)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        var project = App();
        for (var depth = 0; depth < folderDepth; depth++)
            project = Folder(project);

        var executables = NonDebugLaunchObserver.StartupExecutables(Ide(Other(), project));

        Assert.Equal(@"D:\App\bin\Debug\App.exe", Assert.Single(executables));
    }

    [Fact]
    public async Task AStartupProjectThatIsNotInTheSolutionHasNoExecutable()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();

        Assert.Empty(NonDebugLaunchObserver.StartupExecutables(Ide(Other())));
    }

    private static DTE Ide(params Project[] topLevel)
    {
        // As in Visual Studio, Item knows only the top-level projects.
        var projects = DebuggerIntegrationFixture.Proxy<EnvDTE.Projects>.Create(call => call.MethodName switch
        {
            "GetEnumerator" => topLevel.GetEnumerator(),
            "Item" => Array.Find(topLevel, project =>
            {
                ThreadHelper.ThrowIfNotOnUIThread();
                return project.Kind != ProjectKinds.vsProjectKindSolutionFolder && project.UniqueName == (string)call.Args[0];
            }) ?? throw new ArgumentException("No such project."),
            _ => throw new NotSupportedException(call.MethodName)
        });
        var build = Fake<SolutionBuild>(("get_StartupProjects", new object[] { UniqueName }));
        var solution = Fake<Solution>(("get_SolutionBuild", build), ("get_Projects", projects));
        return Fake<DTE>(("get_Solution", solution));
    }

    private static Project App()
    {
        var configuration = Fake<Configuration>(("get_Properties", Values(("OutputPath", @"bin\Debug\"))));
        return Fake<Project>(
            ("get_Kind", "{9A19103F-16F7-4668-BE54-9A1E7A4F7556}"),
            ("get_UniqueName", UniqueName),
            ("get_FullName", @"D:\App\App.csproj"),
            ("get_Properties", Values(("OutputFileName", "App.dll"))),
            ("get_ConfigurationManager", Fake<ConfigurationManager>(("get_ActiveConfiguration", configuration))));
    }

    private static Project Other() =>
        Fake<Project>(("get_Kind", "{9A19103F-16F7-4668-BE54-9A1E7A4F7556}"), ("get_UniqueName", @"Other\Other.csproj"));

    private static Project Folder(Project content)
    {
        ProjectItem[] items = [Fake<ProjectItem>(("get_SubProject", null)), Fake<ProjectItem>(("get_SubProject", content))];
        return Fake<Project>(
            ("get_Kind", ProjectKinds.vsProjectKindSolutionFolder),
            ("get_ProjectItems", DebuggerIntegrationFixture.Proxy<ProjectItems>.Create(_ => items.GetEnumerator())));
    }

    private static Properties Values((string Name, string Value) known) =>
        DebuggerIntegrationFixture.Proxy<Properties>.Create(call => (string)call.Args[0] == known.Name
            ? Fake<Property>(("get_Value", known.Value))
            : throw new ArgumentException("No such property."));

    private static T Fake<T>(params (string Member, object? Value)[] members) where T : class =>
        DebuggerIntegrationFixture.Proxy<T>.Create(call =>
        {
            foreach (var (member, value) in members)
                if (member == call.MethodName) return value;
            throw new NotSupportedException(call.MethodName);
        });
}
