using LidGuard.Sessions;

namespace LidGuard.Runtime;

internal sealed record PendingSuspendContext
{
    public required AgentProvider Provider { get; init; }

    public required string ProviderName { get; init; }

    public required string SessionIdentifier { get; init; }

    public required string WorkingDirectory { get; init; }

    public required string CommandName { get; init; }

    public string SessionStateReason { get; init; } = string.Empty;

    public bool IsProviderSessionEnd { get; init; }

    public bool SuppressWebhooks { get; init; }

    public string SessionEndReason { get; init; } = string.Empty;

    public DateTimeOffset? ProviderSessionEndedAt { get; init; }

    public string LastAssistantMessage { get; init; } = string.Empty;

    public bool CanReturnStopContinuation { get; init; }

    public bool StopHookAlreadyActive { get; init; }
}
