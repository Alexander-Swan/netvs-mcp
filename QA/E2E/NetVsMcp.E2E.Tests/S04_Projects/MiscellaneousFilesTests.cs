using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S04_Projects;

/// <summary>A file outside every project, open in the editor. In the main solution.</summary>
public sealed class MiscellaneousFilesTests(RunFixture fixture) : QaSuite(fixture)
{
    [QaCase("S04-C011", "Projects: a file outside every project adds none", Priority.P2, Fixture.Full,
        Tools = "document_close document_open project_list")]
    public Task AFileOutsideEveryProjectAddsNone() => Contract(async test =>
    {
        var before = await test.Ok(new ProjectList());
        var file = test.Run.Files.PathOf("QaOutside.txt");
        await File.WriteAllTextAsync(file, "outside");

        await test.Ok(new DocumentOpen(file));
        var listed = await test.Reply("project_list", new { });
        await test.Ok(new DocumentClose(file, "Discard"));

        test.Check(
            !listed.Text.Contains("Miscellaneous"),
            $"project_list has no Miscellaneous Files: {listed.Short(2_000)}");

        test.Check(
            listed.Value.Items().Count() == before.Items().Count(),
            "project_list has as many projects as before.");
    });
}
