using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using NetVsMcp.Vsix.Resources;
using NetVsMcp.Vsix.UI.Notifications;

namespace NetVsMcp.Vsix.Tests.Localization;

public sealed class StringResourceTests
{
    // The display languages Visual Studio ships, as VS reports them in CurrentUICulture.
    public static IEnumerable<object[]> VisualStudioCultures() =>
        new[] { "cs-CZ", "de-DE", "es-ES", "fr-FR", "it-IT", "ja-JP", "ko-KR", "pl-PL", "pt-BR", "ru-RU", "tr-TR", "zh-CN", "zh-TW" }
            .Select(name => new object[] { name });

    private static readonly string[] ResourceCultures =
        ["cs", "de", "es", "fr", "it", "ja", "ko", "pl", "pt-BR", "ru", "tr", "zh-Hans", "zh-Hant"];

    [Fact]
    public void EveryCultureHasExactlyTheEnglishKeysWithMatchingPlaceholders()
    {
        var english = ReadResx("Strings.resx");
        Assert.Equal(ResourceCultures.Length, Directory.GetFiles(ResourcesDirectory(), "Strings.*.resx").Length);
        foreach (var culture in ResourceCultures)
        {
            var translated = ReadResx($"Strings.{culture}.resx");
            Assert.Empty(english.Keys.Except(translated.Keys));
            Assert.Empty(translated.Keys.Except(english.Keys));
            foreach (var pair in english)
                Assert.True(Placeholders(pair.Value).SequenceEqual(Placeholders(translated[pair.Key])),
                    $"{culture}/{pair.Key} placeholders differ from English.");
        }
    }

    [Fact]
    public void CheckedInDesignerExposesEveryResourceKey()
    {
        var properties = typeof(Strings).GetProperties(BindingFlags.Public | BindingFlags.Static)
            .Where(property => property.PropertyType == typeof(string)).Select(property => property.Name);
        var keys = ReadResx("Strings.resx").Keys;
        Assert.Empty(keys.Except(properties));
        Assert.Empty(properties.Except(keys));
    }

    [Fact]
    public void XamlStaticReferencesResolveInTheCurrentUiCulture()
    {
        string? text = null;
        Exception? failure = null;
        var thread = new System.Threading.Thread(() =>
        {
            try
            {
                System.Threading.Thread.CurrentThread.CurrentUICulture = new CultureInfo("ja-JP");
                const string xaml = "<TextBlock xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
                    "xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' " +
                    "xmlns:res='clr-namespace:NetVsMcp.Vsix.Resources;assembly=NetVsMcp.Vsix' Text='{x:Static res:Strings.Refresh}' />";
                text = ((System.Windows.Controls.TextBlock)System.Windows.Markup.XamlReader.Parse(xaml)).Text;
            }
            catch (Exception ex) { failure = ex; }
        });
        thread.SetApartmentState(System.Threading.ApartmentState.STA);
        thread.Start();
        thread.Join();
        Assert.Null(failure);
        Assert.Equal("最新の情報に更新", text);
    }

    [Fact]
    public void TranslationNoticeIsHiddenInEnglishAndShownForEveryOtherLanguage()
    {
        Assert.Equal("", ReadResx("Strings.resx")["TranslationNotice"]);
        foreach (var culture in ResourceCultures)
        {
            var values = ReadResx($"Strings.{culture}.resx");
            Assert.False(string.IsNullOrWhiteSpace(values["TranslationNotice"]), culture);
            Assert.False(string.IsNullOrWhiteSpace(values["ReportTranslationIssue"]), culture);
        }
    }

    [Theory]
    [MemberData(nameof(VisualStudioCultures))]
    public void VisualStudioDisplayLanguageResolvesToATranslation(string cultureName)
    {
        var culture = new CultureInfo(cultureName);
        var english = Strings.ResourceManager.GetString(nameof(Strings.Refresh), CultureInfo.InvariantCulture);
        Assert.NotEqual(english, Strings.ResourceManager.GetString(nameof(Strings.Refresh), culture));
        Assert.False(string.IsNullOrEmpty(Strings.ResourceManager.GetString(nameof(Strings.TranslationNotice), culture)));
    }

    [Fact]
    public void UnsupportedLanguageFallsBackToEnglish()
    {
        Assert.Equal("Refresh", Strings.ResourceManager.GetString(nameof(Strings.Refresh), new CultureInfo("nl-NL")));
        Assert.Equal("", Strings.ResourceManager.GetString(nameof(Strings.TranslationNotice), new CultureInfo("en-GB")));
    }

    [Fact]
    public void PortConflictInfoBarUsesTheCurrentUiCulture()
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = new CultureInfo("de-DE");
            var message = RouterStartupNotification.FormatPortConflict(5050);
            Assert.Contains("5050", message);
            Assert.StartsWith("NetVsMcp kann nicht", message);
        }
        finally { CultureInfo.CurrentUICulture = previous; }
    }

    [Fact]
    public void BuiltVsixContainsSatelliteAssembliesAndLanguagePacks()
    {
        var configuration = typeof(NetVsMcpPackage).Assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()!.Configuration;
        var path = Path.Combine(RepositoryRoot(), "src", "NetVsMcp.Vsix", "bin", configuration, "net472", "NetVsMcp.Vsix.vsix");
        using var package = ZipFile.OpenRead(path);
        foreach (var culture in ResourceCultures)
            Assert.NotNull(package.GetEntry($"{culture}/NetVsMcp.Vsix.resources.dll"));
        foreach (var row in VisualStudioCultures())
        {
            var entry = package.GetEntry($"{row[0]}/Extension.vsixlangpack");
            Assert.NotNull(entry);
            using var stream = entry!.Open();
            var document = XDocument.Load(stream);
            XNamespace ns = "http://schemas.microsoft.com/developer/vsx-schema-lp/2010";
            Assert.False(string.IsNullOrWhiteSpace(document.Root!.Element(ns + "LocalizedName")?.Value));
            Assert.False(string.IsNullOrWhiteSpace(document.Root.Element(ns + "LocalizedDescription")?.Value));
        }
    }

    private static string[] Placeholders(string value) =>
        Regex.Matches(value, @"\{\d+\}").Cast<Match>().Select(match => match.Value).OrderBy(text => text, StringComparer.Ordinal).ToArray();

    private static Dictionary<string, string> ReadResx(string fileName) =>
        XDocument.Load(Path.Combine(ResourcesDirectory(), fileName)).Root!.Elements("data")
            .ToDictionary(data => (string)data.Attribute("name")!, data => (string?)data.Element("value") ?? "");

    private static string ResourcesDirectory() => Path.Combine(RepositoryRoot(), "src", "NetVsMcp.Vsix", "Resources");

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "NetVsMcp.slnx")))
            directory = directory.Parent;
        Assert.NotNull(directory);
        return directory!.FullName;
    }
}
