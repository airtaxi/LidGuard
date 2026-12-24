using LidGuard.Power;
using LidGuard.Services;

namespace LidGuard.Platform;

public sealed class LidGuardRuntimeServiceSet : IDisposable
{
    public required IPowerRequestService PowerRequestService { get; init; }

    public required IProcessExitWatcher ProcessExitWatcher { get; init; }

    public required LidActionPolicyController LidActionPolicyController { get; init; }

    public required ISystemSuspendService SystemSuspendService { get; init; }

    public required IPostStopSuspendSoundPlayer PostStopSuspendSoundPlayer { get; init; }

    public required ISystemAudioVolumeController SystemAudioVolumeController { get; init; }

    public required ILidStateSource LidStateSource { get; init; }

    public required IVisibleDisplayMonitorCountProvider VisibleDisplayMonitorCountProvider { get; init; }

    public void Dispose()
    {
        LidActionPolicyController.Dispose();
        if (LidStateSource is IDisposable disposableLidStateSource) disposableLidStateSource.Dispose();
    }
}
