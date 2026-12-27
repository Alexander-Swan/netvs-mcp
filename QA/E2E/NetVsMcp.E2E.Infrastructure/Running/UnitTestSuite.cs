using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Infrastructure.Running;

/// <summary>What several test classes of this area need.</summary>
public abstract class UnitTestSuite(RunFixture fixture) : QaSuite(fixture)
{
    private protected const string Passing = "FixtureTests.PassingCase";
    private protected const string Failing = "FixtureTests.IntentionalFailure";

    /// <summary>
    /// A folder of the case's own next to the solution folder, so that its files are no part of the solution's
    /// projects.
    /// </summary>
    private protected static string Folder(ContractSteps test) =>
        Directory.CreateDirectory(test.Run.Files.PathOf($"ContractTests/{test.Group}")).FullName;

    /// <summary>Copies the test project and adds it to the solution.</summary>
    private protected static async Task<string> AddProject(ContractSteps test, string name)
    {
        var folder = Folder(test);
        var projectPath = Path.Combine(folder, name + ".csproj");
        File.Copy(test.PathOf("Assets/Tests/AutomationTests.csproj"), projectPath);
        File.Copy(test.PathOf("Assets/Tests/FixtureTests.cs"), Path.Combine(folder, "FixtureTests.cs"));

        if (name == "ExplorerTests")
        {
            await File.WriteAllTextAsync(Path.Combine(folder, "SlowTests.cs"), """
                using System.Threading.Tasks;
                using Xunit;
                public class SlowTests
                {
                    [Fact] public async Task SlowCase() => await Task.Delay(30000);
                }
                """);
        }

        await test.Ok(new SolutionAddProject(projectPath));
        // Otherwise closing the solution after the case asks whether to save it.
        await test.Ok(new ExecuteCommand("File.SaveAll"));

        return folder;
    }

    /// <summary>The test host stops once in its own code before the test runs.</summary>
    private protected static bool IsHostEntry(object? pause) =>
        FramesOf(pause, "Microsoft.VisualStudio.TestPlatform.Execution.DebuggerBreakpoint.") > 0;

    private protected static int FramesOf(
        object? pause,
        string function) =>
        pause.Get("callStack").Items("frames").Count(frame => frame.GetString("function")!.Contains(function));
}
