using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S06_Editing;

/// <summary>Sorting imports while Visual Studio is still busy with the solution. In the main solution.</summary>
public sealed class OrganizeImportsTests(RunFixture fixture) : QaSuite(fixture)
{
    [QaCase("S06-011", "Imports organized right after a solution opened are saved as reported", Priority.P1,
        Fixture.Console, Tools = "format_and_organize solution_close solution_open")]
    public Task ImportsOrganizedRightAfterASolutionOpenedAreSaved() => Contract(async test =>
    {
        const string Messy = """
            using System.Threading;
            using System.Text;
            using System;

            namespace QaConsole
            {
                internal static class QaImports
                {
                    internal static readonly StringBuilder Text = new(Environment.MachineName);
                }
            }
            """;

        var path = test.Run.Files.PathOf(@"QaConsole\QaImports.cs");

        for (var round = 1; round <= 3; round++)
        {
            await test.Ok(new SolutionClose());
            await File.WriteAllTextAsync(path, Messy);
            await test.Ok(new SolutionOpen(test.Run.Files.MainSolution));

            var reply = await test.Try(new FormatAndOrganize(path, saveAfterCleanup: true));
            var saved = await SharedFile.ReadAllTextAsync(path);

            // The project imports System and System.Threading itself, which Visual Studio knows once it is loaded.
            var isOrganized = saved.StartsWith("using System.Text;") && Regex.Count(saved, "using ") == 1;

            test.Check(
                isOrganized || !reply.Succeeded,
                $"Round {round}: the call succeeded, but the file starts with {saved[..60]}");
        }
    });
}
