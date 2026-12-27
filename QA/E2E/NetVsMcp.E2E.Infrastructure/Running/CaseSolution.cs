namespace NetVsMcp.E2E.Infrastructure.Running;

/// <summary>
/// The solution a case works in, in the order of a run. Cases of one solution run together, so that it is opened once.
/// </summary>
internal enum CaseSolution
{
    Main,
    Contracts,
    UnicodePath,
    Native,
    TwoInstances,
}
