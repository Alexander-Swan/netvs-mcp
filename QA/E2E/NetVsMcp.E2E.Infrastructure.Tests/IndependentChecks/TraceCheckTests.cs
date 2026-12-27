namespace NetVsMcp.E2E.Infrastructure.Tests.IndependentChecks;

/// <summary>Collected records, compared with the records of a program that really runs.</summary>
public sealed class TraceCheckTests : IndependentCheckRun
{
    [Fact]
    public async Task ClearingOneGroupKeepsTheOther()
    {
        var points = Json.Write(new[] { new { groupName = "s99-001-e2e" }, new { groupName = "s99-001-e2e-other" } });

        async Task Steps(TestCase test, int kept)
        {
            using var program = new StandIn(test, Write, visits: 5);

            Studio.Answer("breakpoint_list", points);
            Studio.Answer("tracepoint_data_clear", """{"removed":5}""");

            Studio.Answer(
                "tracepoint_data",
                action =>
                    (true, action.GetString("groupName") == test.Group
                        ? program.Reply(0, test.Group)
                        : program.Reply(kept, test.Group + "-other")));

            await Ok(test, "tracepoint_data_clear", new { groupName = test.Group });
            await Ok(test, "tracepoint_data", new { groupName = test.Group + "-other" });
            Studio.Answer("tracepoint_data", program.Reply(0, "", next: 105));
            await Ok(test, "tracepoint_data_clear", new { all = true });
            await Ok(test, "tracepoint_data");
            Studio.Answer("breakpoint_list", "[]");
        }

        await Accepts(test => Steps(test, 5), typeof(ScopedClearCheck));
        Studio.Answer("breakpoint_list", "[]");

        await Rejects("not those of the visits", async test =>
        {
            try
            {
                await Steps(test, 4);
            }
            finally
            {
                Studio.Answer("breakpoint_list", "[]");
            }
        }, typeof(ScopedClearCheck));
    }

    [Fact]
    public async Task RecordsOutliveTheProgramUnchanged()
    {
        async Task Steps(TestCase test, string messageAfterEnd, bool ends = true)
        {
            Studio.Answer("tracepoint_data", """{"records":[],"nextSequence":7}""");
            await Ok(test, "tracepoint_data");
            using var program = new StandIn(test, Write, visits: 10);
            Studio.Answer("tracepoint_data", program.Reply(10, test.Group));
            await Ok(test, "tracepoint_data");

            if (ends)
            {
                program.Dispose();
            }

            Studio.Answer(
                "tracepoint_data",
                program.Reply(10, test.Group).Replace("\"location\":\"x\"", messageAfterEnd));

            await Ok(test, "tracepoint_data");
        }

        // Without the open program its location may read differently.
        await Accepts(test => Steps(test, "\"location\":\"y\""), typeof(RecordLifetimeCheck));

        await Rejects(
            "changed the records",
            test => Steps(test, "\"location\":\"x\",\"note\":1"),
            typeof(RecordLifetimeCheck));

        await Rejects(
            "still runs",
            test => Steps(test, "\"location\":\"x\"", ends: false),
            typeof(RecordLifetimeCheck));
    }

    [Theory]
    [InlineData("{12/31/2026 11:59:58 PM +03:00}", null, true)]
    [InlineData("", "the process has exited", true)]
    [InlineData("", null, false)]
    [InlineData("{12/31/2026}", null, false)]
    public async Task TheExitLineNeedsTheFullValueOrAnError(string message, string? evaluationError, bool accepted)
    {
        async Task Steps(TestCase test)
        {
            using var program = new StandIn(test, Write, visits: 1, exits: true);
            program.Dispose();

            Studio.Answer(
                "tracepoint_data",
                Json.Write(
                    new { records = new[] { new
                    {
                        message,
                        evaluationError,
                        processId = program.Id,
                        threadId = 9,
                        groupName = test.Group,
                        sequence = 1
                    } } }));

            await Ok(test, "tracepoint_data");
        }

        if (accepted)
        {
            await Accepts(Steps, typeof(ExitLineRecordCheck));
        }
        else
        {
            await Rejects("the record says", Steps, typeof(ExitLineRecordCheck));
        }
    }

    [Fact]
    public async Task ReopeningMayNotRenumberRecords()
    {
        async Task Steps(TestCase test, int first)
        {
            using var program = new StandIn(test, Write, visits: 5);
            program.Dispose();
            Studio.Answer("tracepoint_data", program.Reply(5, test.Group));
            await Ok(test, "solution_close");
            Studio.Answer("tracepoint_data", program.Reply(5, test.Group, first));
            await Ok(test, "tracepoint_data");
        }

        await Accepts(test => Steps(test, 100), typeof(RecordsAcrossReopenCheck));
        await Rejects("reopening changed the records", test => Steps(test, 1), typeof(RecordsAcrossReopenCheck));
    }

    /// <summary>A real process in place of QaTp, with the record file QaTp would have written.</summary>
    private sealed class StandIn : IDisposable
    {
        private readonly Process _process;

        public StandIn(TestCase test, Action<string, object[]> write, int visits, bool exits = false)
        {
            _process =
                Process.Start(
                    new ProcessStartInfo("cmd.exe", "/d /c pause")
                    {
                        CreateNoWindow = true,
                        RedirectStandardInput = true
                    })!;

            Id = _process.Id;
            test.Values["processId"] = (long)Id;
            var rows = new List<object> { new { kind = "start", pid = Id } };

            for (var i = 0; i < visits; i++)
            {
                rows.Add(new { kind = "visit", i, token = $"t{i}", osTid = 9 });
                rows.Add(new { kind = "visit2", i, token = $"t{i}" });
            }

            rows.Add(new { kind = "batch-end" });

            if (exits)
            {
                rows.Add(new { kind = "exit" });
            }

            write($"QaTp/oracle-P1-{Id}.jsonl", [.. rows]);
        }

        public int Id { get; }

        public string Reply(int records, string group, int first = 100, int next = 200) => Json.Write(new
        {
            records = Enumerable.Range(0, records).Select(i =>
                new
                {
                    message = $"{i}",
                    processId = Id,
                    threadId = 9,
                    groupName = group,
                    sequence = first + i,
                    location = "x"
                }),
            nextSequence = next,
        });

        public void Dispose()
        {
            if (_process.HasExited)
            {
                return;
            }

            _process.Kill();
            _process.WaitForExit(5_000);
        }
    }
}
