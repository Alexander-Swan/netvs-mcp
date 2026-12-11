namespace NetVsMcp.Contracts.Sessions;

public sealed record SessionAutomationControl(string SessionId, bool Paused, string? ActiveMethod);
