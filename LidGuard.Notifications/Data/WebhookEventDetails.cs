namespace LidGuard.Notifications.Data;

public sealed record WebhookEventDetails
{
    public required long WebhookEventIdentifier { get; init; }

    public required string? UserInterfaceCulture { get; init; }

    public required DateTimeOffset? StartedAtUtc { get; init; }

    public required DateTimeOffset? LastActivityAtUtc { get; init; }

    public required DateTimeOffset? EndedAtUtc { get; init; }

    public required string? EndReason { get; init; }

    public required int? ActiveSessionCount { get; init; }

    public required string? WorkingDirectory { get; init; }

    public required string? TranscriptPath { get; init; }

    public required DateTimeOffset? StopFollowUpDeadlineAtUtc { get; init; }

    public required DateTimeOffset? StopFollowUpMaximumDeadlineAtUtc { get; init; }

    public required DateTimeOffset? StopFollowUpRepliedAtUtc { get; init; }

    public required DateTimeOffset? StopFollowUpConsumedAtUtc { get; init; }

    public required DateTimeOffset? ProcessedAtUtc { get; init; }

    public required int AttemptCount { get; init; }

    public required int DeliveryCount { get; init; }

    public required int SuccessCount { get; init; }

    public required int PermanentFailureCount { get; init; }

    public required int TransientFailureCount { get; init; }

    public required string? LastError { get; init; }

    public required string? LastAssistantMessage { get; init; }
}
