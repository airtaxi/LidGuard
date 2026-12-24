using LidGuard.Audio;
using LidGuard.Localization;
using LidGuard.Results;
using LidGuard.Services;
using LidGuard.Power;
using LidGuard.Processes;

namespace LidGuard.Platform;

public sealed class LidGuardRuntimePlatform : ILidGuardRuntimePlatform
{
    public bool IsSupported => OperatingSystem.IsLinux();

    public string UnsupportedMessage => LocalizationService.GetString("PlatformUnsupportedLinux");

    public LidGuardOperationResult<LidGuardRuntimeServiceSet> CreateRuntimeServiceSet()
    {
        var postStopSuspendSoundPlayerResult = CreatePostStopSuspendSoundPlayer();
        if (!postStopSuspendSoundPlayerResult.Succeeded) return LidGuardOperationResult<LidGuardRuntimeServiceSet>.Failure(postStopSuspendSoundPlayerResult.Message);

        var systemAudioVolumeControllerResult = CreateSystemAudioVolumeController();
        if (!systemAudioVolumeControllerResult.Succeeded) return LidGuardOperationResult<LidGuardRuntimeServiceSet>.Failure(systemAudioVolumeControllerResult.Message);

        var lidActionService = new LidActionService();
        var serviceSet = new LidGuardRuntimeServiceSet
        {
            PowerRequestService = new PowerRequestService(),
            ProcessExitWatcher = new ProcessExitWatcher(),
            LidActionPolicyController = new LidActionPolicyController(lidActionService),
            SystemSuspendService = new SystemSuspendService(),
            PostStopSuspendSoundPlayer = postStopSuspendSoundPlayerResult.Value,
            SystemAudioVolumeController = systemAudioVolumeControllerResult.Value,
            LidStateSource = new LidStateSource(),
            VisibleDisplayMonitorCountProvider = new VisibleDisplayMonitorCountProvider()
        };

        return LidGuardOperationResult<LidGuardRuntimeServiceSet>.Success(serviceSet);
    }

    public LidGuardOperationResult<IPostStopSuspendSoundPlayer> CreatePostStopSuspendSoundPlayer() => LidGuardOperationResult<IPostStopSuspendSoundPlayer>.Success(new PostStopSuspendSoundPlayer());

    public LidGuardOperationResult<ISystemAudioVolumeController> CreateSystemAudioVolumeController() => LidGuardOperationResult<ISystemAudioVolumeController>.Success(new SystemAudioVolumeController());
}
