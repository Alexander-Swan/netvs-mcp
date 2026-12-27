using System.IO.Compression;
using System.Reflection;

namespace NetVsMcp.E2E.Infrastructure.Tests.VisualStudio;

/// <summary>The installed extension is the one that was built.</summary>
public sealed class CandidateTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("netvs-e2e-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void TheInstalledExtensionMustBeTheOneInTheVsix()
    {
        var dll = typeof(CandidateTests).Assembly.Location;
        var vsix = Path.Combine(_folder, "a.vsix");

        using (var archive = ZipFile.Open(vsix, ZipArchiveMode.Create))
        {
            archive.CreateEntryFromFile(dll, "NetVsMcp.Vsix.dll");
        }

        Assert.Equal(64, Candidate.Verify(vsix, dll).InstalledDllSha256.Length);
        Assert.Throws<BlockedException>(() => Candidate.Verify(vsix, typeof(FactAttribute).Assembly.Location));

        var built = typeof(CandidateTests).Assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()!.Configuration;
        Assert.Equal(built, Candidate.ConfigurationOf(dll));
        Candidate.Verify(vsix, dll, built);
        Assert.Throws<BlockedException>(() => Candidate.Verify(vsix, dll, built == "Debug" ? "Release" : "Debug"));
    }
}
