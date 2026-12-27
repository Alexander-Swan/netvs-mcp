using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S08_Ide;

/// <summary>Git in a folder with very many new files. In the contract solution.</summary>
public sealed class GitContractTests(RunFixture fixture) : QaSuite(fixture)
{
    private const int NewFiles = 20_000;

    [QaCase("S08-C002", "Git: very many new files do not cost the answer", Priority.P2, Fixture.Contracts,
        Tools = "git_context")]
    public Task VeryManyNewFilesDoNotCostTheAnswer() => Contract(async test =>
    {
        // Outside the fixture, whose files are compared after every test.
        var folder = Path.Combine(test.Run.Evidence.Root, "many-files");
        Directory.CreateDirectory(folder);

        try
        {
            var created = await ProcessRunner.RunAsync("git", ["init", "-q"], folder, TimeSpan.FromSeconds(20));
            test.Check(created.ExitCode == 0, "The repository was not created.");

            foreach (var number in Enumerable.Range(0, NewFiles))
            {
                var part = Path.Combine(folder, $"part{number / 200}");

                if (number % 200 == 0)
                {
                    Directory.CreateDirectory(part);
                }

                await File.WriteAllTextAsync(Path.Combine(part, $"{number}.txt"), "");
            }

            var reply = await test.Try(new GitContext(folder, maxFiles: 10));
            test.Check(reply.Succeeded, $"The repository was not described: {reply.Short()}");
            test.Check(reply.Text.Contains("part0"), $"No new file is listed: {reply.Short()}");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    });
}
