using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Infrastructure.Steps;

/// <summary>Drives QaTp or QaVb through its gate file. The program's records say what really ran.</summary>
internal sealed class GateSteps(TestCase test)
{
    private string Gate => test.Fixture == "FX-VB" ? "${fx.vbGate}" : "${fx.gate}";

    private string RecordFiles => test.Fixture == "FX-VB" ? "${fx.vbOracleGlob}" : "${fx.oracleGlob}";

    public Task Create() =>
        test.Step(
            $"create {Gate} if it is missing (an existing one is fine: lines present at startup are ignored)",
            CreateFile);

    public Task WaitReady() =>
        test.Step(
            $"wait (max 30 s) for a new `ready` record in {RecordFiles} (written after the gate's existing lines are "
                + "counted; never append a command before it); "
                + "for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records "
                    + "of this PID count from here on",
            Ready);

    /// <summary>Sends a command and waits for the batch it starts.</summary>
    public Task Run(string command) =>
        test.Step(
            $"append the line `{command}` to {Gate}; wait (max 60 s) until {RecordFiles} has the matching new "
                + "`batch-end` record; "
                + "keep this batch's `batch-begin`/`batch-end` counters and its visit tokens",
            async () =>
            {
                test.Batches.Add(await test.Program.RunAsync(test.ProcessId, command));

                return Observation.Done;
            });

    public Task Exit() =>
        test.Step(
            $"append `exit` to {Gate}; wait for the `exit` record in {RecordFiles} and for the process to end",
            EndProgram);

    // --- actions of steps that only one or two cases have

    public Task<Observation> CreateFile()
    {
        test.Program.CreateGate();

        return Task.FromResult(Observation.Done);
    }

    public async Task<Observation> Ready()
    {
        test.Values["processId"] = await test.Program.WaitReadyAsync();

        return Observation.Done;
    }

    public async Task<Observation> ReadyThenSend(string command)
    {
        await Ready();
        await test.Program.SendWithoutWaitingAsync(test.ProcessId, command);

        return Observation.Done;
    }

    public async Task<Observation> EndProgram()
    {
        await test.Program.RunAsync(test.ProcessId, "exit", until: "exit", TimeSpan.FromSeconds(180));
        await Wait.UntilAsync(() => test.Client.InDesignModeAsync(), TimeSpan.FromSeconds(10));

        return Observation.Done;
    }

    /// <summary>For a program that is paused, or that will stop before it finishes.</summary>
    public async Task<Observation> Send(params string[] commands)
    {
        await test.Program.SendWithoutWaitingAsync(test.ProcessId, commands);

        return Observation.Done;
    }

    public async Task<Observation> BatchEnds()
    {
        var batch = await test.Program.WaitForBatchAsync(test.ProcessId);

        return new Observation(new { visits = batch.Visits.Count, i = batch.Visits.Values("i") }, true);
    }

    private static ProcessIdentity RunningProgram(long pid) =>
        ProcessFacts.Find(pid) ?? throw new StepFailedException($"The debugged process {pid} is gone.");

    /// <summary>
    /// Each restart gives a new process and a higher generation. A restart is requested once and then followed to its
    /// end.
    /// </summary>
    public async Task<Observation> Restart(int times, string command)
    {
        var pids = new List<long> { test.ProcessId };
        var current = RunningProgram(test.ProcessId);
        var generation = test.Values.GetValueOrDefault("generation") as long? ?? 0;

        for (var number = 1; number <= times; number++)
        {
            test.Program.MarkKnown();
            var reply = await test.Client.CallAsync(new DebugRestart());
            var result = reply.Require($"restart {number}");

            if (result.Get("operation").GetString("operationId") is { } operation
                && result.Get("operation").GetString("status") == "running")
            {
                result = (await test.Client.WaitForOperationAsync(operation, [])).Value.Get("operation").Get("result");
            }

            if (result.GetInteger("generation") is not { } next || next <= generation)
            {
                throw new StepFailedException(
                    $"Restart {number}: generation {result.Get("generation")} after {generation}.");
            }

            generation = next;
            var pid = await test.Program.WaitReadyAsync(TimeSpan.FromSeconds(60));
            // Windows may give a new process the PID of an earlier one, so the start time decides.
            var started = RunningProgram(pid);

            if (started.StartTimeUtc <= current.StartTimeUtc || ProcessFacts.IsRunning(current))
            {
                throw new StepFailedException($"Restart {number}: process {pid} is not a new one, or {current.Id} "
                    + "still runs.");
            }

            current = started;
            pids.Add(pid);
            await test.Program.RunAsync(pid, command);
        }

        test.Values["restartedPids"] = pids.Cast<object?>().ToList();
        test.Values["processId"] = pids[^1];

        return new Observation(new { pids, generation }, true);
    }

    public async Task<Observation> StartOutsideDebugger()
    {
        test.Program.CreateGate();
        var program = await test.Run.Programs.StartAsync("QaTp", "P1");
        test.Values["processId"] = (long)program.Id;

        return new Observation(program.FirstRecord, true);
    }

    /// <summary>Changes the launch profile of the run's copy. Cleanup restores the file.</summary>
    public async Task<Observation> UseArguments(string arguments)
    {
        var path = test.Run.Files.PathOf("QaTp/Properties/launchSettings.json");
        var profiles = Json.ReadFile(path);
        ((Dictionary<string, object?>)profiles.Get("profiles").Get("QaTp")!)["commandLineArgs"] = arguments;
        await File.WriteAllTextAsync(path, Json.Write(profiles, indented: true));
        // Visual Studio picks the change up from disk.
        await Task.Delay(2_000);

        return Observation.Done;
    }

    public Task<Observation> CultureIs(string culture, string half)
    {
        var record = test.Program.Records(test.ProcessId).LastOrDefault(candidate => candidate.Is("culture"));

        return Task.FromResult(
            new Observation(record, record.GetString("culture") == culture && record.GetString("dbl") == half));
    }
}
