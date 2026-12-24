namespace LidGuard.Ipc;

internal sealed record LidGuardPipeResponseMessage(string Text, string Code = "", string[] Arguments = null);
