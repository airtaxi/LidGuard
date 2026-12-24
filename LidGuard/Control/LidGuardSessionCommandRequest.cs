using LidGuard.Sessions;

namespace LidGuard.Control;

internal sealed record LidGuardSessionCommandRequest
{
    public required string CommandName { get; init; }

    public required AgentProvider Provider { get; init; }

    public required string ProviderName { get; init; }

    public required string SessionIdentifier { get; init; }

    public string WorkingDirectory { get; init; } = string.Empty;

    public int WatchedProcessIdentifier { get; init; }

    public string SessionStateReason { get; init; } = string.Empty;

    public bool IsProviderSessionEnd { get; init; }

    public string SessionEndReason { get; init; } = string.Empty;

    public bool IncludeStoredSettings { get; init; }

    public bool StartRuntimeIfUnavailable { get; init; }

    public bool AllowRuntimeUnavailableAsSuccess { get; init; }
}
