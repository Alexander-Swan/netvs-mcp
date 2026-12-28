using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace NetVsMcp.Broker.Services;

/// <summary>
/// The version of a project's PackageReference: its own, or the one central package management keeps in the nearest
/// Directory.Packages.props. The files are read as written, so conditions on them are not evaluated.
/// </summary>
internal sealed class PackageVersions
{
    private const string CentralFileName = "Directory.Packages.props";
    private const string BuildFileName = "Directory.Build.props";

    private static readonly Regex PropertyReference = new(@"\$\(([A-Za-z_][\w.-]*)\)", RegexOptions.CultureInvariant);

    private readonly Dictionary<string, string> _properties = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _central = new(StringComparer.OrdinalIgnoreCase);

    private readonly HashSet<string> _visited = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>A file that may set properties could not be read.</summary>
    private bool _incomplete;

    public PackageVersions(string projectPath, XDocument project)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(projectPath))!;

        // In the order of the evaluation, where a later value wins.
        ReadFile(FindFileAbove(BuildFileName, directory));
        ReadFile(FindFileAbove(CentralFileName, directory));
        Read(project, directory);

        if (!UsesCentralVersions())
        {
            _central.Clear();
        }
    }

    // NuGet ignores the central versions unless the property is true. When it may be set in a file that was not read,
    // the versions are shown.
    private bool UsesCentralVersions() =>
        _properties.TryGetValue("ManagePackageVersionsCentrally", out var managed) && !managed.Contains("$(")
            ? managed.Equals("true", StringComparison.OrdinalIgnoreCase)
            : _incomplete || managed is not null;

    /// <summary>Null when neither the project nor the central file states a version.</summary>
    public string? VersionOf(XElement packageReference)
    {
        var id = packageReference.Attribute("Include")?.Value ?? packageReference.Attribute("Update")?.Value;
        var version = Metadata(packageReference, "VersionOverride") ?? Metadata(packageReference, "Version");

        if (version is null && id is not null)
        {
            _central.TryGetValue(id.Trim(), out version);
        }

        return version is null ? null : Expand(version);
    }

    private void ReadFile(string? path)
    {
        if (path is null || !_visited.Add(path))
        {
            return;
        }

        try
        {
            Read(XDocument.Load(path), Path.GetDirectoryName(path)!);
        }
        catch (Exception exception) when (exception is XmlException or IOException or UnauthorizedAccessException)
        {
            // The packages are still listed, without the versions of this file.
            _incomplete = true;
        }
    }

    private void Read(XDocument document, string directory)
    {
        // The files of an SDK do not turn on central versions.
        foreach (var import in Elements(document, "Import").Where(import => import.Attribute("Sdk") is null))
        {
            ReadFile(ResolveImport(import.Attribute("Project")?.Value, directory));
        }

        ReadProperties(document);

        foreach (var item in Elements(document, "PackageVersion"))
        {
            var id = item.Attribute("Include")?.Value ?? item.Attribute("Update")?.Value;

            if (id is not null && Metadata(item, "Version") is { } version)
            {
                _central[id.Trim()] = version;
            }
        }
    }

    private void ReadProperties(XDocument document)
    {
        foreach (var property in Elements(document, "PropertyGroup").SelectMany(group => group.Elements()))
        {
            _properties[property.Name.LocalName] = Expand(property.Value.Trim());
        }
    }

    /// <summary>The imported file, or null when it does not exist or its path needs a full evaluation.</summary>
    private string? ResolveImport(string? project, string directory)
    {
        if (StringGuard.IsNullOrWhiteSpace(project))
        {
            return null;
        }

        // The documented way to add to the file of a parent folder is one of the "...FileAbove" functions.
        foreach (var name in new[] { CentralFileName, BuildFileName })
        {
            if (project!.Contains("FileAbove") && project.Contains(name))
            {
                return FindFileAbove(name, Path.GetDirectoryName(directory));
            }
        }

        var path = project!.Replace("$(MSBuildThisFileDirectory)", directory + Path.DirectorySeparatorChar);

        if (path.Contains("$(") || path.Contains('*'))
        {
            _incomplete = true;
            return null;
        }

        var full = Path.GetFullPath(Path.Combine(directory, path));

        return File.Exists(full) ? full : null;
    }

    private static string? FindFileAbove(string name, string? directory)
    {
        for (; !string.IsNullOrEmpty(directory); directory = Path.GetDirectoryName(directory))
        {
            var candidate = Path.Combine(directory!, name);

            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    private string Expand(string value) => PropertyReference.Replace(
        value,
        match => _properties.TryGetValue(match.Groups[1].Value, out var known) ? known : match.Value);

    private static IEnumerable<XElement> Elements(XDocument document, string name) =>
        document.Descendants().Where(element => element.Name.LocalName == name);

    private static string? Metadata(XElement item, string name)
    {
        var value = item.Attribute(name)?.Value
            ?? item.Elements().FirstOrDefault(child => child.Name.LocalName == name)?.Value;

        return StringGuard.IsNullOrWhiteSpace(value) ? null : value!.Trim();
    }
}
