using System;
using System.Collections;
using System.Linq;
using System.Resources;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using Microsoft.VisualStudio.Shell;

namespace NetVsMcp.Vsix.Tests.Packaging;

public sealed class PackageResourceTests
{
    [Theory]
    [InlineData("System.Net.ServerSentEvents")]
    [InlineData("System.Text.Json")]
    [InlineData("System.Text.Encodings.Web")]
    [InlineData("System.IO.Pipelines")]
    [InlineData("Microsoft.Bcl.AsyncInterfaces")]
    [InlineData("System.Memory")]
    [InlineData("System.Buffers")]
    [InlineData("System.Threading.Tasks.Extensions")]
    [InlineData("System.Runtime.CompilerServices.Unsafe")]
    [InlineData("System.Numerics.Vectors")]
    [InlineData("MessagePack")]
    [InlineData("MessagePack.Annotations")]
    public void RuntimeDependencyHasARegisteredServicingRedirect(string assemblyName)
    {
        var redirects = typeof(NetVsMcpPackage).Assembly.GetCustomAttributes(typeof(ProvideBindingRedirectionAttribute), false)
            .Cast<ProvideBindingRedirectionAttribute>();
        var redirect = Assert.Single(redirects, value => value.AssemblyName == assemblyName);
        var actual = System.Reflection.Assembly.Load(assemblyName).GetName().Version!;
        Assert.Equal(actual, Version.Parse(redirect.NewVersion));
        Assert.True(Version.Parse(redirect.OldVersionLowerBound) <= actual);
        Assert.True(Version.Parse(redirect.OldVersionUpperBound) >= actual);
        Assert.True(redirect.GenerateCodeBase);
    }

    [Fact]
    public void RuntimeDependenciesAndCodeBasesAreIncludedInBuiltVsix()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "NetVsMcp.slnx")))
            directory = directory.Parent;
        Assert.NotNull(directory);
        var configuration = typeof(NetVsMcpPackage).Assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()!.Configuration;
        var path = Path.Combine(directory!.FullName, "src", "NetVsMcp.Vsix", "bin", configuration, "net472", "NetVsMcp.Vsix.vsix");
        using var package = ZipFile.OpenRead(path);
        var pkgdef = package.GetEntry("NetVsMcp.Vsix.pkgdef");
        Assert.NotNull(pkgdef);
        using var reader = new StreamReader(pkgdef!.Open());
        var registrations = reader.ReadToEnd();
        foreach (var redirect in typeof(NetVsMcpPackage).Assembly.GetCustomAttributes<ProvideBindingRedirectionAttribute>())
        {
            Assert.NotNull(package.GetEntry(redirect.AssemblyName + ".dll"));
            Assert.Contains("$PackageFolder$\\" + redirect.AssemblyName + ".dll", registrations);
            Assert.Contains("\"newVersion\"=\"" + redirect.NewVersion + "\"", registrations);
        }
    }

    [Fact]
    public void RegisteredMenuResourceExistsInPackagedAssembly()
    {
        var type = typeof(NetVsMcpPackage);
        var attribute = type.GetCustomAttributesData().Single(a => a.AttributeType == typeof(ProvideMenuResourceAttribute));
        var expected = (string)attribute.ConstructorArguments[0].Value!;
        var found = false;
        foreach (var resource in type.Assembly.GetManifestResourceNames().Where(name => name.EndsWith(".resources", StringComparison.Ordinal)))
        {
            using var stream = type.Assembly.GetManifestResourceStream(resource)!;
            using var reader = new ResourceReader(stream);
            found |= reader.Cast<DictionaryEntry>().Any(entry => string.Equals((string)entry.Key, expected, StringComparison.Ordinal));
        }
        Assert.True(found, "The registered menu resource was not embedded in the VSIX assembly: " + expected);
    }
}
