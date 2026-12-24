namespace LidGuard.Hooks;

internal sealed record ManagedHookDefinition(string HookEventName, string Command, string ShellName, string StatusMessage, string Matcher);
