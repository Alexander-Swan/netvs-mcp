namespace NetVsMcp.E2E.Infrastructure.Tests.CaseRules;

/// <summary>The READMEs name everything there is.</summary>
public sealed class ReadmeTests
{
    /// <summary>The READMEs name every option, fixture and folder.</summary>
    [Fact]
    public void OptionsAndFoldersAreComplete()
    {
        var text = File.ReadAllText(Path.Combine(TestProjects.Cases, "README.md"));
        var structure = File.ReadAllText(Path.Combine(TestProjects.Cases, @"..\README.md"));

        var options = typeof(QaCaseAttribute).GetProperties()
            .Where(property => property.DeclaringType == typeof(QaCaseAttribute))
            .Where(property => property.SetMethod is not null)
            .Select(property => $"`{property.Name} = ");

        var fixtures = Enum.GetNames<Fixture>().Select(name => $"`{name}`");

        var folders = Directory.GetDirectories(TestProjects.Infrastructure)
            .Select(folder => Path.GetFileName(folder)!)
            .Where(name => name is not ("bin" or "obj" or ".vs" or "TestResults"))
            .Select(name => $"`{name}/`");

        Assert.All(options.Concat(fixtures), name => Assert.Contains(name, text));
        Assert.All(folders, name => Assert.Contains(name, structure));
    }
}
