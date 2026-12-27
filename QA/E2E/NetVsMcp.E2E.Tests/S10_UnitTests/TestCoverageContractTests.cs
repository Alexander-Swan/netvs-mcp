using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S10_UnitTests;

/// <summary>Coverage runs and their files. In the contract solution.</summary>
public sealed class TestCoverageContractTests(RunFixture fixture) : UnitTestSuite(fixture)
{
    [QaCase("S10-C006", "Coverage: retained run identity exact line hits and bounded file evidence",
        Priority.P0, Fixture.Contracts,
        Tools = "build_project errors_list solution_add_project solution_remove_project test_coverage_file "
            + "test_coverage_results test_coverage_run")]
    public Task RetainedRunIdentityExactLineHitsAndBoundedFileEvidence() => Contract(async test =>
    {
        const string Source = """
            public static class CoverageSubject
            {
                public static int Value(int input)
                {
                    if (input > 0)
                        return 73; // COVERED_BRANCH
                    return 0; // UNCOVERED_BRANCH
                }
            }
            """;

        var folder = Folder(test);
        var library = Path.Combine(folder, "CoverageLibrary");
        Directory.CreateDirectory(library);

        await File.WriteAllTextAsync(
            Path.Combine(folder, "FixtureTests.cs"),
            "using Xunit; public class CoverageTest { "
                + "[Fact] public void Pass() { Assert.Equal(73, CoverageSubject.Value(1)); } }");

        await File.WriteAllTextAsync(Path.Combine(library, "CoverageSubject.cs"), Source);

        await File.WriteAllTextAsync(
            Path.Combine(library, "CoverageLibrary.csproj"),
            """<Project Sdk="Microsoft.NET.Sdk">"""
                + "<PropertyGroup><TargetFramework>net10.0</TargetFramework>"
                + "<DebugType>portable</DebugType></PropertyGroup></Project>");

        var tests = Path.Combine(folder, "CoverageTests.csproj");

        await File.WriteAllTextAsync(
            tests,
            (await SharedFile.ReadAllTextAsync(test.PathOf("Assets/Tests/AutomationTests.csproj"))).Replace(
                "</Project>",
                """<ItemGroup><Compile Remove="CoverageLibrary/**/*.cs" />"""
                    + """<ProjectReference Include="CoverageLibrary/CoverageLibrary.csproj" />"""
                    + "</ItemGroup></Project>"));

        // Visual Studio restores a new project in the background, and the build must not race it.
        var restore = await ProcessRunner.RunAsync("dotnet", ["restore", tests, "--verbosity", "quiet"]);

        test.Check(
            restore.ExitCode == 0,
            $"Coverage fixture restore failed; see coverage-restore.log. {restore.Output}");

        await test.Ok(new SolutionAddProject(Path.Combine(library, "CoverageLibrary.csproj")));
        await test.Ok(new SolutionAddProject(tests));
        await test.Ok(new ExecuteCommand("File.SaveAll"));

        var build = await test.Ok(new BuildProject("CoverageTests", waitForBuildToFinish: true));
        test.Check(build.GetInteger("lastBuildInfo") == 0, "Coverage fixture did not build.");

        var run = await test.Ok(new TestCoverageRun("CoverageTests"));
        var runId = run.RequiredText("runId");

        test.Check(
            run.GetString("outcome") == "completed"
                && run.GetInteger("runnerExitCode") == 0
                && runId is { Length: > 0 },
            "Coverage run did not complete with a retained identity.");

        var totals = run.Get("coverage");

        test.Check(
            totals.GetString("outcome") == "collected"
                && totals.GetInteger("covered") > 0
                && totals.GetInteger("total") > totals.GetInteger("covered"),
            "Expected both covered and uncovered production lines.");

        var retained = await test.Ok(new TestCoverageResults(runId, maxFiles: 50));
        test.Check(retained.GetString("runId") == runId, "Retained coverage changed run identity.");

        var files = retained.Get("coverage").Items("files")
            .Where(file => file.GetString("path")!.EndsWith("CoverageSubject.cs"))
            .ToArray();

        test.Check(files.Length == 1, "Coverage did not identify the controlled production file.");
        var path = files[0].RequiredText("path");
        var lines = await test.Ok(new TestCoverageFile(runId, path, maxLines: 50));
        long? Hits(string marker) => lines.Get("lines").GetInteger($"{LineOf(Source, marker)}");

        test.Check(lines.GetString("runId") == runId
            && Hits("// COVERED_BRANCH") > 0
            && Hits("// UNCOVERED_BRANCH") == 0, "Exact branch line hits were lost or came from another run.");

        var bounded = await test.Ok(new TestCoverageFile(runId, path, maxLines: 1));

        test.Check(
            bounded.Get("lines") is Dictionary<string, object?> { Count: 1 } && bounded.GetString("runId") == runId,
            "Bounded line evidence exceeded its budget or changed run.");

        var again = await test.Ok(new TestCoverageResults(runId, maxFiles: 50));

        test.Check(
            JsonValue.AreEqual(again.Get("coverage"), retained.Get("coverage")),
            "Coverage inspection mutated retained evidence.");
    });
}
