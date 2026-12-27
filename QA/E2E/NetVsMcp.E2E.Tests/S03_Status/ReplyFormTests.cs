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

        var wrapped = new List<string>();

        foreach (var call in calls)
        {
            var reply = await test.Try(call);
            test.Check(reply.Succeeded, $"{call.Tool} works: {reply.Short()}");

            if (reply.Json is Dictionary<string, object?> map && map.ContainsKey("success"))
            {
                wrapped.Add(call.Tool);
            }
        }

        test.Check(
            wrapped.Count == 0,
            "The server says that results have no wrapper, but these have one: " + string.Join(", ", wrapped));
    });
}
