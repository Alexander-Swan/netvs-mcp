using System;
using System.Collections;
using System.Linq;
using System.Resources;
using Microsoft.VisualStudio.Shell;

namespace NetVsMcp.Vsix.Tests.Packaging;

public sealed class PackageResourceTests
{
    [Fact]
    public void SseDependencyHasARegisteredServicingRedirect()
    {
        var redirects = typeof(NetVsMcpPackage).Assembly.GetCustomAttributes(typeof(ProvideBindingRedirectionAttribute), false)
            .Cast<ProvideBindingRedirectionAttribute>();
        var redirect = Assert.Single(redirects, value => value.AssemblyName == "System.Net.ServerSentEvents");
        var actual = System.Reflection.Assembly.Load("System.Net.ServerSentEvents").GetName().Version!;
        Assert.Equal(actual, Version.Parse(redirect.NewVersion));
        Assert.True(Version.Parse(redirect.OldVersionLowerBound) <= new Version(10, 0, 0, 0));
        Assert.True(Version.Parse(redirect.OldVersionUpperBound) >= new Version(10, 0, 0, 0));
        Assert.True(redirect.GenerateCodeBase);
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
