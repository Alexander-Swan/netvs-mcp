namespace NetVsMcp.E2E.Infrastructure.Running;

/// <summary>How much a failure matters: P0 blocks a release.</summary>
public enum Priority
{
    P0,
    P1,
    P2,
}

/// <summary>The solution and the running program a case needs.</summary>
public enum Fixture
{
    None,
    Console,
    Full,
    Contracts,
    Multi,
    Paths,
    Tests,
    Tracepoints,
    VisualBasic,
    FSharp,
    Cpp,
    WinForms,
    Wpf,
    Web,
    Blazor,
    Locale,
}

internal static class FixtureNames
{
    /// <summary>The name of the fixture in the catalog and in the fixture values.</summary>
    public static string CatalogName(this Fixture fixture) => fixture switch
    {
        Fixture.Tracepoints => "FX-TP",
        Fixture.VisualBasic => "FX-VB",
        Fixture.FSharp => "FX-FS",
        _ => "FX-" + fixture.ToString().ToUpperInvariant(),
    };
}
