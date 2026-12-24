namespace LidGuard.Runtime;

/// <summary>Stop follow-up state reported to the hook. A non-null continuation prompt asks the provider to keep working.</summary>
internal sealed record StopFollowUpOutcome(string Status, string ContinuationPrompt = null)
{
    public bool IsContinuationRequested => ContinuationPrompt is not null;
}
