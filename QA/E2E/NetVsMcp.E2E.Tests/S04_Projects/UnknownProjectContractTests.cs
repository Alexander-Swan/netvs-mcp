using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S04_Projects;

/// <summary>Calls that name a project the solution does not have. In the contract solution.</summary>
public sealed class UnknownProjectContractTests(RunFixture fixture) : QaSuite(fixture)
{
    private const string Unknown = "NoSuchProject";

    [QaCase("S04-C010", "Projects: an unknown project is the caller's mistake", Priority.P1, Fixture.Contracts,
        Tools = "build_project project_add_file project_add_reference project_dependencies project_info "
            + "project_remove_file project_remove_reference solution_remove_project startup_project_set")]
    public Task AnUnknownProjectIsTheCallersMistake() => Contract(async test =>
    {
        var file = test.PathOf("Program.cs");

        ToolCall[] calls =
        [
            new BuildProject(Unknown),
            new ProjectAddFile(Unknown, file),
            new ProjectAddReference(Unknown, "System.Xml", "assembly"),
            new ProjectDependencies(Unknown),
            new ProjectInfo(Unknown),
            new ProjectRemoveFile(Unknown, file),
            new ProjectRemoveReference(Unknown, "System.Xml", "assembly"),
            new SolutionRemoveProject(Unknown),
            new StartupProjectSet(Unknown),
        ];

        foreach (var call in calls)
        {
            var reply = await test.Try(call);

            test.Check(
                reply.Json.Get("metadata").GetString("error_code") == "invalid_request" && reply.Text.Contains(Unknown),
                $"{call.Tool} did not refuse the unknown project as an invalid request: {reply.Short()}");
        }
    });
}
