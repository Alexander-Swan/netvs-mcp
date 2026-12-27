using NetVsMcp.E2E.Infrastructure.Steps;

namespace NetVsMcp.E2E.Infrastructure.Tests.Scenarios;

public sealed class TranslationKeyTests
{
    [Fact]
    public void EveryKeyIsPresentWhereItIsExpected() =>
        Assert.Empty(TranslationKeys.FindProblems());

    [Theory]
    [InlineData("Refresh Missing", "Strings.de.resx", "Refresh", "Aktualisieren", "Missing is used but not defined")]
    [InlineData("", "Strings.de.resx", "Refresh", "Aktualisieren", "Refresh is defined but not used")]
    [InlineData("Refresh", "Strings.de.resx", "Other", "Text", "Strings.de.resx: Refresh is missing or has no text")]
    [InlineData("Refresh", "Strings.de.resx", "Refresh", " ", "Strings.de.resx: Refresh is missing or has no text")]
    [InlineData("Refresh", "Strings.de.resx", "Other", "Text", "Strings.de.resx: Other does not exist in English")]
    [InlineData("Refresh", "Strings.xx.resx", "Refresh", "Text", "Strings.de.resx is missing")]
    public void AProblemIsFound(string usedKeys, string file, string key, string text, string expected)
    {
        var textsByFile = new Dictionary<string, Dictionary<string, string>>
        {
            ["Strings.resx"] = new() { ["Refresh"] = "Refresh" },
            [file] = new() { [key] = text },
        };

        var problems = TranslationKeys.FindProblems(
            usedKeys.Split(' ', StringSplitOptions.RemoveEmptyEntries),
            textsByFile);

        Assert.Contains(expected, problems);
    }
}
