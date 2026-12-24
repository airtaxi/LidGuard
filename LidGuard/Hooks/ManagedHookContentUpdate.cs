namespace LidGuard.Hooks;

/// <summary>Outcome of removing or refreshing LidGuard-managed hooks in configuration file content.</summary>
public sealed record ManagedHookContentUpdate(bool Succeeded, string UpdatedContent, bool Changed, string Message)
{
    public static ManagedHookContentUpdate Success(string updatedContent, bool changed) => new(true, updatedContent, changed, string.Empty);

    public static ManagedHookContentUpdate Failure(string message) => new(false, string.Empty, false, message);
}
