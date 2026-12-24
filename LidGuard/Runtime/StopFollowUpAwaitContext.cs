using LidGuard.Ipc;

namespace LidGuard.Runtime;

internal sealed record StopFollowUpAwaitContext
{
    public required SuspendOperation SuspendOperation { get; init; }

    public required LidGuardPipeResponse ScheduledResponse { get; init; }

    public required int ActiveSessionCount { get; init; }

    public required string FollowUpWebhookUrl { get; init; }

    public required int ReplyWaitSeconds { get; init; }

    public required CancellationTokenSource PendingSuspendCancellationTokenSource { get; init; }

    public TaskCompletionSource<bool> FollowUpStartReadySource { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public TaskCompletionSource FollowUpCompletedSource { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
}
