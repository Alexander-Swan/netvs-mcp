using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S05_Navigation;

/// <summary>Tools that need the loaded projects, asked right after a solution opened. In the main solution.</summary>
public sealed class EarlyAnswerTests(RunFixture fixture) : QaSuite(fixture)
{
    [QaCase("S05-012", "Diagnostics right after a solution opened are complete", Priority.P1, Fixture.Console,
        Tools = "document_diagnostics solution_close solution_open")]
    public Task DiagnosticsRightAfterASolutionOpenedAreComplete() => Contract(async test =>
    {
        var program = test.Run.Files.PathOf(test.FixtureText("program"));
        var source = await SharedFile.ReadAllTextAsync(program);
        await File.WriteAllTextAsync(program, source + "\r\ninternal sealed class QaEarly { Missing Value; }\r\n");

        await AskAsync(
            test,
            new DocumentDiagnostics(program),
            reply => reply.Text.Contains("CS0246") && Regex.Count(reply.Text, @"\bCS\d{4}\b") == 1);
    });

    [QaCase("S05-013", "Code actions right after a solution opened are offered", Priority.P1, Fixture.Console,
        Tools = "code_actions_list solution_close solution_open")]
    public Task CodeActionsRightAfterASolutionOpenedAreOffered() => Contract(async test =>
    {
        var file = test.Run.Files.PathOf(test.FixtureText("actionFile"));
        var call = new CodeActionsList(file, test.FixtureLine("actionLine"), test.FixtureLine("actionColumn"));

        // Visual Studio may offer more later, but this one comes from the syntax alone.
        await AskAsync(test, call, reply => reply.Text.Contains("Convert number"));
    });

    private static async Task AskAsync(ContractSteps test, ToolCall call, Func<ToolReply, bool> isComplete)
    {
        for (var round = 1; round <= 3; round++)
        {
            await test.Ok(new SolutionClose());
            await test.Ok(new SolutionOpen(test.Run.Files.MainSolution));
            var early = await test.Try(call);

            await test.WaitFor(
                "the complete answer",
                async () => await test.Try(call) is { Succeeded: true } reply && isComplete(reply) ? reply : null);

            test.Check(
                !early.Succeeded || isComplete(early),
                $"Round {round}: the first answer is neither complete nor an error: {early.Short()}");
        }
    }
}
