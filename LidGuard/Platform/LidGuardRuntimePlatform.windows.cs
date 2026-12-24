using System.Runtime.Versioning;
using LidGuard.Audio;
using LidGuard.Localization;
using LidGuard.Platform;
using LidGuard.Power;
using LidGuard.Results;
using LidGuard.Services;
using LidGuard.Processes;

namespace LidGuard.Platform;

public sealed class LidGuardRuntimePlatform : ILidGuardRuntimePlatform
{
    public bool IsSupported => OperatingSystem.IsWindowsVersionAtLeast(6, 1);

    public string UnsupportedMessage => LocalizationService.GetString("PlatformUnsupportedWindows");

    public LidGuardOperationResult<LidGuardRuntimeServiceSet> CreateRuntimeServiceSet()
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(6, 1)) return LidGuardOperationResult<LidGuardRuntimeServiceSet>.Failure(UnsupportedMessage);

        var postStopSuspendSoundPlayerResult = CreatePostStopSuspendSoundPlayer();
        if (!postStopSuspendSoundPlayerResult.Succeeded) return LidGuardOperationResult<LidGuardRuntimeServiceSet>.Failure(postStopSuspendSoundPlayerResult.Message);

        var systemAudioVolumeControllerResult = CreateSystemAudioVolumeController();
        if (!systemAudioVolumeControllerResult.Succeeded) return LidGuardOperationResult<LidGuardRuntimeServiceSet>.Failure(systemAudioVolumeControllerResult.Message);

        var lidActionService = new LidActionService();
        var lidStateSource = CreateLidStateSource();
        var serviceSet = new LidGuardRuntimeServiceSet
        {
            PowerRequestService = new PowerRequestService(),
            ProcessExitWatcher = new ProcessExitWatcher(),
            LidActionPolicyController = new LidActionPolicyController(lidActionService),
            SystemSuspendService = new SystemSuspendService(),
            PostStopSuspendSoundPlayer = postStopSuspendSoundPlayerResult.Value,
            SystemAudioVolumeController = systemAudioVolumeControllerResult.Value,
            LidStateSource = lidStateSource,
            VisibleDisplayMonitorCountProvider = new VisibleDisplayMonitorCountProvider()
        };

        return LidGuardOperationResult<LidGuardRuntimeServiceSet>.Success(serviceSet);
    }

    public LidGuardOperationResult<IPostStopSuspendSoundPlayer> CreatePostStopSuspendSoundPlayer()
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(6, 1)) return LidGuardOperationResult<IPostStopSuspendSoundPlayer>.Failure(UnsupportedMessage);
        return LidGuardOperationResult<IPostStopSuspendSoundPlayer>.Success(new PostStopSuspendSoundPlayer());
    }

    public LidGuardOperationResult<ISystemAudioVolumeController> CreateSystemAudioVolumeController()
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(6, 1)) return LidGuardOperationResult<ISystemAudioVolumeController>.Failure(UnsupportedMessage);
        return LidGuardOperationResult<ISystemAudioVolumeController>.Success(new SystemAudioVolumeController());
    }

    [SupportedOSPlatform("windows6.1")] private static ILidStateSource CreateLidStateSource() => new LidStateSource();
}
