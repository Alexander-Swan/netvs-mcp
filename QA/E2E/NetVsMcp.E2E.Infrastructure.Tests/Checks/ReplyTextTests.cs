namespace NetVsMcp.E2E.Infrastructure.Tests.Checks;

/// <summary>Checks of the raw text find names in any language.</summary>
public sealed class ReplyTextTests
{
    private const string Reply = """{"error":"\u0027Shared.cs, \u0441\u0442\u0440\u043E\u043A\u0430 6\u0027"}""";

    [Theory]
    [InlineData("$text ~ Shared.cs, строка 6", true)]
    [InlineData("$text ~ Shared.cs, строка 7", false)]
    [InlineData("$text !~ строка", false)]
    [InlineData(@"$text ~ \u0027Shared", true)]
    public void EscapedLettersAreReadAsLetters(string check, bool holds) =>
        Assert.Equal(holds, ReplyCheck.Evaluate([check], succeeded: false, Reply).Count == 0);

    /// <summary>A backslash of the value itself, as in a path, starts no escape.</summary>
    [Fact]
    public void ABackslashInAValueStays() =>
        Assert.Empty(ReplyCheck.Evaluate([@"$text ~ C:\\u0441"], succeeded: true, """{"path":"C:\\u0441"}"""));
}
