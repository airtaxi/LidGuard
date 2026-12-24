using LidGuard.Ipc;
using LidGuard.Sessions;

namespace LidGuard.Runtime;

internal sealed record SuspendOperation(PendingSuspendContext Context, LidGuardSessionSnapshot Snapshot, string EventName)
{
    public void AppendLog(string eventNameSuffix, LidGuardPipeResponse response) => LidGuardRuntimeLogWriter.AppendSessionLog($"{EventName}-{eventNameSuffix}", Context, response, Snapshot);
}
