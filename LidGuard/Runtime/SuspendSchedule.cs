using LidGuard.Ipc;
using LidGuard.Power;

namespace LidGuard.Runtime;

internal sealed record SuspendSchedule(SystemSuspendMode SuspendMode, int DelaySeconds, string ReasonCode)
{
    /// <summary>Returns the schedule reported by the response, or null when the response did not schedule a suspend.</summary>
    public static SuspendSchedule FromResponse(LidGuardPipeResponse response) => response.SuspendScheduled ? new SuspendSchedule(response.SuspendMode, response.SuspendDelaySeconds, response.SuspendReasonCode) : null;
}
