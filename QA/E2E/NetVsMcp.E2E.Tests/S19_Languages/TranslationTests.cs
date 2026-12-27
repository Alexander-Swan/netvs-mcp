using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S19_Languages;

/// <summary>The extension's own texts.</summary>
public sealed class TranslationTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>Every text key the interface uses is defined, and every language has a text for it.</summary>
    /// <remarks>The wording and the layout are checked by hand, by decision of the owner.</remarks>
    [QaCase("S19-004", "Every translation key is present", Priority.P1, Fixture.Locale)]
    public Task EveryTranslationKeyIsPresent() => Contract(test =>
    {
        test.NotCovered("Wording and layout of the translations: checked by hand, by decision of the owner.");

        var problems = TranslationKeys.FindProblems();

        var summary = problems.Count == 0
            ? "Every text key is present in every language."
            : string.Join("; ", problems);

        test.Check(problems.Count == 0, summary);

        return Task.CompletedTask;
    });
}
