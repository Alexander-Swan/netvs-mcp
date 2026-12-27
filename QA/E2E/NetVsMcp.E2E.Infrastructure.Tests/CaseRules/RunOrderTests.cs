using System.Reflection;

namespace NetVsMcp.E2E.Infrastructure.Tests.CaseRules;

/// <summary>A run opens each solution once.</summary>
public sealed class RunOrderTests
{
    private static readonly (Type Class, CaseSolution[] Solutions)[] Classes =
        [.. TestProjects.CaseAssembly.GetTypes()
            .Select(type => (type, Solutions: type.GetMethods()
                .Select(method => method.GetCustomAttribute<QaCaseAttribute>()?.Solution)
                .OfType<CaseSolution>()
                .Distinct()
                .ToArray()))
            .Where(entry => entry.Solutions.Length > 0)];

    /// <summary>A class runs as a whole, so two solutions in it would be opened in turn.</summary>
    [Fact]
    public void AllCasesOfAClassUseOneSolution() =>
        Assert.Empty(Classes.Where(entry => entry.Solutions.Length > 1).Select(entry => entry.Class.Name));

    [Fact]
    public void EveryClassIsPlacedWithItsSolution()
    {
        var used = Classes.SelectMany(entry => entry.Solutions).Distinct();
        Assert.Equal(Enum.GetValues<CaseSolution>().Length, used.Count());

        Assert.All(Classes, entry => Assert.Equal(
            entry.Solutions[0],
            RunOrder.PlaceOf(
                TestProjects.CaseAssembly,
                $"Test collection for {entry.Class.FullName} (id: 0123abcd)").Solution));
    }

    [Fact]
    public void SmokeTestsComeFirst() =>
        Assert.All(Classes, entry => Assert.Equal(
            entry.Class.Name == "SmokeTests" ? 0 : 1,
            RunOrder.PlaceOf(TestProjects.CaseAssembly, $"Test collection for {entry.Class.FullName} (id: 1)").Part));
}
