using NetVsMcp.Contracts.Sessions;

namespace NetVsMcp.Contracts.Diagnostics;

public enum BrokerDoctorSeverity
{
    Info,
    Warning,
    Error
}

public sealed record BrokerDoctorCheck(
    string Name,
    BrokerDoctorSeverity Severity,
    bool Passed,
    string Message);

public sealed record BrokerDoctorResult(
    bool Healthy,
    string Summary,
    BrokerStatus Status,
    IReadOnlyCollection<BrokerDoctorCheck> Checks);
