using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S03_Status;

/// <summary>The common form of the replies. In the contract solution.</summary>
public sealed class ReplyFormTests(RunFixture fixture) : QaSuite(fixture)
{
    [QaCase("S03-C002", "Replies: solution and task tools name their success and value", Priority.P2, Fixture.Contracts,
        Tools = "solution_close solution_open startup_project_set task_list_add")]
    public Task SolutionAndTaskToolsNameTheirSuccessAndValue() => Contract(async test =>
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

            test.Check(
                reply.Json.Get("success") is true && reply.Json.Get("value") is not null,
                $"{call.Tool} replies with success and value: {reply.Short()}");
        }
    });
}
