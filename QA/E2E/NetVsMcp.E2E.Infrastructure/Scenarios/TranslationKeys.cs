namespace NetVsMcp.E2E.Infrastructure.Scenarios;

/// <summary>
/// Checks that every text key of the extension is present where it is expected: each key that the interface uses is
/// defined, each defined key is used, and each language has a text for it. The wording is not judged.
/// </summary>
internal static partial class TranslationKeys
{
    private const string EnglishFile = "Strings.resx";

    /// <summary>The notice about machine translation. It is empty in English on purpose.</summary>
    private const string TranslationNotice = "TranslationNotice";

    private static readonly string[] Languages =
        ["cs", "de", "es", "fr", "it", "ja", "ko", "pl", "pt-BR", "ru", "tr", "zh-Hans", "zh-Hant"];

    public static List<string> FindProblems()
    {
        var project = Path.Combine(RunSettings.Repository, @"src\NetVsMcp.Vsix");
        var resources = Path.Combine(project, "Resources");

        var textsByFile = Directory
            .EnumerateFiles(resources, "Strings*.resx")
            .ToDictionary(path => Path.GetFileName(path), ReadTexts);

        return FindProblems(ReadUsedKeys(project), textsByFile);
    }

    internal static List<string> FindProblems(
        IReadOnlyCollection<string> usedKeys,
        IReadOnlyDictionary<string, Dictionary<string, string>> textsByFile)
    {
        var problems = new List<string>();

        if (!textsByFile.TryGetValue(EnglishFile, out var english))
        {
            return [$"{EnglishFile} is missing"];
        }

        problems.AddRange(usedKeys
            .Except(english.Keys)
            .Select(key => $"{key} is used but not defined"));

        problems.AddRange(english.Keys
            .Except(usedKeys)
            .Select(key => $"{key} is defined but not used"));

        problems.AddRange(english
            .Where(text => text.Key != TranslationNotice && string.IsNullOrWhiteSpace(text.Value))
            .Select(text => $"{EnglishFile}: {text.Key} has no text"));

        foreach (var file in Languages.Select(language => $"Strings.{language}.resx"))
        {
            if (!textsByFile.TryGetValue(file, out var translated))
            {
                problems.Add($"{file} is missing");
                continue;
            }

            problems.AddRange(english.Keys
                .Where(key => string.IsNullOrWhiteSpace(translated.GetValueOrDefault(key)))
                .Select(key => $"{file}: {key} is missing or has no text"));

            problems.AddRange(translated.Keys
                .Except(english.Keys)
                .Select(key => $"{file}: {key} does not exist in English"));
        }

        return problems;
    }

    private static Dictionary<string, string> ReadTexts(string path) =>
        SharedFile.LoadXml(path).Root!
            .Elements("data")
            .ToDictionary(
                data => (string)data.Attribute("name")!,
                data => data.Element("value")?.Value ?? "");

    private static HashSet<string> ReadUsedKeys(string project) =>
        Directory
            .EnumerateFiles(project, "*.*", SearchOption.AllDirectories)
            .Where(IsInterfaceSource)
            .SelectMany(path => KeyReference().Matches(SharedFile.ReadAllText(path)))
            .Select(match => match.Groups["key"].Value)
            .Where(key => key is not ("Culture" or "ResourceManager"))
            .ToHashSet();

    private static bool IsInterfaceSource(string path)
    {
        var isSource = Path.GetExtension(path) is ".cs" or ".xaml";
        var isGenerated = path.Contains(@"\obj\") || path.Contains(@"\bin\") || path.EndsWith(".Designer.cs");

        return isSource && !isGenerated;
    }

    [GeneratedRegex(@"\bStrings\.(?<key>[A-Z]\w*)")]
    private static partial Regex KeyReference();
}
