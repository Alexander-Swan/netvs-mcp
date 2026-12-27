using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S10_UnitTests;

/// <summary>Visual Studio's own Test Explorer.</summary>
public sealed class TestExplorerTests(RunFixture fixture) : UnitTestSuite(fixture)
{
    /// <summary>
    /// Native discovery with no cases says so and how to recover, instead of reporting completed; after a build it
    /// finds the cases.
    /// </summary>
    /// <remarks>Verified by: Response outcome and message.</remarks>
    [QaCase("REG-023", "Native discovery with no cases", Priority.P0, Fixture.Tests,
        Tools = "build_project test_discover", VerifiedBy = typeof(RecordedFactsCheck), Suite = "S10")]
    public Task NativeDiscoveryWithNoCases() => Run(async test =>
    {
        await test.Step(
            "prepare a separate unbuilt copy: prepare_fixtures.py --run-root <evidence folder>/unbuilt; never build "
                + "it. Close the current solution in the owned VS and open <evidence "
                + "folder>/unbuilt/fixtures/QaFull.slnx; wait for the solution load",
            () => test.Session.OpenUnbuiltCopy());

        await test.Call(
            new TestDiscover("${fx.testsProject}", backend: "test-explorer"),
            expect: "success with outcome noTests (not completed), no cases, and the message names the project and "
                + "says to build it with build_project, then retry",
            check: ["ok", "outcome == noTests", "$text ~ ${fx.testsProject}", "$text ~ build_project"]);

        await test.Call(
            new BuildProject("${fx.testsProject}", waitForBuildToFinish: true),
            expect: "succeeded",
            check: ["ok", "outcome == completed", "lastBuildInfo == 0"]);

        await test.Step(
            "call test_discover (backend test-explorer) again until it returns cases, at most 60 s: IDE discovery can "
                + "lag the build",
            () => test.Session.TestsAppear(seconds: 60));

        await test.Call(
            new TestDiscover("${fx.testsProject}", backend: "test-explorer"),
            expect: "outcome completed; cases for all 5 test methods (including ${fx.testName}), each with a testId "
                + "and fullyQualifiedName",
            check:
            [
                "ok",
                "outcome == completed",
                "#tests >= 5",
                "tests.all*.testId exists",
                "tests.all*.fullyQualifiedName exists",
                "$text ~ ${fx.testName}"
            ]);

        await test.Step(
            "close the unbuilt copy and reopen the run's normal QaFull.slnx",
            () => test.Session.ReopenMainSolution());
    });
}
