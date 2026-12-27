using System.Reflection;

namespace NetVsMcp.E2E.Infrastructure.Tests.CaseRules;

/// <summary>Which cases have an option that changes how they run.</summary>
public sealed class CaseOptionTests
{
    private static readonly string[] ReleaseCases = ["S21-001", "S22-004"];

    /// <summary>Performance is the only area behind the performance option, and it holds nothing else.</summary>
    [Fact]
    public void OnlyTheseCasesArePerformanceCases()
    {
        var cases = TestProjects.CaseAssembly.GetTypes()
            .SelectMany(type => type.GetMethods())
            .SelectMany(method => method.GetCustomAttributes(typeof(QaCaseAttribute), false))
            .Cast<QaCaseAttribute>()
            .Where(info => info.IsPerformance)
            .Select(info => info.Id)
            .Order(StringComparer.Ordinal);

        Assert.Equal(
            ["S14-I01", "S14-I02", "S14-I03", "S21-001", "S21-002", "S21-003", "S21-004", "S22-004"],
            cases);
    }

    /// <summary>They must not start a second Debug instance before they notice that they are blocked.</summary>
    [Fact]
    public void ReleaseCasesNeedNoSecondInstance()
    {
        var cases = TestProjects.CaseAssembly.GetTypes()
            .SelectMany(type => type.GetMethods())
            .Select(method => method.GetCustomAttribute<QaCaseAttribute>())
            .Where(info => info is not null && ReleaseCases.Contains(info.Id))
            .ToArray();

        Assert.Equal(ReleaseCases.Length, cases.Length);
        Assert.All(cases, info => Assert.True(info!.MainSolution));
    }
}
