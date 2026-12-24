namespace LidGuard.Notifications.Data;

internal sealed record StopFollowUpActionResult
{
    public required bool Succeeded { get; init; }

    public bool Extended { get; init; }

    public required string Status { get; init; }

    public required string Message { get; init; }

    public DateTimeOffset? DeadlineAtUtc { get; init; }

    public DateTimeOffset? MaximumDeadlineAtUtc { get; init; }

    public DateTimeOffset? ConsumedAtUtc { get; init; }
}
