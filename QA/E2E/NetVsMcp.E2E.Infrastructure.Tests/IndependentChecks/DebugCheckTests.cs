namespace NetVsMcp.E2E.Infrastructure.Tests.IndependentChecks;

/// <summary>Stops and values, compared with what the program wrote.</summary>
public sealed class DebugCheckTests : IndependentCheckRun
{
    [Fact]
    public async Task TheLoadedProgramWasCompiledFromTheFile()
    {
        Task Steps(TestCase test)
        {
            ConsoleRuns(1);

            return Ok(test, "debug_source_evidence");
        }

        var checksum = FixtureFiles.Hash(Run.Files.PathOf(ProgramFile)).ToUpperInvariant();
        Studio.Answer("debug_source_evidence", Json.Write(new { expectedChecksums = new[] { checksum } }));

        await Accepts(Steps, typeof(LoadedSourceCheck));
        Studio.Answer("debug_source_evidence", Json.Write(new { expectedChecksums = new[] { new string('0', 64) } }));
        await Rejects("another source file", Steps, typeof(LoadedSourceCheck));
    }

    [Fact]
    public async Task AnExceptionStopComesAfterTheLoopAndBeforeTheCatch()
    {
        Task Steps(TestCase test, int visits, params object[] more)
        {
            ConsoleRuns(visits, more);

            return Ok(test, "debug_exception");
        }

        await Accepts(test => Steps(test, 20), typeof(ExceptionStopCheck));
        await Rejects("between its loop and its catch", test => Steps(test, 19), typeof(ExceptionStopCheck));

        await Rejects(
            "between its loop and its catch",
            test => Steps(test, 20, new { kind = "caught" }),
            typeof(ExceptionStopCheck));
    }

    [Fact]
    public async Task RecordsFromBeforeTheCaseDoNotCount()
    {
        ConsoleRuns(20);

        await Rejects(
            "between its loop and its catch",
            test => Ok(test, "debug_exception"),
            typeof(ExceptionStopCheck));
    }

    [Fact]
    public async Task TheProgramItselfUsesTheValueThatWasSet()
    {
        Task Steps(TestCase test, int visits)
        {
            ConsoleRuns(visits);

            return Ok(test, "debug_stop");
        }

        await Accepts(test => Steps(test, 1), typeof(ImmediateValueCheck));

        await Rejects("the first visit", test =>
        {
            Write(
                "QaConsole/oracle-console.jsonl",
                new { kind = "start", pid = 71 },
                new { kind = "visit", i = 0, counter = 0 });

            return Ok(test, "debug_stop");
        }, typeof(ImmediateValueCheck));
    }

    [Fact]
    public async Task ADependentStopMatchesTheIterationsTheProgramMade()
    {
        Studio.Answer("debug_evaluate", """{"expression":{"i":"3"}}""");

        Task Steps(TestCase test, int visits)
        {
            ConsoleRuns(visits);

            return Ok(test, "debug_evaluate");
        }

        await Accepts(test => Steps(test, 3), typeof(DependentStopCheck));
        await Rejects("stopped at i = 3", test => Steps(test, 5), typeof(DependentStopCheck));
    }

    [Fact]
    public async Task PointListAndGroupListAgree()
    {
        // The case's own reads come first; the empty lists after them let the cleanup pass.
        Studio.AnswerInTurn("breakpoint_list", (true, """[{"name":"a"}]"""), (true, "[]"));
        Studio.AnswerInTurn("breakpoint_group_list", (true, """{"g":[{"name":"a"}]}"""), (true, "{}"));
        await Accepts(test => Ok(test, "breakpoint_group_enable"), typeof(PointGroupsCheck));
        Studio.AnswerInTurn("breakpoint_list", (true, """[{"name":"a"}]"""), (true, "[]"));
        await Rejects("1 points, but", test => Ok(test, "breakpoint_group_enable"), typeof(PointGroupsCheck));
    }

    [Fact]
    public async Task AWaitingToolLeavesTheProgramIdle()
    {
        Task Steps(TestCase test, bool visits)
        {
            var program = Environment.ProcessId;
            test.Values["processId"] = (long)program;
            var file = $"QaTp/oracle-P1-{program}.jsonl";
            Write(file, new { kind = "start", pid = program }, new { kind = "ready", pid = program });

            Studio.Answer("debug_wait_for_break", _ =>
            {
                if (visits)
                {
                    Write(file, new { kind = "visit", i = 0 });
                }

                return (true, "{}");
            });

            return Ok(test, "debug_wait_for_break");
        }

        await Accepts(test => Steps(test, visits: false), typeof(IdleWhileWaitingCheck));
        await Rejects("1 visits during the wait", test => Steps(test, visits: true), typeof(IdleWhileWaitingCheck));
    }
}
