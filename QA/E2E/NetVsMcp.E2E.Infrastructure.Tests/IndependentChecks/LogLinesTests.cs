namespace NetVsMcp.E2E.Infrastructure.Tests.IndependentChecks;

/// <summary>How the check of <c>vs_get_logs</c> finds a returned line in the log file.</summary>
public sealed class LogLinesTests
{
    private const string Info = """{"tool":"a","level":"Info"}""";
    private const string Error = """{"tool":"b","level":"Error"}""";
    private static readonly string[] File = [Info, Error];

    [Theory]
    [InlineData("}", true, Error)]
    [InlineData("\"level\":\"Error\"}", true, Error)]
    [InlineData("\"level\":\"Info\"}", true, Info)]
    [InlineData(Info, true, Info)]
    [InlineData(Error, false, Error)]
    [InlineData("}", false, null)]
    [InlineData("not in the file", true, null)]
    public void ACutLineIsFoundByItsEnd(string line, bool mayBeCut, string? expected) =>
        Assert.Equal(expected, LogLinesCheck.FindInFile(File, line, mayBeCut));

    [Fact]
    public void OnlyWarningsAndWorseAreSevere()
    {
        Assert.True(LogLinesCheck.IsSevere(Error));
        Assert.False(LogLinesCheck.IsSevere(Info));
    }
}
