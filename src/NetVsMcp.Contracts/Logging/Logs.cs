namespace NetVsMcp.Contracts.Logging;

public enum BrokerLogLevel
{
    Debug,
    Info,
    Warning,
    Error
}

public sealed record BrokerLogEntry(
    string Path,
    string Name,
    DateTimeOffset LastWriteUtc,
    long Length,
    string Text,
    /// <summary>True if <see cref="Text"/> was cut off by a max-size limit rather than being the whole file.</summary>
    bool Truncated);

public sealed record BrokerLogResult(
    string LogsDirectory,
    IReadOnlyCollection<BrokerLogEntry> Files);
