using System.IO.Compression;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;

namespace NetVsMcp.E2E.Infrastructure.VisualStudio;

/// <summary>The build under test: the extension installed in the hive has to be the one inside the VSIX.</summary>
internal sealed record Candidate(
    string VsixPath,
    string VsixSha256,
    string InstalledDllPath,
    string InstalledDllSha256,
    string InformationalVersion)
{
    /// <param name="vsixPath">The build that should be installed.</param>
    /// <param name="installedDllPath">The extension in the Visual Studio profile.</param>
    /// <param name="configuration">Debug or Release, or null to accept both.</param>
    public static Candidate Verify(string vsixPath, string installedDllPath, string? configuration = null)
    {
        RequireConfiguration(installedDllPath, configuration);
        using var archive = ZipFile.OpenRead(vsixPath);

        var entries = archive.Entries
            .Where(entry => entry.Name == "NetVsMcp.Vsix.dll")
            .ToArray();

        if (entries.Length != 1)
        {
            throw new BlockedException($"The VSIX contains {entries.Length} extension DLLs instead of one.");
        }

        using var packaged = entries[0].Open();
        var packagedHash = Convert.ToHexStringLower(SHA256.HashData(packaged));
        var installedHash = FixtureFiles.Hash(installedDllPath);

        if (packagedHash != installedHash)
        {
            throw new BlockedException($"The installed extension ({installedHash[..8]}) is not the one in the VSIX "
                + $"({packagedHash[..8]}).");
        }

        var version = FileVersionInfo.GetVersionInfo(installedDllPath).ProductVersion;

        return string.IsNullOrWhiteSpace(version)
            ? throw new BlockedException("The installed extension has no informational version.")
            : new Candidate(vsixPath, FixtureFiles.Hash(vsixPath), installedDllPath, installedHash, version);
    }

    /// <summary>A build of the other kind listens on another port, so the run would wait for it in vain.</summary>
    public static void RequireConfiguration(string dll, string? expected)
    {
        if (expected is not null && ConfigurationOf(dll) is var actual && actual != expected)
        {
            throw new BlockedException($"The run is for the {expected} build, but {dll} is {actual ?? "neither"}. "
                + $"Install the {expected} build, or set {RunSettings.ConfigurationVariable}.");
        }
    }

    /// <summary>The configuration the compiler recorded in a DLL, read without loading it.</summary>
    internal static string? ConfigurationOf(string dll)
    {
        using var image = new PEReader(SharedFile.Open(dll));
        var metadata = image.GetMetadataReader();

        foreach (var handle in metadata.GetAssemblyDefinition().GetCustomAttributes())
        {
            var attribute = metadata.GetCustomAttribute(handle);

            if (attribute.Constructor.Kind != HandleKind.MemberReference)
            {
                continue;
            }

            var parent = metadata.GetMemberReference((MemberReferenceHandle)attribute.Constructor).Parent;

            if (parent.Kind != HandleKind.TypeReference)
            {
                continue;
            }

            var type = metadata.GetTypeReference((TypeReferenceHandle)parent);

            if (metadata.StringComparer.Equals(type.Name, "AssemblyConfigurationAttribute"))
            {
                var value = metadata.GetBlobReader(attribute.Value);

                // Every attribute value starts with the number 1 in two bytes.
                value.ReadUInt16();

                return value.ReadSerializedString();
            }
        }

        return null;
    }
}
