using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S10_UnitTests;

/// <summary>A test project for two frameworks. In the contract solution.</summary>
public sealed class MultiTargetContractTests(RunFixture fixture) : UnitTestSuite(fixture)
{
    private const string Project = """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFrameworks>net10.0;net472</TargetFrameworks>
            <IsTestProject>true</IsTestProject>
            <IsPackable>false</IsPackable>
          </PropertyGroup>
          <ItemGroup>
            <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.14.1" />
            <PackageReference Include="xunit" Version="2.9.3" />
            <PackageReference Include="xunit.runner.visualstudio" Version="3.1.4" />
          </ItemGroup>
        </Project>
        """;

    private const string Source = """
        using System;
        using Xunit;
        public class TargetTests
        {
            [Fact]
            public void OnBoth()
            {
                int major = Environment.Version.Major;
                Assert.True(major > 0); // STOP
            }
        #if NETFRAMEWORK
            [Fact]
            public void OnlyOnNetFramework() => Assert.Equal(4, Environment.Version.Major);
        #endif
        }
        """;

    [QaCase("S10-C007", "Testing: a run has the results of every framework of a project", Priority.P1,
        Fixture.Contracts, Tools = "solution_add_project test_results_page test_run_and_get_results",
        SlowBecause = "It restores and builds a test project for two frameworks.")]
    public Task ARunHasTheResultsOfEveryFramework() => Contract(async test =>
    {
        await AddTargetTests(test);
        var run = await test.Ok(new TestRunAndGetResults("TargetTests"));

        test.Check(
            run.GetString("outcome") == "completed" && run.GetInteger("totalResults") == 3,
            $"Not every test ran on each of its frameworks: {Json.Write(run)}");

        var names = (await test.Ok(new TestResultsPage(run.RequiredText("runId"), 0, maxItems: 10)))
            .Items("results")
            .Select(result => result.GetString("name")!)
            .ToArray();

        test.Check(
            names.Count(name => name.EndsWith("OnBoth")) == 2
                && names.Count(name => name.EndsWith("OnlyOnNetFramework")) == 1,
            $"The results are those of {string.Join(", ", names)}.");
    });

    /// <summary>Adds the test project to the solution and returns the path of its source file.</summary>
    private static async Task<string> AddTargetTests(ContractSteps test)
    {
        var folder = Folder(test);
        var projectPath = Path.Combine(folder, "TargetTests.csproj");
        var testFile = Path.Combine(folder, "TargetTests.cs");
        await File.WriteAllTextAsync(projectPath, Project);
        await File.WriteAllTextAsync(testFile, Source);
        await test.Ok(new SolutionAddProject(projectPath));
        // Otherwise closing the solution after the case asks whether to save it.
        await test.Ok(new ExecuteCommand("File.SaveAll"));

        return testFile;
    }
}
