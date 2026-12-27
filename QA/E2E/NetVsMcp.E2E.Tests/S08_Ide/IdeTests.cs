using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S08_Ide;

/// <summary>Windows, commands, the task list and Git.</summary>
public sealed class IdeTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>Windows open/close as requested.</summary>
    /// <remarks>Verified by: window_list after each step.</remarks>
    [DependsOnLanguage]
    [QaCase("S08-001", "Window list and activation", Priority.P1, Fixture.Console,
        Tools = "toolwindow_hide toolwindow_show window_activate window_list", VerifiedBy = typeof(WindowStatesCheck))]
    public Task WindowListAndActivation() => Run(async test =>
    {
        await test.Call(
            new WindowList(includeObjectKind: true),
            expect: "captions and kinds",
            check:
            [
                "ok",
                "#$ >= 2",
                """$ has {"caption":"${run.solutionExplorer}","kind":"Tool"}""",
                @"$.all*.objectKind =~ ^\{"
            ]);

        await test.Call(
            new WindowActivate("Solution Explorer"),
            expect: "activated",
            check:
            [
                "ok",
                "..window.caption == ${run.solutionExplorer}",
                "..window.isActive == true"
            ]);

        await test.Call(
            new ToolwindowShow("Error List"),
            expect: "shown",
            check: ["ok", "..window.caption == ${run.errorList}", "..window.isVisible == true"]);

        await test.Call(
            new ToolwindowHide("Error List"),
            expect: "hidden",
            check: ["ok", "..window.caption == ${run.errorList}", "..window.isVisible == false"]);

        await test.Call(
            new ToolwindowShow(objectKind: "{34E76E81-EE4A-11D0-AE2E-00A0C90FFFC3}"),
            expect: "shown by kind",
            check:
            [
                "ok",
                "..window.caption == ${run.outputWindow}",
                "..window.isVisible == true"
            ]);
    });

    /// <summary>Valid commands run; unknown ones fail clearly.</summary>
    [QaCase("S08-002", "Execute command", Priority.P1, Fixture.Console, Tools = "execute_command")]
    public Task ExecuteCommand() => Run(async test =>
    {
        await test.Call(
            new ExecuteCommand("View.SolutionExplorer"),
            expect: "executed",
            check: ["ok", "..commandName == View.SolutionExplorer"]);

        await test.Call(
            new ExecuteCommand("No.Such.Command"),
            expect: "rejected",
            check: ["err", "$text ~ No.Such.Command", "$text ~ not found"]);
    });

    /// <summary>Only the test task changes.</summary>
    /// <remarks>Verified by: task_list_get before/after.</remarks>
    [QaCase("S08-003", "Task list add, check, remove by live index", Priority.P1, Fixture.Console,
        Tools = "task_list_add task_list_get task_list_remove task_list_set_checked",
        VerifiedBy = typeof(TaskListCheck))]
    public Task TaskListAddCheckRemoveByLiveIndex() => Run(async test =>
    {
        await test.Call(
            new TaskListAdd("QA task", "high"),
            expect: "added",
            check: ["ok"]);

        await test.Call(
            new TaskListGet(includeUserTasks: true),
            expect: "index of QA task",
            check:
            [
                "ok",
                """..items has {"description":"QA task","priority":"High","isUserTask":true,"checked":false}"""
            ],
            capture: ["index"]);

        await test.Call(
            new TaskListSetChecked("${index}", @checked: true),
            expect: "checked",
            check: ["ok"]);

        await test.Call(
            new TaskListRemove("${index}"),
            expect: "removed",
            check: ["ok"]);
    });

    /// <summary>Matches git status of the fixture root.</summary>
    /// <remarks>Verified by: git status --short.</remarks>
    [QaCase("S08-004", "Git context", Priority.P1, Fixture.Console,
        Tools = "git_context", VerifiedBy = typeof(GitStatusCheck))]
    public Task GitContext() => Run(async test =>
    {
        await test.Call(
            new GitContext(maxFiles: 50),
            expect: "branch and changed files",
            check: ["ok", "..supported == true", "..rootPath exists", "..changedFiles exists", "..branch exists"]);
    });
}
