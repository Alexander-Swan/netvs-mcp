using NetVsMcp.E2E.Infrastructure.Tools;
using System.Runtime.CompilerServices;

namespace NetVsMcp.E2E.Tests.S20_Agents;

/// <summary>How different agents work with the tools.</summary>
public sealed class AgentWorkflowTests(RunFixture fixture) : AgentSuite(fixture)
{
    /// <summary>Deterministic end state; repeated three times with the long option.</summary>
    /// <remarks>Verified by: Per-step assertions of the referenced suites.</remarks>
    [QaCase(
        "S20-001",
        "Guided beginner: discover, preview, approve, build, test, debug, clean up",
        Priority.P1,
        Fixture.Full)]
    public Task GuidedBeginnerDiscoverPreviewApproveBuildTestDebugCleanUp() => InRounds(async (test, _) =>
    {
        foreach (var id in new[]
        {
            "S01-002",
            "S01-003",
            "S04-001",
            "S06-003",
            "S07-001",
            "S10-001",
            "S11-001",
            "SMK-015"
        })
        {
            await RunCase(test, id);
        }
    });

    /// <summary>Deterministic end state; repeated three times with the long option.</summary>
    /// <remarks>Verified by: Per-step assertions of the referenced suites.</remarks>
    [QaCase("S20-002", "Expert concise calls with defaults, then explicit routes", Priority.P1, Fixture.Full)]
    public Task ExpertConciseCallsWithDefaultsThenExplicitRoutes() => InRounds(async (test, _) =>
    {
        // With one session no call needs a route.
        await test.Run.CloseSecondInstanceAsync();

        await RunCase(test, "S02-001", (test, steps) =>
        {
            test.Client.AddRoute = false;

            return steps(test);
        });

        await RunCase(test, "S05-001");

        try
        {
            await RunCase(test, "S02-007");
        }
        finally
        {
            await test.Run.CloseSecondInstanceAsync();
        }

        await test.Run.Cleanup.RunAsync(test.Group);
    });

    /// <summary>Deterministic end state; repeated three times with the long option.</summary>
    /// <remarks>Verified by: Per-step assertions of the referenced suites.</remarks>
    [QaCase("S20-003", "Chatty inspection: tiny pages and frequent status calls", Priority.P1, Fixture.Full)]
    public Task ChattyInspectionTinyPagesAndFrequentStatusCalls() => InRounds(async (test, _) =>
    {
        var statusCalls = 0;

        foreach (var id in new[] { "S11-001", "S11-002", "S11-003", "S06-003" })
        {
            await RunCase(test, id, (test, steps) =>
            {
                test.AfterCall = async tool =>
                {
                    foreach (var status in new[] { "debug_status", "vs_get_status" })
                    {
                        var reply = await test.Client.CallAsync(status);

                        statusCalls++;

                        if (!reply.Succeeded)
                        {
                            throw new StepFailedException($"{status} after {tool}: {reply.Short()}");
                        }
                    }
                };

                return steps(test);
            });
        }

        test.Check(statusCalls > 40, $"{statusCalls} status calls ran between the steps.");

        var read = 0;

        await RunCase(test, "S14-E02", (test, steps) =>
        {
            test.BeforeStep = async (_, step) =>
            {
                if (step.Tool == "tracepoint_data" && read == 0)
                {
                    read = await ReadOneByOne(test);
                }
            };

            return steps(test);
        });

        test.Check(read == 600, $"{read} records were read one at a time.");
    });

    /// <summary>Deterministic end state; repeated three times with the long option.</summary>
    /// <remarks>Verified by: Per-step assertions of the referenced suites.</remarks>
    [QaCase("S20-004", "Bulk work: eval-many, large files, 500-record pages", Priority.P1, Fixture.Full)]
    public Task BulkWorkEvalManyLargeFiles500RecordPages() => InRounds(async (test, _) =>
    {
        const int Expressions = 200;
        var evaluated = 0;

        await RunCase(test, "S12-002", (test, steps) =>
        {
            test.BeforeStep = async (number, _) =>
            {
                if (number != 7)
                {
                    return;
                }

                var reply = (await test.Client.ReadAsync(new DebugEvalMany(
                    Enumerable.Range(0, Expressions)
                        .Select(index => $"counter + {index}")
                        .ToArray(),
                    30_000,
                    expectedStopId: test.Values.RequiredText("stopId"),
                    expectedGeneration: test.Values.RequiredNumber("generation")))).Get("results");

                evaluated =
                    Enumerable.Range(0, Expressions).Count(index =>
                        ContractSteps.Shows(reply.Get($"counter + {index}"), $"{index}"));
            };

            return steps(test);
        });

        test.Check(
            evaluated == Expressions,
            $"{evaluated} of {Expressions} expressions in one call have the right value.");

        foreach (var id in new[] { "S05-DT01", "S14-E02", "S14-B07" })
        {
            await RunCase(test, id);
        }
    });

    private static async Task<int> ReadOneByOne(TestCase test)
    {
        List<string?> messages = [];
        long after = 0;

        while (true)
        {
            var page = await test.Client.ReadAsync(
                new TracepointData(afterSequence: after, maxRecords: 1, groupName: test.Group));

            if (page.Items("records") is not [var record]
                || page.GetInteger("nextSequence") is not { } next
                || next <= after)
            {
                throw new StepFailedException($"After {messages.Count} records a page of one was "
                    + $"{JsonValue.Text(page)}");
            }

            messages.Add(record.GetString("message"));
            after = next;

            if (!page.IsTrue("hasMore"))
            {
                break;
            }
        }

        return messages.SequenceEqual(Enumerable.Range(0, 600).Select(i => $"{i}"))
            ? messages.Count
            : throw new StepFailedException($"{messages.Count} records, not 0 to 599 in order.");
    }
}
