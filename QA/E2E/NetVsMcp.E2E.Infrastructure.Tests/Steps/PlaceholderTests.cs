namespace NetVsMcp.E2E.Infrastructure.Tests.Steps;

public sealed class PlaceholderTests : OfflineRun
{
    [Fact]
    public void APlaceholderMayHoldAnother()
    {
        var test = new TestCase("S99-001", "FX-CONSOLE", Run);
        var expected = ReplyCheck.NormalizedSha256(File.ReadAllText(Run.Files.PathOf(test.Resolve("${fx.messyFile}"))));
        Assert.Equal($"@nsha:text != {expected}", test.Resolve("@nsha:text != ${nsha:file:${fx.messyFile}}"));
        Assert.Equal(expected, test.ResolveValue("${nsha:file:${fx.messyFile}}"));
        test.Values["seen"] = "a\r\nb";
        Assert.Equal($"{ReplyCheck.NormalizedSha256("a\nb")} a\r\nb", test.Resolve("${nsha:seen} ${seen}"));
    }

    /// <summary>The step that failed live, with the file as it is on disk and as it is after formatting.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ANestedPlaceholderIsCompared(bool formatted)
    {
        Studio.Answer("document_read", _ =>
            (true, Json.Write(new { text = File.ReadAllText(Run.Files.PathOf("QaConsole/Messy.cs"))
                + (formatted ? "// formatted" : "") })));

        var failure = await RunCaseAsync(test => test.Call(
            "document_read",
            new { path = "${fx.messyFile}" },
            check: ["ok", "@nsha:text != ${nsha:file:${fx.messyFile}}"]));

        Assert.Equal(formatted, failure is null);

        Assert.Equal(
            "QaConsole/Messy.cs",
            Studio.Received.Last(request => request.Tool == "document_read").Arguments.GetString("path"));
    }

    [Theory]
    [InlineData("${fx.messyFile", "does not end")]
    [InlineData("a ${nsha:file:${fx.messyFile}", "does not end")]
    [InlineData("${fx.noSuchValue}", "${fx.noSuchValue} has no value")]
    [InlineData("${nsha:file:${fx.noSuchValue}}", "${fx.noSuchValue} has no value")]
    public void AnUnresolvedPlaceholderIsNamed(string text, string message)
    {
        var test = new TestCase("S99-001", "FX-CONSOLE", Run);
        Assert.Contains(message, Assert.Throws<StepFailedException>(() => test.Resolve(text)).Message);
        Assert.Contains(message, Assert.Throws<StepFailedException>(() => test.ResolveValue(text)).Message);

        Assert.Contains(
            "was not resolved",
            Assert.Throws<StepFailedException>(() => Run.Files.PathOf("${fx.messyFile")).Message);

        Assert.Contains(
            "was not resolved",
            Assert.Throws<StepFailedException>(() => Run.Evidence.PathOf("${run.root}/x")).Message);
    }
}
