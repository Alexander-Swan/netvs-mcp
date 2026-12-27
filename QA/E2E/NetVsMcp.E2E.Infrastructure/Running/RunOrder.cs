using System.Reflection;
using System.Text.RegularExpressions;
using Xunit.Sdk;
using Xunit.v3;

namespace NetVsMcp.E2E.Infrastructure.Running;

/// <summary>
/// Smoke comes first, so that a broken build shows before the long suites. All live cases share one
/// Visual Studio and run one at a time. The classes of one solution follow each other, so that it is opened once.
/// </summary>
public sealed partial class RunOrder : ITestCollectionOrderer, ITestCaseOrderer
{
    [GeneratedRegex(@"NetVsMcp\.E2E\.Tests\.[\w.]+")]
    private static partial Regex ClassName();

    /// <summary>The place of a class in the run: smoke, then one solution after the other.</summary>
    internal static (int Part, CaseSolution Solution) PlaceOf(Assembly cases, string collectionName)
    {
        var solution = cases.GetType(ClassName().Match(collectionName).Value)?.GetMethods()
            .Select(method => method.GetCustomAttribute<QaCaseAttribute>()?.Solution)
            .FirstOrDefault(value => value is not null) ?? CaseSolution.Main;

        return (collectionName.Contains(".Smoke.") ? 0 : 1, solution);
    }

    public IReadOnlyCollection<TTestCollection> OrderTestCollections<TTestCollection>(
        IReadOnlyCollection<TTestCollection> testCollections)
        where TTestCollection : ITestCollection =>
        [.. testCollections
            .OrderBy(collection => PlaceOf(
                ((IXunitTestCollection)collection).TestAssembly.Assembly,
                collection.TestCollectionDisplayName))
            .ThenBy(collection => collection.TestCollectionDisplayName, StringComparer.Ordinal)];

    public IReadOnlyCollection<TTestCase> OrderTestCases<TTestCase>(IReadOnlyCollection<TTestCase> testCases)
        where TTestCase : ITestCase =>
        [.. testCases
            .OrderBy(row => row.Traits.TryGetValue("Id", out var id) ? id.First() : "", StringComparer.Ordinal)
            .ThenBy(row => row.TestCaseDisplayName, StringComparer.Ordinal)];
}
