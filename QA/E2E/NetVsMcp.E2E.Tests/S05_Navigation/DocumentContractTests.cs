using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S05_Navigation;

/// <summary>Opening and reading documents. In the contract solution.</summary>
public sealed class DocumentContractTests(RunFixture fixture) : QaSuite(fixture)
{
    [QaCase("S05-C001", "Current contracts: paged live document", Priority.P0, Fixture.Contracts,
        Tools = "document_read document_write")]
    public Task PagedLiveDocument() => Contract(async test =>
    {
        var source = "// " + new string('x', 70_000) + "\r\nclass Example {}";
        await test.Write(Scratch, source);
        var first = await test.Ok(new DocumentRead(Scratch));

        test.Check(
            first.GetString("text")!.Length <= 65_536 && first.GetInteger("nextColumn") > 1,
            "Expected a bounded first page with a same-line continuation.");

        var rest = await test.Ok(
            new DocumentRead(
                Scratch,
                startLine: first.RequiredNumber("nextLine"),
                startColumn: first.RequiredNumber("nextColumn")));

        test.Check(
            first.GetString("text") + rest.GetString("text") == source,
            "Paged document reconstruction changed the live buffer text.");
    });

    [QaCase("S05-C002", "Documents: ranged reads use unsaved buffers and report metadata",
        Priority.P0, Fixture.Contracts,
        Tools = "document_read document_write")]
    public Task RangedReadsUseUnsavedBuffersAndReportMetadata() => Contract(async test =>
    {
        var baseline = await test.Reset();
        const string Text = "// first\r\n// unsaved\r\n// last";
        await test.Write(Scratch, Text);
        var read = await test.Ok(new DocumentRead(Scratch, startLine: 2, lineCount: 1));

        test.Check(read.GetString("text") == "// unsaved\r\n"
            && read.GetString("source") == "live", "Range did not read the unsaved buffer.");

        test.Check(
            read.GetInteger("startLine") == 2
                && read.GetInteger("lineCount") == 1
                && read.GetInteger("totalLines") == 3
                && read.IsTrue("truncated"),
            "Range metadata is incorrect.");

        var full = await test.Ok(new DocumentRead(Scratch));

        test.Check(
            full.GetString("text") == Text && !full.IsTrue("truncated"),
            "Default read no longer returns the complete document.");

        var tail = await test.Ok(new DocumentRead(Scratch, startLine: 3, lineCount: 100));

        test.Check(tail.GetString("text") == "// last"
            && tail.GetInteger("lineCount") == 1, "Range was not clamped at EOF.");

        foreach (var range in new object[]
        {
            new { startLine = 0 },
            new { lineCount = 0 },
            new { startLine = -1 },
            new { lineCount = -1 }
        })
        {
            await test.Refused(
                new DocumentRead(Scratch).With(range),
                "must be greater than zero",
                "Invalid line range was accepted.");
        }

        test.Check(
            await SharedFile.ReadAllTextAsync(test.PathOf(Scratch)) == baseline,
            "Unsaved range test changed disk.");
    });
}
