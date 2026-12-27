using System.Runtime.CompilerServices;
using Xunit.v3;

namespace NetVsMcp.E2E.Infrastructure.Running;

/// <summary>
/// One case of the catalog. It is skipped unless live runs are enabled, and performance cases need their own switch:
/// they are never part of a default run.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class QaCaseAttribute : FactAttribute, ITraitAttribute
{
    public QaCaseAttribute(
        string id,
        string title,
        Priority priority,
        Fixture fixture,
        [CallerFilePath] string? file = null,
        [CallerLineNumber] int line = -1) : base(file, line)
    {
        Id = id;
        Title = title;
        Priority = priority.ToString();
        Fixture = fixture.CatalogName();
        DisplayName = title;
        Skip = SkipReason(Area);
    }

    public string Id { get; }

    /// <summary>
    /// The kind of case, as the catalog names it. Most IDs show it. Performance cases need their own switch.
    /// </summary>
    public string Area
    {
        get => field ?? AreaOf(Id);
        init
        {
            field = value;
            Skip = SkipReason(value);
        }
    }

    internal bool IsPerformance => Area == "performance";

    public string Priority { get; }
    public string Fixture { get; }
    public string Title { get; }

    /// <summary>The tools the case covers, separated by spaces.</summary>
    public string Tools { get; init; } = "";

    /// <summary>
    /// What judges the case independently of the tools. Without one the reply checks are the whole judgement.
    /// </summary>
    public Type? VerifiedBy { get; init; }

    /// <summary>
    /// The case closes Visual Studio itself, so it runs in an instance launched through the server for it alone.
    /// </summary>
    public bool OwnInstance { get; init; }

    /// <summary>
    /// The catalog names a fixture with two instances, but the case works in the run's main solution alone.
    /// </summary>
    public bool MainSolution { get; init; }

    /// <summary>Why the case has to take longer than its time limit.</summary>
    public string? SlowBecause { get; init; }

    /// <summary>
    /// The report of a run names the cases that take longer. Performance cases and long forms have no limit.
    /// </summary>
    internal TimeSpan? TimeLimit =>
        IsPerformance || RunSettings.LongEnabled ? null
        : Id.StartsWith("SMK-") ? TimeSpan.FromSeconds(10)
        : TimeSpan.FromSeconds(60);

    /// <summary>All cases of a class work in the same solution, so that a run opens each solution once.</summary>
    internal CaseSolution Solution => MainSolution ? CaseSolution.Main : Fixture switch
    {
        "FX-CONTRACTS" => CaseSolution.Contracts,
        "FX-PATHS" => CaseSolution.UnicodePath,
        "FX-CPP" => CaseSolution.Native,
        "FX-MULTI" => CaseSolution.TwoInstances,
        _ => CaseSolution.Main,
    };

    /// <summary>The suite of the catalog. Only a regression case names it, because its ID does not.</summary>
    public string Suite { get => field ?? Id.Split('-')[0]; init; }

    private static string AreaOf(string id) =>
        id.StartsWith("REG-") ? "regression"
        : id.StartsWith("SMK-") ? "smoke"
        : id.Contains("-DT") ? "data"
        : "functional";

    public static string? SkipReason(string area) =>
        area == "performance" && !RunSettings.PerformanceEnabled
            ? $"Performance case: set {RunSettings.PerformanceVariable}=1."
            : null;

    public IReadOnlyCollection<KeyValuePair<string, string>> GetTraits() =>
        [
            new("Id", Id),
            new("Suite", Suite),
            new("Area", Area),
            new("Priority", Priority),
            new("Fixture", Fixture),
            .. Tools.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(part => KeyValuePair.Create("Tool", part))
        ];
}
