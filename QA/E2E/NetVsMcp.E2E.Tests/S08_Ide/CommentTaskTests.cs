using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S08_Ide;

/// <summary>Tasks that come from comments. In the contract solution.</summary>
public sealed class CommentTaskTests(RunFixture fixture) : QaSuite(fixture)
{
    [QaCase("S08-C003", "Task list: comment and user tasks name their priority alike", Priority.P2,
        Fixture.Contracts, Tools = "document_write task_list_add task_list_get")]
    public Task BothKindsNameTheirPriorityAlike() => Contract(async test =>
    {
        await test.Reset("// TODO: qa comment task\r\n" + ContractSteps.EmptyClass);
        await test.Ok(new TaskListAdd("QA user task", "medium"));

        async Task<string?> PriorityOf(string description) =>
            (await test.Ok(new TaskListGet(includeCommentTasks: true, includeUserTasks: true)))
                .Items("items")
                .FirstOrDefault(item => item.GetString("description")?.Contains(description) == true)
                .GetString("priority");

        var comment = await test.WaitFor("the comment task", () => PriorityOf("qa comment task"), seconds: 30);
        var user = await PriorityOf("QA user task");

        test.Check(comment == user, $"A comment task has the priority '{comment}', a user task '{user}'.");
    });
}
