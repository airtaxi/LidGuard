namespace LidGuard.Notifications.Data;

public sealed record WebhookEventListItem
{
    public required long WebhookEventIdentifier { get; init; }

    public required string EventType { get; init; }

    public required string Reason { get; init; }

    public required int? SoftLockedSessionCount { get; init; }

    public required string? Provider { get; init; }

    public required string? ProviderName { get; init; }

    public required string? SessionIdentifier { get; init; }

    public required string? InputPromptPreview { get; init; }

    public required string? LastAssistantMessagePreview { get; init; }

    public required DateTimeOffset? ReplyDeadlineUtc { get; init; }

    public required DateTimeOffset? StopFollowUpMaximumDeadlineUtc { get; init; }

    public required string? StopFollowUpPublicIdentifier { get; init; }

    public required string? StopFollowUpStatus { get; init; }

    public required string? StopFollowUpReplyPreview { get; init; }

    public required DateTimeOffset ReceivedAtUtc { get; init; }

    public required string Status { get; init; }
}
