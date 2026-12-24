namespace LidGuard.Notifications.Data;

internal sealed record PendingWebhookEvent
{
    public required long WebhookEventIdentifier { get; init; }

    public required string EventType { get; init; }

    public required string Reason { get; init; }

    public required string? UserInterfaceCulture { get; init; }

    public required int? SoftLockedSessionCount { get; init; }

    public required string? Provider { get; init; }

    public required string? ProviderName { get; init; }

    public required string? SessionIdentifier { get; init; }

    public required DateTimeOffset? StartedAtUtc { get; init; }

    public required DateTimeOffset? LastActivityAtUtc { get; init; }

    public required DateTimeOffset? EndedAtUtc { get; init; }

    public required string? EndReason { get; init; }

    public required int? ActiveSessionCount { get; init; }

    public required string? InputPromptPreview { get; init; }

    public required string? LastAssistantMessage { get; init; }

    public required int? ReplyWaitSeconds { get; init; }

    public required DateTimeOffset? ReplyDeadlineUtc { get; init; }

    public required string? WorkingDirectory { get; init; }

    public required string? TranscriptPath { get; init; }

    public required string? StopFollowUpPublicIdentifier { get; init; }

    public required string? StopFollowUpStatus { get; init; }

    public required string? StopFollowUpReplyText { get; init; }

    public required DateTimeOffset ReceivedAtUtc { get; init; }

    public required int AttemptCount { get; init; }
}
