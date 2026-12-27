using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S09_Packages;

/// <summary>NuGet packages and project edits that must survive them.</summary>
public sealed class PackageTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>Search hits the configured feed; list matches the project file.</summary>
    /// <remarks>Verified by: The project files.</remarks>
    [QaCase("S09-001", "NuGet search and list", Priority.P1, Fixture.Console, Tools = "nuget_list nuget_search",
        VerifiedBy = typeof(PackageListCheck))]
    public Task NuGetSearchAndList() => Run(async test =>
    {
        await test.Call(
            new NugetSearch("Newtonsoft.Json", maxResults: 5),
            expect: "package with versions",
            check:
            [
                "ok",
                """..packages has {"id":"Newtonsoft.Json"}""",
                "#..packages <= 5",
                @"..packages.all*.version =~ ^\d+\."
            ]);

        await test.Call(
            new NugetList("${fx.consoleProject}"),
            expect: "the project references no package",
            check: ["ok", "#..packages == 0"]);

        await test.Call(
            new NugetList("QaTests"),
            expect: "the packages of the test project with their versions",
            check: ["ok"]);
    });

    /// <summary>The project file reflects each step and is restored at the end; no silent revert.</summary>
    /// <remarks>Verified by: Read .csproj after each step.</remarks>
    [QaCase("S09-002", "Install, update, uninstall a pinned package", Priority.P0, Fixture.Console,
        Tools = "nuget_install nuget_uninstall nuget_update package_restore",
        VerifiedBy = typeof(PackageReferencesCheck))]
    public Task InstallUpdateUninstallAPinnedPackage() => Run(async test =>
    {
        await test.Call(
            new NugetInstall("${fx.consoleProject}", "Humanizer.Core", "2.14.1"),
            expect: "installed",
            check: ["ok", "..message ~ install completed for Humanizer.Core"]);

        await test.Call(
            new NugetUpdate("${fx.consoleProject}", "Humanizer.Core", "3.0.1"),
            expect: "updated",
            check: ["ok", "..message ~ update completed for Humanizer.Core"]);

        await test.Call(
            new NugetUninstall("${fx.consoleProject}", "Humanizer.Core"),
            expect: "removed",
            check: ["ok", "..message ~ uninstall completed for Humanizer.Core"]);

        await test.Call(
            new PackageRestore("${fx.consoleProject}"),
            expect: "restored",
            check: ["ok", "$ == true"]);
    });

    /// <summary>Nothing is written to the project.</summary>
    [QaCase("S09-003", "Unknown package and offline restore", Priority.P1, Fixture.Console, Tools = "nuget_install")]
    public Task UnknownPackageAndOfflineRestore() => Run(async test =>
    {
        await test.Call(
            new NugetInstall("${fx.consoleProject}", "No.Such.Package.QA"),
            expect: "rejected",
            check: ["err", "$text ~ No.Such.Package.QA", "$text ~ failed"]);
    });

    /// <summary>The .csproj reflects each step; warnings-as-errors build has no VSTHRD010.</summary>
    /// <remarks>Verified by: Disk XML after each step.</remarks>
    [QaCase("REG-009", "Project edits are not reverted", Priority.P0, Fixture.Console,
        Tools = "nuget_install nuget_uninstall nuget_update", VerifiedBy = typeof(PackageReferencesCheck),
        Suite = "S09")]
    public Task ProjectEditsAreNotReverted() => Run(async test =>
    {
        await test.Call(
            new NugetInstall("${fx.consoleProject}", "Humanizer.Core", "2.14.1"),
            check: ["ok"]);

        await test.Call(
            new NugetUpdate("${fx.consoleProject}", "Humanizer.Core", "3.0.1"),
            check: ["ok"]);

        await test.Call(
            new NugetUninstall("${fx.consoleProject}", "Humanizer.Core"),
            check: ["ok"]);
    });
}
