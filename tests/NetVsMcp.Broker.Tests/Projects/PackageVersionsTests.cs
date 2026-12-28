using System.Xml.Linq;
using NetVsMcp.Broker.Services;

namespace NetVsMcp.Broker.Tests.Projects;

public sealed class PackageVersionsTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("netvsmcp-packages-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Theory]
    [InlineData("""<PackageReference Include="A" Version="1.0.0" />""", "1.0.0")]
    [InlineData("""<PackageReference Include="A"><Version>1.0.1</Version></PackageReference>""", "1.0.1")]
    [InlineData("""<PackageReference Include="A" />""", "2.0.0")]
    [InlineData("""<PackageReference Include="a" />""", "2.0.0")]
    [InlineData("""<PackageReference Include="A" VersionOverride="3.0.0" />""", "3.0.0")]
    [InlineData("""<PackageReference Include="ByProperty" />""", "4.5.6")]
    [InlineData("""<PackageReference Include="Unlisted" />""", null)]
    public void OwnVersionWinsOverTheCentralOne(string reference, string? expected)
    {
        WriteCentral("", """
            <PropertyGroup><SharedVersion>4.5.6</SharedVersion></PropertyGroup>
            <ItemGroup>
              <PackageVersion Include="A" Version="2.0.0" />
              <PackageVersion Include="ByProperty" Version="$(SharedVersion)" />
            </ItemGroup>
            """);

        Assert.Equal(expected, VersionIn("src/App", reference));
    }

    [Fact]
    public void OnlyTheNearestFileCounts()
    {
        WriteCentral("", """<ItemGroup><PackageVersion Include="A" Version="1.0.0" /></ItemGroup>""");
        WriteCentral("src", """<ItemGroup><PackageVersion Include="B" Version="2.0.0" /></ItemGroup>""");

        Assert.Null(VersionIn("src/App", """<PackageReference Include="A" />"""));
        Assert.Equal("2.0.0", VersionIn("src/App", """<PackageReference Include="B" />"""));
    }

    [Theory]
    [InlineData("../Directory.Packages.props")]
    [InlineData("$(MSBuildThisFileDirectory)../Directory.Packages.props")]
    [InlineData("$([MSBuild]::GetPathOfFileAbove(Directory.Packages.props, $(MSBuildThisFileDirectory)..))")]
    public void AnImportedParentFileCountsToo(string import)
    {
        WriteCentral("", """
            <ItemGroup>
              <PackageVersion Include="A" Version="1.0.0" />
              <PackageVersion Include="B" Version="1.0.0" />
            </ItemGroup>
            """);

        WriteCentral("src", $"""
            <Import Project="{import}" />
            <ItemGroup><PackageVersion Update="B" Version="2.0.0" /></ItemGroup>
            """);

        Assert.Equal("1.0.0", VersionIn("src/App", """<PackageReference Include="A" />"""));
        Assert.Equal("2.0.0", VersionIn("src/App", """<PackageReference Include="B" />"""));
    }

    [Fact]
    public void CentralVersionsThatAreTurnedOffDoNotCount()
    {
        WriteCentral("", """
            <PropertyGroup><ManagePackageVersionsCentrally>false</ManagePackageVersionsCentrally></PropertyGroup>
            <ItemGroup><PackageVersion Include="A" Version="1.0.0" /></ItemGroup>
            """);

        Assert.Null(VersionIn("App", """<PackageReference Include="A" />"""));
    }

    [Fact]
    public void ABrokenCentralFileCostsOnlyItsOwnVersions()
    {
        File.WriteAllText(Path.Combine(_root, "Directory.Packages.props"), "<Project><ItemGroup>");

        Assert.Equal("1.0.0", VersionIn("App", """<PackageReference Include="A" Version="1.0.0" />"""));
        Assert.Null(VersionIn("App", """<PackageReference Include="A" />"""));
    }

    [Fact]
    public void CentralVersionsNobodyTurnedOnDoNotCount()
    {
        WriteFile("Directory.Packages.props", """<ItemGroup><PackageVersion Include="A" Version="1.0.0" /></ItemGroup>""");

        Assert.Null(VersionIn("App", """<PackageReference Include="A" />"""));
    }

    [Fact]
    public void CentralVersionsMayBeTurnedOnInAnotherFile()
    {
        WriteFile("Directory.Packages.props", """<ItemGroup><PackageVersion Include="A" Version="1.0.0" /></ItemGroup>""");
        WriteFile("Directory.Build.props", TurnedOn);

        Assert.Equal("1.0.0", VersionIn("App", """<PackageReference Include="A" />"""));
    }

    [Fact]
    public void CentralVersionsCountWhenAFileThatMayTurnThemOnIsNotRead()
    {
        WriteFile("Directory.Packages.props", """
            <Import Project="$(SharedFolder)/Common.props" />
            <ItemGroup><PackageVersion Include="A" Version="1.0.0" /></ItemGroup>
            """);

        Assert.Equal("1.0.0", VersionIn("App", """<PackageReference Include="A" />"""));
    }

    private const string TurnedOn =
        "<PropertyGroup><ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally></PropertyGroup>";

    private void WriteFile(string name, string content) =>
        File.WriteAllText(Path.Combine(_root, name), $"<Project>{content}</Project>");

    private void WriteCentral(string folder, string content)
    {
        var directory = Directory.CreateDirectory(Path.Combine(_root, folder)).FullName;
        File.WriteAllText(Path.Combine(directory, "Directory.Packages.props"), $"<Project>{TurnedOn}{content}</Project>");
    }

    private string? VersionIn(string folder, string reference)
    {
        var project = XDocument.Parse($"<Project><ItemGroup>{reference}</ItemGroup></Project>");
        var path = Path.Combine(_root, folder, "App.csproj");

        return new PackageVersions(path, project).VersionOf(
            project.Descendants().Single(element => element.Name.LocalName == "PackageReference"));
    }
}
