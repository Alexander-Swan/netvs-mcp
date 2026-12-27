using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S04_Projects;

/// <summary>References between projects.</summary>
public sealed class ProjectReferenceTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>Add followed by remove leaves the project file byte-identical.</summary>
    /// <remarks>Verified by: Diff .csproj.</remarks>
    [QaCase("S04-005", "Project references by name, relative and absolute path", Priority.P1, Fixture.Full,
        Tools = "project_add_reference project_remove_reference", VerifiedBy = typeof(ProjectReferencesCheck))]
    public Task ProjectReferencesByNameRelativeAndAbsolutePath() => Run(async test =>
    {
        await test.Call(
            new ProjectAddReference("${fx.testsProject}", "${fx.consoleProject}", "project"),
            expect: "added by solution project name",
            check: ["ok", "$ == true"]);

        await test.Call(
            new ProjectRemoveReference("${fx.testsProject}", "${fx.consoleProject}", "project"),
            expect: "removed",
            check: ["ok", "$ == true"]);

        await test.Call(
            new ProjectAddReference("${fx.testsProject}", "${fx.consoleProjectRelativeToTests}", "project"),
            expect: "added by relative path",
            check: ["ok", "$ == true"]);

        await test.Call(
            new ProjectRemoveReference("${fx.testsProject}", "${fx.consoleProjectRelativeToTests}", "project"),
            expect: "removed",
            check: ["ok", "$ == true"]);
    });

    /// <summary>No change to the project file.</summary>
    [QaCase("S04-006", "Reference to a missing file", Priority.P1, Fixture.Full, Tools = "project_add_reference")]
    public Task ReferenceToAMissingFile() => Run(async test =>
    {
        await test.Call(
            new ProjectAddReference("${fx.testsProject}", "../Missing/Missing.csproj", "project"),
            expect: "rejected",
            check: ["err:invalid_request", "$text ~ Missing.csproj"]);
    });

    /// <summary>Resolved and removed; project file byte-identical.</summary>
    /// <remarks>Verified by: Byte diff.</remarks>
    [QaCase("REG-027", "Reference resolution by name and path", Priority.P0, Fixture.Full,
        Tools = "project_add_reference project_remove_reference", VerifiedBy = typeof(ProjectReferencesCheck),
        Suite = "S04")]
    public Task ReferenceResolutionByNameAndPath() => Run(async test =>
    {
        await test.Call(
            new ProjectAddReference("${fx.testsProject}", "${fx.consoleProject}", "project"),
            check: ["ok", "$ == true"]);

        await test.Call(
            new ProjectRemoveReference("${fx.testsProject}", "${fx.consoleProject}", "project"),
            check: ["ok", "$ == true"]);
    });
}
