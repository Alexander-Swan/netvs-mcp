using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S13_Breakpoints;

/// <summary>Several breakpoints on one line. In the contract solution.</summary>
public sealed class SameLineContractTests(RunFixture fixture) : QaSuite(fixture)
{
    private const string Source = """
        using System;
        internal static class Program
        {
            static void Main()
            {
                int sum = 0; // FIRST
                for (int i = 0; i < 9; i++)
                {
                    sum += i; Console.WriteLine(sum); // STOP
                }
            }
        }
        """;

    [QaCase("S13-C006", "Breakpoints: another hit count makes another breakpoint", Priority.P1, Fixture.Contracts,
        Tools = "breakpoint_list breakpoint_set")]
    public Task AnotherHitCountMakesAnotherBreakpoint() => Contract(async test =>
    {
        var (path, line) = await PrepareAsync(test);
        await test.Ok(new BreakpointSet(path, line, hitCount: 2, hitCountType: "equals", groupName: test.Group));

        var second = await test.Try(
            new BreakpointSet(path, line, hitCount: 5, hitCountType: "equals", groupName: test.Group));

        test.Check(second.Succeeded, $"A breakpoint for the fifth hit was refused: {second.Short()}");

        var counts = (await test.Ok(new BreakpointList()))
            .Items()
            .Select(point => point.GetInteger("hitCount"))
            .Order();

        test.Check(counts.SequenceEqual([2, 5]), "The list does not have both hit counts.");
    });

    [QaCase("S13-C007", "Breakpoints: a dependent one needs a statement of its own", Priority.P1,
        Fixture.Contracts, Tools = "breakpoint_list breakpoint_set")]
    public Task ADependentBreakpointNeedsItsOwnStatement() => Contract(async test =>
    {
        var (path, line) = await PrepareAsync(test);

        var first = JsonValue.Text(
            await test.Ok(new BreakpointSet(path, LineOf(Source, "// FIRST"), groupName: test.Group)));

        await test.Ok(new BreakpointSet(path, line, groupName: test.Group));

        foreach (var condition in new[] { null, "true" })
        {
            var refused = await test.Try(new BreakpointSet(
                path,
                line,
                condition: condition,
                dependsOnBreakpointName: first,
                groupName: test.Group));

            test.Check(
                refused.ErrorCode == "invalid_request" && refused.Text.Contains("cannot share a statement"),
                $"The refusal does not give the reason: {refused.Short()}");
        }

        var column = Source.Split('\n')[line - 1].IndexOf("Console", StringComparison.Ordinal) + 1;

        var second = await test.Try(
            new BreakpointSet(path, line, column, dependsOnBreakpointName: first, groupName: test.Group));

        test.Check(second.Succeeded, $"One at another statement of the line was refused: {second.Short()}");
        test.Check((await test.Ok(new BreakpointList())).Items().Count == 3, "The list does not have all three.");
    });

    [QaCase("S13-C008", "Breakpoints: one at a later statement does not block the line", Priority.P1,
        Fixture.Contracts, Tools = "breakpoint_list breakpoint_set")]
    public Task ALaterStatementDoesNotBlockTheLine() => Contract(async test =>
    {
        var (path, line) = await PrepareAsync(test);
        var column = Source.Split('\n')[line - 1].IndexOf("Console", StringComparison.Ordinal) + 1;
        await test.Ok(new BreakpointSet(path, line, column, groupName: test.Group));

        var second = await test.Try(new BreakpointSet(path, line, groupName: test.Group));

        test.Check(second.Succeeded, $"A breakpoint at the start of the line was refused: {second.Short()}");
        test.Check((await test.Ok(new BreakpointList())).Items().Count == 2, "The list does not have both.");
    });

    [QaCase("S13-C009", "Breakpoints: a refused ambiguous name tells how to remove one of them", Priority.P2,
        Fixture.Contracts, Tools = "breakpoint_list breakpoint_remove breakpoint_set")]
    public Task AnAmbiguousNameTellsHowToGoOn() => Contract(async test =>
    {
        var (path, line) = await PrepareAsync(test);
        await test.Ok(new BreakpointSet(path, line, condition: "i == 2"));
        await test.Ok(new BreakpointSet(path, line, condition: "i == 5"));

        var points = (await test.Ok(new BreakpointList())).Items();
        test.Check(points.Count == 2, "The list does not have both conditions.");
        var name = points[0].GetString("name")!;
        var refused = await test.Try(new BreakpointRemove(name));

        // Cleanup removes a point by its name, which is ambiguous here.
        await test.Ok(new BreakpointRemove(documentPath: path, line: line));
        test.Check(!refused.Succeeded, "An ambiguous name was accepted.");

        test.Check(
            !refused.Text.Contains("breakpoint_group_remove"),
            $"The advice names the group tools, but these breakpoints have no group: {refused.Short(600)}");
    });

    [QaCase("S13-C010", "Breakpoints: the list has the hit count the user set in Visual Studio", Priority.P1,
        Fixture.Contracts,
        Tools = "breakpoint_list breakpoint_set editor_goto_line execute_command toolwindow_hide ui_click " +
            "ui_send_keys")]
    public Task TheListHasTheHitCountOfTheUser() => Contract(async test =>
    {
        RequireEnglish(test);
        var (path, line) = await PrepareAsync(test);
        var studio = $"{test.Run.Main.Identity.Id}";

        // A floating window of the extension lies above the main one and would take the keys.
        await test.Try(new ToolwindowHide("NetVsMcp"));
        await test.Ok(new BreakpointSet(path, line, hitCount: 2, hitCountType: "equals", groupName: test.Group));
        await test.Ok(new EditorGotoLine(path, line, 13));
        await test.Run.Main.ActivateAsync();
        await test.Ok(new ExecuteCommand("EditorContextMenus.CodeWindow.Breakpoint.BreakpointConditions"));
        await test.Ok(new UiClick("name=Hit Count", target: studio));
        await test.Ok(new UiSendKeys("^a7{ENTER}", target: studio));

        var changed = await test.WaitFor(
            "the hit count 7",
            async () => (await test.Ok(new BreakpointList())).Items().Single() is var point
                && point.GetInteger("hitCount") == 7
                ? point
                : null,
            seconds: 5);

        test.Check(changed is not null, "The list does not have the hit count that the user set.");
    });

    [QaCase("S13-C011", "Breakpoints: a dependency that cannot be read says why", Priority.P1, Fixture.Contracts,
        Tools = "breakpoint_list breakpoint_set")]
    public Task AnUnreadableDependencySaysWhy() => Contract(async test =>
    {
        var (path, line) = await PrepareAsync(test);
        var firstLine = LineOf(Source, "// FIRST");
        var first = JsonValue.Text(await test.Ok(new BreakpointSet(path, firstLine, groupName: test.Group)));
        await test.Ok(new BreakpointSet(path, line, dependsOnBreakpointName: first, groupName: test.Group));

        var readable = await DependentAsync(test);
        test.Check(readable.Get("dependencyEnforced") is true, "The dependency was not set.");
        test.Check(readable.GetString("dependencyError") is null, "A readable dependency has an error.");

        // Visual Studio names both after the line, so the link no longer leads to one breakpoint.
        await test.Ok(new BreakpointSet(path, firstLine, condition: "sum == 0", groupName: test.Group));

        var unreadable = await DependentAsync(test);
        test.Check(unreadable.Get("dependencyEnforced") is false, "The dependency is reported as readable.");
        test.Check(unreadable.GetString("dependsOnBreakpointName") == first, "The name of the first one is missing.");
        test.Check(
            !string.IsNullOrWhiteSpace(unreadable.GetString("dependencyError")),
            "The list does not say why the dependency cannot be read.");
    });

    [QaCase("S13-C012", "Breakpoints: a point merged with a prerequisite is refused", Priority.P1,
        Fixture.Contracts, Tools = "breakpoint_list breakpoint_set tracepoint_set")]
    public Task APointMergedWithAPrerequisiteIsRefused() => Contract(async test =>
    {
        var (path, line) = await PrepareAsync(test);
        var firstLine = LineOf(Source, "// FIRST");
        var first = JsonValue.Text(await test.Ok(new BreakpointSet(path, firstLine, groupName: test.Group)));
        await test.Ok(new BreakpointSet(path, line, dependsOnBreakpointName: first, groupName: test.Group));

        var refused = await test.Try(new TracepointSet(path, firstLine, "sum={sum}", groupName: test.Group));

        test.Check(
            refused.ErrorCode == "invalid_request" && refused.Text.Contains("already has a breakpoint"),
            $"The refusal does not give the reason: {refused.Short()}");

        var points = (await test.Ok(new BreakpointList())).Items().ToList();
        test.Check(points.Count == 2, "The refused point was added.");
        test.Check(points.All(point => point.GetString("actionMessage") is null or ""), "The first one was changed.");
    });

    private static async Task<object?> DependentAsync(ContractSteps test) =>
        (await test.Ok(new BreakpointList()))
            .Items()
            .Single(point => point.GetString("dependsOnBreakpointName") is not null);

    private static async Task<(string Path, int Line)> PrepareAsync(ContractSteps test)
    {
        var path = test.PathOf("Program.cs");
        await test.Write(path, Source, save: true);

        return (path, LineOf(Source, "// STOP"));
    }
}
