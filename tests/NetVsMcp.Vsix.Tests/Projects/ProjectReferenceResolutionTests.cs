using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using NetVsMcp.Vsix.Capabilities.Projects;

namespace NetVsMcp.Vsix.Tests.Projects;

public sealed class ProjectReferenceResolutionTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "netvs-refs-" + Guid.NewGuid().ToString("N"));
    private readonly string testsDirectory;
    private readonly string libraryProject;

    public ProjectReferenceResolutionTests()
    {
        testsDirectory = Path.Combine(root, "App.Tests");
        Directory.CreateDirectory(testsDirectory);
        Directory.CreateDirectory(Path.Combine(root, "App"));
        libraryProject = Path.Combine(root, "App", "App.csproj");
        File.WriteAllText(libraryProject, "<Project />");
    }

    public void Dispose() => Directory.Delete(root, recursive: true);

    [Theory]
    [InlineData("System", "System")]
    [InlineData("System.Core", "System.Core")]
    [InlineData("Lib", @"..\bin\Lib.dll")]
    [InlineData("Lib.dll", @"..\bin\Lib.dll")]
    [InlineData("Newtonsoft.Json", "Newtonsoft.Json, Version=13.0.0.0, Culture=neutral")]
    public void RemovingAReference_LeavesLongerNames(string reference, string removed)
    {
        string[] includes = ["System", "System.Core", "System.Xml", @"..\bin\Lib.dll", "Lib.Extra",
            "Newtonsoft.Json, Version=13.0.0.0, Culture=neutral"];
        var project = Items("Reference", includes);

        Assert.Equal(1, Remove(project, "Reference", reference));

        Assert.Equal(includes.Where(include => include != removed), Includes(project));
    }

    [Fact]
    public void RemovingAProjectByName_LeavesLongerNames()
    {
        var project = Items("ProjectReference", @"..\App\App.csproj", @"..\App.Core\App.Core.csproj");

        Assert.Equal(1, Remove(project, "ProjectReference", "App"));

        Assert.Equal([@"..\App.Core\App.Core.csproj"], Includes(project));
    }

    [Fact]
    public void RemovingAnAmbiguousName_IsRefused()
    {
        var project = Items("ProjectReference", @"..\A\Lib.csproj", @"..\B\Lib.csproj");

        var error = Assert.Throws<ArgumentException>(
            () => Remove(project, "ProjectReference", "Lib"));

        Assert.Contains(@"..\A\Lib.csproj; ..\B\Lib.csproj", error.Message);
        Assert.Equal(2, Includes(project).Length);
        Assert.Equal(1, Remove(project, "ProjectReference", "Lib", @"..\B\Lib.csproj"));
        Assert.Equal([@"..\A\Lib.csproj"], Includes(project));
    }

    [Theory]
    [InlineData("../App/App.csproj")]
    [InlineData(@"..\App\App.csproj")]
    [InlineData(@".\..\App.Tests\..\app\App.csproj")]
    public void AProjectReferenceIsTheSameHoweverItsPathIsSpelled(string include)
    {
        var project = Items("ProjectReference", include, @"..\Other\App.csproj");

        Assert.True(SolutionCapabilityService.HasItem(project, "ProjectReference", @"..\App\App.csproj", testsDirectory));
        Assert.Equal(1, Remove(project, "ProjectReference", @"App\App.csproj", @"..\App\App.csproj"));
        Assert.Equal([@"..\Other\App.csproj"], Includes(project));
    }

    [Fact]
    public void AnUnevaluatedReferencePathIsComparedAsWritten()
    {
        var project = Items("ProjectReference", @"$(Root)\App.csproj", "../*/*.csproj");

        Assert.False(SolutionCapabilityService.HasItem(project, "ProjectReference", @"..\App\App.csproj", testsDirectory));
        Assert.True(SolutionCapabilityService.HasItem(project, "ProjectReference", @"$(Root)\App.csproj", testsDirectory));
    }

    [Fact]
    public void AProjectCannotReferenceItself()
    {
        var own = Path.Combine(testsDirectory, "App.Tests.csproj");
        File.WriteAllText(own, "<Project />");

        var error = Assert.Throws<ArgumentException>(
            () => SolutionCapabilityService.ResolveReferenceInclude(own, "App.Tests.csproj", "project"));

        Assert.Contains("itself", error.Message);
    }

    private int Remove(XElement project, string itemName, string reference, string? resolvedInclude = null)
    {
        var found = SolutionCapabilityService.FindReferences(project, itemName, reference, testsDirectory, resolvedInclude);
        foreach (var item in found) item.Remove();
        return found.Length;
    }

    private static XElement Items(string name, params string[] includes) => new("Project",
        new XElement("ItemGroup", includes.Select(include => new XElement(name, new XAttribute("Include", include)))));

    private static string[] Includes(XElement project) =>
        project.Descendants().Attributes("Include").Select(attribute => attribute.Value).ToArray();

    [Fact]
    public void SolutionProjectName_ResolvesToThatProjectFile()
    {
        var path = SolutionCapabilityService.ResolveProjectReferencePath(testsDirectory, root, "App",
            name => name == "App" ? libraryProject : null);

        Assert.Equal(libraryProject, path);
    }

    [Fact]
    public void SolutionRelativePath_ResolvesWhenNotFoundBesideProject()
    {
        var path = SolutionCapabilityService.ResolveProjectReferencePath(testsDirectory, root, @"App\App.csproj", _ => null);

        Assert.Equal(libraryProject, path);
    }

    [Fact]
    public void ProjectRelativePath_Resolves()
    {
        var path = SolutionCapabilityService.ResolveProjectReferencePath(testsDirectory, root, @"..\App\App.csproj", _ => null);

        Assert.Equal(libraryProject, path);
    }

    [Fact]
    public void AbsolutePath_Resolves()
    {
        var path = SolutionCapabilityService.ResolveProjectReferencePath(testsDirectory, null, libraryProject, _ => null);

        Assert.Equal(libraryProject, path);
    }

    [Fact]
    public void UnknownReference_IsRejectedInsteadOfWrittenVerbatim()
    {
        var error = Assert.Throws<ArgumentException>(() =>
            SolutionCapabilityService.ResolveProjectReferencePath(testsDirectory, root, "Missing", _ => null));

        Assert.Contains("'Missing' was not found", error.Message);
    }
}
