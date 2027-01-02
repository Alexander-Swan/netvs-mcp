using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S11_Debugger;

/// <summary>Debugging code that awaits tasks. In the contract solution.</summary>
public sealed class AsyncContractTests(RunFixture fixture) : QaSuite(fixture)
{
    private const string Exception = "System.InvalidOperationException";

    private const string Source = """
        using System;
        using System.Threading.Tasks;
        internal static class Program
        {
            static async Task Main()
            {
                int value = 1;
                value = await AddAsync(value); // STOP
                value = await AddAsync(value); // NEXT
                try { await FailAsync(); }
                catch (InvalidOperationException) { value = -1; }
                Console.WriteLine(value); // LAST
            }
            static async Task<int> AddAsync(int number)
            {
                await Task.Delay(50);
                return number + 10; // INNER
            }
            static async Task FailAsync()
            {
                await Task.Delay(50);
                throw new InvalidOperationException("Failed after await"); // THROW
            }
        }
        """;

    [QaCase("S11-C022", "Debugging across an await", Priority.P0, Fixture.Contracts,
        Tools = "breakpoint_set build_solution debug_continue debug_evaluate debug_exception debug_get_callstack "
            + "debug_start debug_step debug_wait_for_break document_write exception_settings_set")]
    public Task DebuggingAcrossAnAwait() => Contract(async test =>
    {
        var path = test.PathOf("Program.cs");
        await test.Write(path, Source, save: true);
        await test.Build("The program with an await did not build.");
        await test.Ok(new BreakpointSet(path, LineOf(Source, "// STOP"), groupName: test.Group));
        await test.Ok(new DebugStart());
        await test.WaitForBreak(seconds: 60);

        // The step ends on the same thread or another, but always after the awaited task.
        await test.Ok(new DebugStep("over"));
        await IsAt(test, "// NEXT", "value", "11");

        await test.Ok(new BreakpointSet(path, LineOf(Source, "// INNER"), groupName: test.Group));
        await test.Ok(new DebugContinue());
        await IsAt(test, "// INNER", "number", "11");

        // The frames are those of the thread. The awaiting method is not on it, and the reply does not name it.
        var frames = (await test.Ok(new DebugGetCallstack(maxFrames: 30))).Items("frames");

        test.Check(
            frames.Count > 2
                && frames[0].GetString("function")!.EndsWith("AddAsync")
                && frames[1].GetString("function") == "[Resuming Async Method]",
            $"The call stack does not show a method that goes on after an await: {Json.Write(frames)}");

        await test.Ok(new ExceptionSettingsSet(Exception, breakOnThrown: true));
        await test.Ok(new DebugContinue());
        var pause = await test.WaitForBreak();
        test.Check(pause.GetString("breakReason") == "exception", $"The throw did not stop: {Json.Write(pause)}");

        var evidence =
            await test.Ok(new DebugException(pause.RequiredText("stopId"), pause.RequiredNumber("generation")));

        test.Check(
            evidence.Get("exception").GetString("message") == "Failed after await"
                && evidence.Get("location").GetString("location")!
                    .StartsWith($"Program.cs:{LineOf(Source, "// THROW")}:"),
            $"The exception of the awaited task has other details: {Json.Write(evidence)}");

        await test.Ok(new BreakpointSet(path, LineOf(Source, "// LAST"), groupName: test.Group));
        await test.Ok(new DebugContinue());
        await test.WaitForBreak();

        // The exception may stop a second time where the awaiting method receives it.
        if ((await Location(test)).Contains($":{LineOf(Source, "// LAST")}:") is false)
        {
            await test.Ok(new DebugContinue());
            await test.WaitForBreak();
        }

        await IsAt(test, "// LAST", "value", "-1");
    });

    private static async Task<string> Location(ContractSteps test) =>
        Json.Write((await test.Ok(new DebugGetCallstack())).Items("frames")[0]);

    private static async Task IsAt(ContractSteps test, string marker, string variable, string expected)
    {
        var location = await Location(test);

        test.Check(
            location.Contains($"Program.cs:{LineOf(Source, marker)}:"),
            $"The program is not at {marker}: {location}");

        var value = (await test.Ok(new DebugEvaluate(variable))).Get("expression").Get(variable);
        test.Check(Shows(value, expected), $"{variable} is {JsonValue.Text(value)} at {marker}, not {expected}.");
    }
}
