using System.ComponentModel;
using LidGuard.Mcp.Models;
using LidGuard.Power;
using LidGuard.Sessions;
using LidGuard.Settings;
using LidGuard.Control;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace LidGuard.Mcp.Tools;

[McpServerToolType]
public sealed class LidGuardSettingsMcpTools(LidGuardControlService controlService)
{
    [McpServerTool(
        Name = "get_settings_status",
        ReadOnly = true,
        Destructive = false,
        Idempotent = true,
        OpenWorld = false,
        UseStructuredContent = true),
     Description("Read the stored LidGuard settings file and, when available, the active LidGuard runtime settings, lid state, and session list.")]
    public async Task<LidGuardSettingsStatusToolResponse> GetSettingsStatus(CancellationToken cancellationToken)
    {
        var result = await controlService.GetStatusAsync(cancellationToken);
        if (!result.Succeeded) throw new McpException(result.Message);

        return new LidGuardSettingsStatusToolResponse
        {
            Summary = CreateStatusSummary(result.Value),
            Snapshot = result.Value
        };
    }

    [McpServerTool(
        Name = "list_sessions",
        ReadOnly = true,
        Destructive = false,
        Idempotent = true,
        OpenWorld = false,
        UseStructuredContent = true),
     Description("List the active LidGuard sessions and runtime lid/session state without returning the full settings payload.")]
    public async Task<LidGuardSessionListToolResponse> ListSessions(CancellationToken cancellationToken)
    {
        var result = await controlService.GetStatusAsync(cancellationToken);
        if (!result.Succeeded) throw new McpException(result.Message);

        return new LidGuardSessionListToolResponse
        {
            Summary = CreateSessionListSummary(result.Value),
            RuntimeReachable = result.Value.RuntimeReachable,
            RuntimeUnavailable = result.Value.RuntimeUnavailable,
            RuntimeMessage = result.Value.RuntimeMessage,
            ActiveSessionCount = result.Value.ActiveSessionCount,
            LidSwitchState = result.Value.LidSwitchState,
            VisibleDisplayMonitorCount = result.Value.VisibleDisplayMonitorCount,
            Sessions = result.Value.Sessions
        };
    }

    [McpServerTool(
        Name = "update_settings",
        Destructive = false,
        Idempotent = true,
        OpenWorld = false,
        UseStructuredContent = true),
     Description("Update one or more LidGuard settings in a single call, save them to the LidGuard settings file, and try to sync a running runtime without starting one.")]
#if !LIDGUARD_LINUX && !LIDGUARD_MACOS
    public async Task<LidGuardSettingsUpdateToolResponse> UpdateSettings([Description("Reset all settings to LidGuard defaults before applying any other provided values.")] bool resetToDefaults = false, [Description("Set whether LidGuard prevents normal system sleep while sessions are active. Omit to keep the current value.")] bool? preventSystemSleep = null, [Description("Set whether LidGuard requests away mode while sessions are active. Omit to keep the current value.")] bool? preventAwayModeSleep = null, [Description("Set whether LidGuard prevents display sleep while sessions are active. Omit to keep the current value.")] bool? preventDisplaySleep = null, [Description("Set whether LidGuard temporarily changes the active power plan lid action to Do Nothing. Omit to keep the current value.")] bool? changeLidAction = null, [Description("Set whether LidGuard skips the suspend procedure when the active lid close action is already Do Nothing on the current power connection. Windows and macOS only. On macOS, Do Nothing means the pmset disablesleep setting is already enabled. Omit to keep the current value.")] bool? skipSuspendWhenLidCloseDoesNothing = null, [Description("Set whether LidGuard watches the resolved parent process and cleans up when that process exits. Omit to keep the current value.")] bool? watchParentProcess = null, [Description("Set the inactive session timeout in minutes. Pass off or an empty string to disable it, pass an integer of at least 1 to enable it, or omit to keep the current value.")] string sessionTimeoutMinutes = null, [Description("Set how long LidGuard stays running after all sessions end and cleanup is finished. Pass off or an empty string to keep the runtime alive, pass 0 to exit immediately, pass a positive integer to wait that many minutes, or omit to keep the current value.")] string serverRuntimeCleanupDelayMinutes = null, [Description("Set whether LidGuard should request Emergency Hibernation when the guarded system temperature reaches the configured high-temperature threshold while the lid is closed. Omit to keep the current value.")] bool? emergencyHibernationOnHighTemperature = null, [Description("Set whether Emergency Hibernation uses the lowest, average, or highest available temperature sensor value. Allowed values: Low, Average, or High. Omit to keep the current value.")] EmergencyHibernationTemperatureMode? emergencyHibernationTemperatureMode = null, [Description("Set the Emergency Hibernation temperature threshold in Celsius. Stored and runtime values are clamped to 70 through 110. Omit to keep the current value.")] int? emergencyHibernationTemperatureCelsius = null, [Description("Set whether LidGuard requests sleep or hibernate after the last session stops while the lid is closed. Omit to keep the current value.")] SystemSuspendMode? suspendMode = null, [Description("Set the safety delay before sleep/hibernate or ask-before-sleep reply waiting can begin after the last session stops, so immediately-following prompts can arrive first. Use 0 for immediate sleep or hibernate when reply waiting is off. Omit to keep the current value.")] int? postStopSuspendDelaySeconds = null, [Description("Set the sleep or hibernate warning sound. Use off or an empty string to disable it. Supported system sound names are Asterisk, Beep, Exclamation, Hand, and Question. You can also pass a path to a playable .wav file. Omit to keep the current value.")] string postStopSuspendSound = null, [Description("Set the optional temporary output volume percent used while the sleep or hibernate warning sound plays. Pass off or an empty string to disable it, pass 1 through 100 to enable it, or omit to keep the current value.")] string postStopSuspendSoundVolumeOverridePercent = null, [Description("Set how many recent suspend history entries LidGuard retains. Pass off or an empty string to disable recording, pass an integer of at least 1 to enable it, or omit to keep the current value.")] string suspendHistoryEntryCount = null, [Description("Set the webhook URL LidGuard POSTs before requesting sleep or hibernate. Pass an empty string to disable it. Omit to keep the current value.")] string preSuspendWebhookUrl = null, [Description("Set the webhook URL LidGuard POSTs after a session completes normally when LidGuard is not about to sleep or hibernate. Pass an empty string to disable it. Omit to keep the current value.")] string postSessionEndWebhookUrl = null, [Description("Set the webhook URL for the closed-lid ask-me-before-sleeping notification. Pass an empty string to disable it. Omit to keep the current value.")] string closedLidStopFollowUpWebhookUrl = null, [Description("Set how many seconds LidGuard waits for a reply after sending the closed-lid ask-me-before-sleeping notification. Use 0 to disable reply waiting, or 20 or more when it is enabled. Defaults to 180. Omit to keep the current value.")] int? closedLidStopFollowUpDelaySeconds = null, [Description("Set the sound LidGuard plays once after the ask-before-sleep reply webhook starts and its poll URL is valid. Use off or an empty string to disable it. Supported system sound names are Asterisk, Beep, Exclamation, Hand, and Question. You can also pass a path to a playable .wav file. Omit to keep the current value.")] string closedLidStopFollowUpSound = null, [Description("Set the optional temporary output volume percent used while the ask-before-sleep reply wait sound plays. Pass off or an empty string to disable it, pass 1 through 100 to enable it, or omit to keep the current value.")] string closedLidStopFollowUpSoundVolumeOverridePercent = null, [Description("Set whether LidGuard asks again after a reply keeps a closed-lid session working and the provider later tries to finish again. Omit to keep the current value.")] bool? repeatClosedLidStopFollowUp = null, [Description("Set the PermissionRequest behavior while the lid is closed. Deny and Allow return structured hook decisions; Ask soft-locks the session and returns empty stdout so the provider asks normally. Omit to keep the current value.")] ClosedLidPermissionRequestDecision? closedLidPermissionRequestDecision = null, [Description("Set the reason text Windows shows for LidGuard's sleep prevention. Pass an empty string to restore LidGuard's default reason text. Omit to keep the current value.")] string powerRequestReason = null, CancellationToken cancellationToken = default)
#else
    public async Task<LidGuardSettingsUpdateToolResponse> UpdateSettings([Description("Reset all settings to LidGuard defaults before applying any other provided values.")] bool resetToDefaults = false, [Description("Set whether LidGuard prevents normal system sleep while sessions are active. Omit to keep the current value.")] bool? preventSystemSleep = null, [Description("Set whether LidGuard prevents display sleep while sessions are active. Omit to keep the current value.")] bool? preventDisplaySleep = null, [Description("Set whether LidGuard temporarily changes the active power plan lid action to Do Nothing. Omit to keep the current value.")] bool? changeLidAction = null, [Description("Set whether LidGuard skips the suspend procedure when the active lid close action is already Do Nothing on the current power connection. Windows and macOS only. On macOS, Do Nothing means the pmset disablesleep setting is already enabled. Omit to keep the current value.")] bool? skipSuspendWhenLidCloseDoesNothing = null, [Description("Set whether LidGuard watches the resolved parent process and cleans up when that process exits. Omit to keep the current value.")] bool? watchParentProcess = null, [Description("Set the inactive session timeout in minutes. Pass off or an empty string to disable it, pass an integer of at least 1 to enable it, or omit to keep the current value.")] string sessionTimeoutMinutes = null, [Description("Set how long LidGuard stays running after all sessions end and cleanup is finished. Pass off or an empty string to keep the runtime alive, pass 0 to exit immediately, pass a positive integer to wait that many minutes, or omit to keep the current value.")] string serverRuntimeCleanupDelayMinutes = null, [Description("Set whether LidGuard should request Emergency Hibernation when the guarded system temperature reaches the configured high-temperature threshold while the lid is closed. Omit to keep the current value.")] bool? emergencyHibernationOnHighTemperature = null, [Description("Set whether Emergency Hibernation uses the lowest, average, or highest available temperature sensor value. Allowed values: Low, Average, or High. Omit to keep the current value.")] EmergencyHibernationTemperatureMode? emergencyHibernationTemperatureMode = null, [Description("Set the Emergency Hibernation temperature threshold in Celsius. Stored and runtime values are clamped to 70 through 110. Omit to keep the current value.")] int? emergencyHibernationTemperatureCelsius = null, [Description("Set whether LidGuard requests sleep or hibernate after the last session stops while the lid is closed. Omit to keep the current value.")] SystemSuspendMode? suspendMode = null, [Description("Set the safety delay before sleep/hibernate or ask-before-sleep reply waiting can begin after the last session stops, so immediately-following prompts can arrive first. Use 0 for immediate sleep or hibernate when reply waiting is off. Omit to keep the current value.")] int? postStopSuspendDelaySeconds = null, [Description("Set the sleep or hibernate warning sound. Use off or an empty string to disable it. Supported system sound names are Asterisk, Beep, Exclamation, Hand, and Question. You can also pass a path to a playable .wav file. Omit to keep the current value.")] string postStopSuspendSound = null, [Description("Set the optional temporary output volume percent used while the sleep or hibernate warning sound plays. Pass off or an empty string to disable it, pass 1 through 100 to enable it, or omit to keep the current value.")] string postStopSuspendSoundVolumeOverridePercent = null, [Description("Set how many recent suspend history entries LidGuard retains. Pass off or an empty string to disable recording, pass an integer of at least 1 to enable it, or omit to keep the current value.")] string suspendHistoryEntryCount = null, [Description("Set the webhook URL LidGuard POSTs before requesting sleep or hibernate. Pass an empty string to disable it. Omit to keep the current value.")] string preSuspendWebhookUrl = null, [Description("Set the webhook URL LidGuard POSTs after a session completes normally when LidGuard is not about to sleep or hibernate. Pass an empty string to disable it. Omit to keep the current value.")] string postSessionEndWebhookUrl = null, [Description("Set the webhook URL for the closed-lid ask-me-before-sleeping notification. Pass an empty string to disable it. Omit to keep the current value.")] string closedLidStopFollowUpWebhookUrl = null, [Description("Set how many seconds LidGuard waits for a reply after sending the closed-lid ask-me-before-sleeping notification. Use 0 to disable reply waiting, or 20 or more when it is enabled. Defaults to 180. Omit to keep the current value.")] int? closedLidStopFollowUpDelaySeconds = null, [Description("Set the sound LidGuard plays once after the ask-before-sleep reply webhook starts and its poll URL is valid. Use off or an empty string to disable it. Supported system sound names are Asterisk, Beep, Exclamation, Hand, and Question. You can also pass a path to a playable .wav file. Omit to keep the current value.")] string closedLidStopFollowUpSound = null, [Description("Set the optional temporary output volume percent used while the ask-before-sleep reply wait sound plays. Pass off or an empty string to disable it, pass 1 through 100 to enable it, or omit to keep the current value.")] string closedLidStopFollowUpSoundVolumeOverridePercent = null, [Description("Set whether LidGuard asks again after a reply keeps a closed-lid session working and the provider later tries to finish again. Omit to keep the current value.")] bool? repeatClosedLidStopFollowUp = null, [Description("Set the PermissionRequest behavior while the lid is closed. Deny and Allow return structured hook decisions; Ask soft-locks the session and returns empty stdout so the provider asks normally. Omit to keep the current value.")] ClosedLidPermissionRequestDecision? closedLidPermissionRequestDecision = null, [Description("Set the reason text Windows shows for LidGuard's sleep prevention. Pass an empty string to restore LidGuard's default reason text. Omit to keep the current value.")] string powerRequestReason = null, CancellationToken cancellationToken = default)
#endif
    {
        if (!TryParsePostStopSuspendSoundVolumeOverridePercent(postStopSuspendSoundVolumeOverridePercent, out var hasPostStopSuspendSoundVolumeOverridePercent, out var parsedPostStopSuspendSoundVolumeOverridePercent, out var volumeOverrideMessage)) throw new McpException(volumeOverrideMessage);

        if (!TryParseClosedLidStopFollowUpSoundVolumeOverridePercent(closedLidStopFollowUpSoundVolumeOverridePercent, out var hasClosedLidStopFollowUpSoundVolumeOverridePercent, out var parsedClosedLidStopFollowUpSoundVolumeOverridePercent, out var closedLidStopFollowUpVolumeOverrideMessage)) throw new McpException(closedLidStopFollowUpVolumeOverrideMessage);

        if (!TryParseSuspendHistoryEntryCount(suspendHistoryEntryCount, out var hasSuspendHistoryEntryCount, out var parsedSuspendHistoryEntryCount, out var suspendHistoryMessage)) throw new McpException(suspendHistoryMessage);

        if (!TryParseSessionTimeoutMinutes(sessionTimeoutMinutes, out var hasSessionTimeoutMinutes, out var parsedSessionTimeoutMinutes, out var sessionTimeoutMessage)) throw new McpException(sessionTimeoutMessage);

        if (!TryParseServerRuntimeCleanupDelayMinutes(serverRuntimeCleanupDelayMinutes, out var hasServerRuntimeCleanupDelayMinutes, out var parsedServerRuntimeCleanupDelayMinutes, out var serverRuntimeCleanupMessage)) throw new McpException(serverRuntimeCleanupMessage);

        var settingsPatch = new LidGuardSettingsPatch
        {
            ResetToDefaults = resetToDefaults,
            PreventSystemSleep = preventSystemSleep,
#if !LIDGUARD_LINUX && !LIDGUARD_MACOS
            PreventAwayModeSleep = preventAwayModeSleep,
#endif
            PreventDisplaySleep = preventDisplaySleep,
            ChangeLidAction = changeLidAction,
#if !LIDGUARD_LINUX
            SkipSuspendWhenLidCloseDoesNothing = skipSuspendWhenLidCloseDoesNothing,
#endif
            WatchParentProcess = watchParentProcess,
            HasSessionTimeoutMinutes = hasSessionTimeoutMinutes,
            SessionTimeoutMinutes = parsedSessionTimeoutMinutes,
            HasServerRuntimeCleanupDelayMinutes = hasServerRuntimeCleanupDelayMinutes,
            ServerRuntimeCleanupDelayMinutes = parsedServerRuntimeCleanupDelayMinutes,
            EmergencyHibernationOnHighTemperature = emergencyHibernationOnHighTemperature,
            EmergencyHibernationTemperatureMode = emergencyHibernationTemperatureMode,
            EmergencyHibernationTemperatureCelsius = emergencyHibernationTemperatureCelsius,
            SuspendMode = suspendMode,
            PostStopSuspendDelaySeconds = postStopSuspendDelaySeconds,
            PostStopSuspendSound = postStopSuspendSound,
            HasPostStopSuspendSoundVolumeOverridePercent = hasPostStopSuspendSoundVolumeOverridePercent,
            PostStopSuspendSoundVolumeOverridePercent = parsedPostStopSuspendSoundVolumeOverridePercent,
            ClosedLidStopFollowUpSound = closedLidStopFollowUpSound,
            HasClosedLidStopFollowUpSoundVolumeOverridePercent = hasClosedLidStopFollowUpSoundVolumeOverridePercent,
            ClosedLidStopFollowUpSoundVolumeOverridePercent = parsedClosedLidStopFollowUpSoundVolumeOverridePercent,
            HasSuspendHistoryEntryCount = hasSuspendHistoryEntryCount,
            SuspendHistoryEntryCount = parsedSuspendHistoryEntryCount,
            PreSuspendWebhookUrl = preSuspendWebhookUrl,
            PostSessionEndWebhookUrl = postSessionEndWebhookUrl,
            ClosedLidStopFollowUpWebhookUrl = closedLidStopFollowUpWebhookUrl,
            ClosedLidStopFollowUpDelaySeconds = closedLidStopFollowUpDelaySeconds,
            RepeatClosedLidStopFollowUp = repeatClosedLidStopFollowUp,
            ClosedLidPermissionRequestDecision = closedLidPermissionRequestDecision,
            PowerRequestReason = powerRequestReason
        };

        var result = await controlService.UpdateSettingsAsync(settingsPatch, cancellationToken);
        if (!result.Succeeded) throw new McpException(result.Message);

        return new LidGuardSettingsUpdateToolResponse
        {
            Summary = CreateUpdateSummary(result.Value),
            ResetToDefaults = result.Value.ResetToDefaults,
            HadEffectiveChanges = result.Value.HadEffectiveChanges,
            AppliedChanges = result.Value.AppliedChanges,
            PreviousStoredSettings = result.Value.PreviousStoredSettings,
            UpdatedStoredSettings = result.Value.UpdatedStoredSettings,
            Snapshot = result.Value.Snapshot
        };
    }

    private static bool TryParsePostStopSuspendSoundVolumeOverridePercent(string configuredValue, out bool hasPostStopSuspendSoundVolumeOverridePercent, out int? postStopSuspendSoundVolumeOverridePercent, out string message)
    {
        hasPostStopSuspendSoundVolumeOverridePercent = false;
        postStopSuspendSoundVolumeOverridePercent = null;
        message = string.Empty;
        if (configuredValue is null) return true;

        hasPostStopSuspendSoundVolumeOverridePercent = true;
        if (string.IsNullOrWhiteSpace(configuredValue) || configuredValue.Trim().Equals("off", StringComparison.OrdinalIgnoreCase)) return true;
        if (int.TryParse(configuredValue.Trim(), out var parsedValue) && LidGuardSettings.IsValidPostStopSuspendSoundVolumeOverridePercent(parsedValue))
        {
            postStopSuspendSoundVolumeOverridePercent = parsedValue;
            return true;
        }

        message =
            $"postStopSuspendSoundVolumeOverridePercent must be off or an integer from {LidGuardSettings.MinimumPostStopSuspendSoundVolumeOverridePercent} through {LidGuardSettings.MaximumPostStopSuspendSoundVolumeOverridePercent}.";
        return false;
    }

    private static bool TryParseClosedLidStopFollowUpSoundVolumeOverridePercent(string configuredValue, out bool hasClosedLidStopFollowUpSoundVolumeOverridePercent, out int? closedLidStopFollowUpSoundVolumeOverridePercent, out string message)
    {
        hasClosedLidStopFollowUpSoundVolumeOverridePercent = false;
        closedLidStopFollowUpSoundVolumeOverridePercent = null;
        message = string.Empty;
        if (configuredValue is null) return true;

        hasClosedLidStopFollowUpSoundVolumeOverridePercent = true;
        if (string.IsNullOrWhiteSpace(configuredValue) || configuredValue.Trim().Equals("off", StringComparison.OrdinalIgnoreCase)) return true;
        if (int.TryParse(configuredValue.Trim(), out var parsedValue) && LidGuardSettings.IsValidClosedLidStopFollowUpSoundVolumeOverridePercent(parsedValue))
        {
            closedLidStopFollowUpSoundVolumeOverridePercent = parsedValue;
            return true;
        }

        message =
            $"closedLidStopFollowUpSoundVolumeOverridePercent must be off or an integer from {LidGuardSettings.MinimumPostStopSuspendSoundVolumeOverridePercent} through {LidGuardSettings.MaximumPostStopSuspendSoundVolumeOverridePercent}.";
        return false;
    }

    private static bool TryParseSuspendHistoryEntryCount(string configuredValue, out bool hasSuspendHistoryEntryCount, out int? suspendHistoryEntryCount, out string message)
    {
        hasSuspendHistoryEntryCount = false;
        suspendHistoryEntryCount = null;
        message = string.Empty;
        if (configuredValue is null) return true;

        hasSuspendHistoryEntryCount = true;
        if (string.IsNullOrWhiteSpace(configuredValue) || configuredValue.Trim().Equals("off", StringComparison.OrdinalIgnoreCase)) return true;
        if (int.TryParse(configuredValue.Trim(), out var parsedValue) && LidGuardSettings.IsValidSuspendHistoryEntryCount(parsedValue))
        {
            suspendHistoryEntryCount = parsedValue;
            return true;
        }

        message = $"suspendHistoryEntryCount must be off or an integer of at least {LidGuardSettings.MinimumSuspendHistoryEntryCount}.";
        return false;
    }

    private static bool TryParseSessionTimeoutMinutes(string configuredValue, out bool hasSessionTimeoutMinutes, out int? sessionTimeoutMinutes, out string message)
    {
        hasSessionTimeoutMinutes = false;
        sessionTimeoutMinutes = null;
        message = string.Empty;
        if (configuredValue is null) return true;

        hasSessionTimeoutMinutes = true;
        if (string.IsNullOrWhiteSpace(configuredValue) || configuredValue.Trim().Equals("off", StringComparison.OrdinalIgnoreCase)) return true;
        if (int.TryParse(configuredValue.Trim(), out var parsedValue) && LidGuardSettings.IsValidSessionTimeoutMinutes(parsedValue))
        {
            sessionTimeoutMinutes = parsedValue;
            return true;
        }

        message = $"sessionTimeoutMinutes must be off or an integer of at least {LidGuardSettings.MinimumSessionTimeoutMinutes}.";
        return false;
    }

    private static bool TryParseServerRuntimeCleanupDelayMinutes(string configuredValue, out bool hasServerRuntimeCleanupDelayMinutes, out int? serverRuntimeCleanupDelayMinutes, out string message)
    {
        hasServerRuntimeCleanupDelayMinutes = false;
        serverRuntimeCleanupDelayMinutes = null;
        message = string.Empty;
        if (configuredValue is null) return true;

        hasServerRuntimeCleanupDelayMinutes = true;
        if (string.IsNullOrWhiteSpace(configuredValue) || configuredValue.Trim().Equals("off", StringComparison.OrdinalIgnoreCase)) return true;
        if (int.TryParse(configuredValue.Trim(), out var parsedValue) && LidGuardSettings.IsValidServerRuntimeCleanupDelayMinutes(parsedValue))
        {
            serverRuntimeCleanupDelayMinutes = parsedValue;
            return true;
        }

        message = $"serverRuntimeCleanupDelayMinutes must be off to disable automatic runtime exit or an integer of at least {LidGuardSettings.MinimumServerRuntimeCleanupDelayMinutes}.";
        return false;
    }

    [McpServerTool(
        Name = "remove_session",
        Destructive = true,
        Idempotent = true,
        OpenWorld = false,
        UseStructuredContent = true),
     Description("Remove one or more active LidGuard sessions by session identifier. When provider is omitted, LidGuard removes every active session whose session identifier matches. When provider is mcp, you can also pass providerName to remove only one MCP-backed provider's session.")]
    public async Task<LidGuardSessionRemovalToolResponse> RemoveSession([Description("The session identifier to remove.")] string sessionIdentifier, [Description("Optional provider filter. Omit to remove matching sessions across all providers.")] AgentProvider? provider = null, [Description("Optional provider name filter used only when provider is mcp. Omit it to remove every MCP-backed session that shares the same session identifier.")] string providerName = null, CancellationToken cancellationToken = default)
    {
        var result = await controlService.RemoveSessionAsync(sessionIdentifier, provider, providerName, cancellationToken);
        if (!result.Succeeded) throw new McpException(result.Message);

        return new LidGuardSessionRemovalToolResponse
        {
            Summary = CreateSessionRemovalSummary(result.Value),
            RequestedSessionIdentifier = result.Value.RequestedSessionIdentifier,
            HasProviderFilter = result.Value.HasProviderFilter,
            RequestedProvider = result.Value.RequestedProvider,
            HasProviderNameFilter = result.Value.HasProviderNameFilter,
            RequestedProviderName = result.Value.RequestedProviderName,
            RemovedSessions = result.Value.RemovedSessions,
            Snapshot = result.Value.Snapshot
        };
    }

    [McpServerTool(
        Name = "set_session_soft_lock",
        Destructive = false,
        Idempotent = true,
        OpenWorld = false,
        UseStructuredContent = true),
     Description("Mark an existing LidGuard session as soft-locked. A soft-locked session stays tracked, but it stops keeping the machine awake. Use this before you finish a turn because you need the user's next input. This tool does not end the turn for you; after calling it, end or hand back the conversation yourself.")]
    public async Task<LidGuardSessionCommandToolResponse> SetSessionSoftLock([Description("The provider whose active LidGuard session should become soft-locked.")] AgentProvider provider, [Description("The session identifier to soft-lock.")] string sessionIdentifier, [Description("The reason why the session is becoming soft-locked, such as waiting_for_user_input.")] string reason, [Description("Required when provider is mcp so LidGuard can distinguish which MCP-backed provider owns the session.")] string providerName = null, CancellationToken cancellationToken = default)
    {
        var result = await controlService.SetSessionSoftLockAsync(sessionIdentifier, provider, providerName, reason, cancellationToken);
        if (!result.Succeeded) throw new McpException(result.Message);

        return CreateSessionCommandToolResponse(result.Value);
    }

    [McpServerTool(
        Name = "clear_session_soft_lock",
        Destructive = false,
        Idempotent = true,
        OpenWorld = false,
        UseStructuredContent = true),
     Description("Clear a previous soft lock when autonomous work resumes on an existing LidGuard session. Call this before continuing work on the same session after the user replies or the waiting condition is resolved.")]
    public async Task<LidGuardSessionCommandToolResponse> ClearSessionSoftLock([Description("The provider whose active LidGuard session should become active again.")] AgentProvider provider, [Description("The session identifier whose soft lock should be cleared.")] string sessionIdentifier, [Description("Optional reason describing why the session is active again, such as resumed_after_user_reply.")] string reason = null, [Description("Required when provider is mcp so LidGuard can distinguish which MCP-backed provider owns the session.")] string providerName = null, CancellationToken cancellationToken = default)
    {
        var result = await controlService.ClearSessionSoftLockAsync(sessionIdentifier, provider, providerName, reason, cancellationToken);
        if (!result.Succeeded) throw new McpException(result.Message);

        return CreateSessionCommandToolResponse(result.Value);
    }

    private static string CreateStatusSummary(LidGuardControlSnapshot snapshot)
    {
        var followUpSummary = CreateClosedLidStopFollowUpSummary(snapshot);
        if (snapshot.RuntimeReachable) return $"Stored settings loaded. Runtime reachable with {snapshot.ActiveSessionCount} active session(s). {followUpSummary}";
        if (snapshot.RuntimeUnavailable) return $"Stored settings loaded. LidGuard is not running. {followUpSummary}";
        return $"Stored settings loaded. Runtime status query failed: {snapshot.RuntimeMessage} {followUpSummary}";
    }

    private static string CreateClosedLidStopFollowUpSummary(LidGuardControlSnapshot snapshot)
    {
        if (snapshot.ClosedLidStopFollowUpConfigurationIssues.Length == 0) return $"Closed-lid follow-up state: {snapshot.ClosedLidStopFollowUpFeatureState}.";

        return $"Closed-lid follow-up state: {snapshot.ClosedLidStopFollowUpFeatureState}. Issue(s): {string.Join("; ", snapshot.ClosedLidStopFollowUpConfigurationIssues)}";
    }

    private static string CreateSessionListSummary(LidGuardControlSnapshot snapshot)
    {
        if (snapshot.RuntimeReachable) return $"Runtime reachable with {snapshot.ActiveSessionCount} active session(s).";
        if (snapshot.RuntimeUnavailable) return "LidGuard is not running, so there are no active sessions to list.";
        return $"Runtime session query failed: {snapshot.RuntimeMessage}";
    }

    private static string CreateUpdateSummary(LidGuardSettingsUpdateOutcome outcome)
    {
        var changeSummary = outcome.HadEffectiveChanges ? $"Applied {outcome.AppliedChanges.Length} setting change(s): {string.Join(", ", outcome.AppliedChanges)}." : "No setting values changed.";

        if (outcome.Snapshot.RuntimeReachable) return $"{changeSummary} Running runtime synchronized.";
        if (outcome.Snapshot.RuntimeUnavailable) return $"{changeSummary} Runtime is not running, so the saved settings will apply on the next session start.";
        return $"{changeSummary} Saved settings, but runtime synchronization failed: {outcome.Snapshot.RuntimeMessage}";
    }

    private static string CreateSessionRemovalSummary(LidGuardSessionRemovalOutcome outcome)
    {
        var requestScope = outcome.HasProviderFilter ? $"{AgentProviderDisplay.CreateProviderDisplayText(outcome.RequestedProvider, outcome.RequestedProviderName)}:{outcome.RequestedSessionIdentifier}" : $"session id {outcome.RequestedSessionIdentifier}";
        var removedSessionCount = outcome.RemovedSessions.Length;
        var removalSummary = removedSessionCount == 0 ? $"No active sessions matched {requestScope}." : $"Removed {removedSessionCount} active session(s) matching {requestScope}.";

        if (outcome.Snapshot.RuntimeReachable) return $"{removalSummary} Runtime now has {outcome.Snapshot.ActiveSessionCount} active session(s).";
        if (outcome.Snapshot.RuntimeUnavailable) return $"{removalSummary} Runtime is not running.";
        return $"{removalSummary} Runtime status after removal is unavailable: {outcome.Snapshot.RuntimeMessage}";
    }

    private static LidGuardSessionCommandToolResponse CreateSessionCommandToolResponse(LidGuardSessionCommandOutcome outcome)
    {
        return new LidGuardSessionCommandToolResponse
        {
            Summary = CreateSessionCommandSummary(outcome),
            RequestedCommand = outcome.RequestedCommand,
            RequestedSessionIdentifier = outcome.RequestedSessionIdentifier,
            SessionIdentifierToReuse = outcome.RequestedSessionIdentifier,
            RequestedProvider = outcome.RequestedProvider,
            RequestedProviderName = outcome.RequestedProviderName,
            Snapshot = outcome.Snapshot
        };
    }

    private static string CreateSessionCommandSummary(LidGuardSessionCommandOutcome outcome)
    {
        var scope = $"{AgentProviderDisplay.CreateProviderDisplayText(outcome.RequestedProvider, outcome.RequestedProviderName)}:{outcome.RequestedSessionIdentifier}";
        if (outcome.Snapshot.RuntimeReachable) return $"{outcome.RuntimeMessage} Runtime now tracks {outcome.Snapshot.ActiveSessionCount} active session(s) after handling {scope}.";
        if (outcome.Snapshot.RuntimeUnavailable) return $"{outcome.RuntimeMessage} Runtime is not running after handling {scope}.";
        return $"{outcome.RuntimeMessage} Runtime status after handling {scope} is unavailable: {outcome.Snapshot.RuntimeMessage}";
    }
}
