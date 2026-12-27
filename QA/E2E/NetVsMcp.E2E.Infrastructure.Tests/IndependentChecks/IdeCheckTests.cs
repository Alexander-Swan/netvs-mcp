namespace NetVsMcp.E2E.Infrastructure.Tests.IndependentChecks;

/// <summary>Build events, windows and tasks.</summary>
public sealed class IdeCheckTests : IndependentCheckRun
{
    [Fact]
    public async Task ABuildGivesOneStartAndOneCompletion()
    {
        static object Event(string kind, int sequence, string operationId = "op-1") =>
            new { kind, sequence, operationId };

        async Task Steps(TestCase test)
        {
            await Ok(test, "build_solution");
            await Ok(test, "vs_events", new { epoch = "e", afterSequence = 1 });
        }

        void Publish(params object[] events) => Studio.Answer("vs_events", Json.Write(new { events }));

        Studio.Answer("build_status", Json.Write(new { state = "idle" }));
        Studio.Answer("build_solution", Json.Write(new { outcome = "completed", buildId = "op-1" }));
        Publish(Event("build.started", 2), Event("document.saved", 3, "op-0"), Event("build.completed", 4));
        await Accepts(Steps, typeof(BuildEventsCheck));

        Publish(Event("build.started", 2));
        await Rejects("Not one start and one completion", Steps, typeof(BuildEventsCheck));

        Publish(Event("build.started", 2), Event("build.completed", 4), Event("build.completed", 5));
        await Rejects("Not one start and one completion", Steps, typeof(BuildEventsCheck));

        Publish(Event("build.started", 4), Event("build.completed", 2));
        await Rejects("Events repeated or out of order", Steps, typeof(BuildEventsCheck));

        Publish(Event("build.started", 2), Event("document.saved", 2, "op-0"), Event("build.completed", 4));
        await Rejects("Events repeated or out of order", Steps, typeof(BuildEventsCheck));

        Publish(Event("build.started", 2, "op-2"), Event("build.completed", 4, "op-2"));
        await Rejects("another operation than the reply", Steps, typeof(BuildEventsCheck));

        Publish(Event("build.started", 2), Event("build.completed", 4, "op-2"));
        await Rejects("another operation than the reply", Steps, typeof(BuildEventsCheck));
    }

    [Fact]
    public async Task AWindowChangeShowsInTheWindowList()
    {
        Studio.Answer("window_activate", """{"window":{"caption":"Output","isActive":true}}""");
        Studio.Answer("window_list", """[{"caption":"Output","isActive":true}]""");
        await Accepts(test => Ok(test, "window_activate"), typeof(WindowStatesCheck));
        // The compact list leaves out isActive when it is false.
        Studio.Answer("window_list", """[{"caption":"Output"}]""");
        await Rejects("isActive", test => Ok(test, "window_activate"), typeof(WindowStatesCheck));
    }

    [Fact]
    public async Task ARemovedTaskIsGone()
    {
        static string Items(params string[] tasks) =>
            Json.Write(new { items = tasks.Select(description => new { description }) });

        async Task Steps(TestCase test)
        {
            await Ok(test, "task_list_add");
            await Ok(test, "task_list_remove");
        }

        Studio.AnswerInTurn(
            "task_list_get",
            (true, Items("other")),
            (true, Items("other", "QA task")),
            (true, Items("other")));

        await Accepts(Steps, typeof(TaskListCheck));
        Studio.AnswerInTurn("task_list_get", (true, Items("other")), (true, Items("other", "QA task")));
        await Rejects("not as before", Steps, typeof(TaskListCheck));
    }
}
