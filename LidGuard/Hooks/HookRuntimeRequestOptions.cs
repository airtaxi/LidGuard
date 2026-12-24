namespace LidGuard.Hooks;

internal sealed record HookRuntimeRequestOptions
{
    public bool IsProviderSessionEnd { get; init; }

    public string SessionEndReason { get; init; } = string.Empty;

    public bool HasPendingProviderWork { get; init; }

    public string PendingProviderWorkReason { get; init; } = string.Empty;
}
