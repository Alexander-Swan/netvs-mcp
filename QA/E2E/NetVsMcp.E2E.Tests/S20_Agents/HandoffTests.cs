using NetVsMcp.E2E.Infrastructure.Tools;
using System.Runtime.CompilerServices;

namespace NetVsMcp.E2E.Tests.S20_Agents;

/// <summary>An investigation survives a new router.</summary>
public sealed class HandoffTests(RunFixture fixture) : AgentSuite(fixture)
{
    /// <summary>Deterministic end state; repeated three times with the long option.</summary>
    /// <remarks>Verified by: Per-step assertions of the referenced suites.</remarks>
    [QaCase("S20-007", "Stateful investigation survives a router-only handoff", Priority.P1, Fixture.Full)]
    public Task StatefulInvestigationSurvivesARouterOnlyHandoff() => InRounds(async (test, _) =>
    {
        string[] watches = ["counter", "items.Count"];

        var (documentPath, groupName) = ((string)test.Fx("program"), test.Group);
        var router = new RouterSteps(test);

        await test.Run.EnsureSecondInstanceAsync(openCopyInMain: false);

        try
        {
            test.Check(
                await router.RouterProcessAsync() == router.MainId,
                "The investigated instance starts as the router.");

            await test.Ok(new StartupProjectSet(test.FixtureText("consoleProject")));
            await test.Ok(new BreakpointSet(documentPath, test.FixtureLine("debugLine"), groupName: groupName));
            await test.Ok(new TracepointSet(documentPath, test.FixtureLine("debugLine2"), "{i}", groupName: groupName));
            // Only the newest events are retained, so read from here on.
            var start = await test.Ok(new VsEvents());

            await test.Ok(new DebugStart());
            await test.WaitForBreak(60);

            for (var i = 0; i < 3; i++)
            {
                await test.Ok(new DebugContinue());
                await test.WaitForBreak(60);
            }

            await test.Ok(new EditorInsert(OtherDocument, line: 1, column: 1, "unsaved\n"));
            await test.Ok(new EditPreview("insert", "QaConsole/Data/CrlfBom.txt", "pending\n", line: 1, column: 1));

            foreach (var expression in watches)
            {
                await test.Ok(new WatchAdd(expression));
            }

            var before = await Investigation(test, start);
            var status = before["status"];

            test.Check(
                status.GetString("mode") == "dbgBreakMode"
                    && ((string)before["unsaved"]!).StartsWith("unsaved\n")
                    && before["pending"].Items().Count == 1,
                "The investigation has a pause, an unsaved and a pending edit.");

            test.Check(
                before["history"].Items().Select(record => record.GetString("message")).SequenceEqual(["0", "1", "2"])
                    && before["events"].Items().Count > 0,
                "The investigation has tracepoint records and events.");

            foreach (var target in new[] { test.Run.Second!.SessionId, test.SessionId })
            {
                await router.HandOff(target);
                var after = await Investigation(test, start);

                foreach (var (what, value) in before)
                {
                    // Events may be added, but none may be lost.
                    var same = what == "events"
                        ? after[what].Items().Take(value.Items().Count).SequenceEqual(value.Items())
                        : JsonValue.AreEqual(after[what], value);

                    test.Check(same, $"The {what} did not change when {target} became the router.");
                }
            }

            test.Check(
                !(await SharedFile.ReadAllTextAsync(test.Run.Files.PathOf(OtherDocument))).Contains("unsaved"),
                "The unsaved edit did not reach the disk.");

            foreach (var expression in watches)
            {
                await test.Ok(new WatchRemove(expression));
            }

            var left = await test.Ok(new WatchList());

            test.Check(
                (left.Get("watches") ?? left) is null
                    or Dictionary<string, object?> { Count: 0 }
                    or List<object?> { Count: 0 },
                "No watch is left.");
        }
        finally
        {
            await test.Client.Connection.ResetAsync();
            await test.Run.Cleanup.RunAsync(test.Group);
            await router.EndAsync();
        }
    });

    /// <summary>Everything an investigation consists of.</summary>
    private static async Task<Dictionary<string, object?>> Investigation(ContractSteps test, object? start)
    {
        var events =
            await test.Ok(new VsEvents(start.RequiredText("epoch"), start.RequiredNumber("watermark"), maxItems: 1000));

        test.Check(!events.IsTrue("requiresReconciliation"), "The event list has no gap.");
        var status = await test.Ok(new DebugStatus());

        return new()
        {
            ["status"] = new[] { "mode", "stopId", "generation", "executionSequence", "breakReason" }.ToDictionary(
                key => key,
                key => status.Get(key)),
            ["unsaved"] = await test.Text(OtherDocument),
            ["pending"] = await test.Ok(new EditListPending()),
            ["watches"] = await test.Ok(new WatchList()),
            ["history"] = (await test.Ok(new TracepointData(groupName: test.Group))).Get("records"),
            ["epoch"] = events.Get("epoch"),
            ["events"] = events.Items("events").Values("sequence"),
        };
    }
}
