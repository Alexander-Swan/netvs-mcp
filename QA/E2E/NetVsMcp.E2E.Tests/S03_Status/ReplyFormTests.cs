using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S03_Status;

/// <summary>The common form of the replies. In the contract solution.</summary>
public sealed class ReplyFormTests(RunFixture fixture) : QaSuite(fixture)
{
    [QaCase("S03-C002", "Replies: no success and value wrapper around a result", Priority.P2, Fixture.Contracts,
        Tools = "solution_close solution_open startup_project_set task_list_add")]
    public Task NoWrapperAroundAResult() => Contract(async test =>
    {
        ToolCall[] calls =
        [
            new StartupProjectSet("LiveFixture"),
            new TaskListAdd("QA reply form"),
            new SolutionClose(),
            new SolutionOpen(test.PathOf("LiveFixture.slnx")),
        ];

        foreach (var call in calls)
        {
            var reply = await test.Try(call);
            test.Check(reply.Succeeded, $"{call.Tool} works: {reply.Short()}");

            var expected = call.Tool switch
            {
                "task_list_add" => reply.Json is "added",
                "solution_close" => reply.Json is "closed",
                "startup_project_set" => reply.Json.Items("projects").Count == 1,
                _ => reply.Json.GetString("name") == "LiveFixture",
            };

            test.Check(
                expected && reply.Json.Get("success") is null,
                $"{call.Tool} replies with the result itself: {reply.Short()}");
        }
    });
}
