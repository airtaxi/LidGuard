using LidGuard.Hooks;
using LidGuard.Localization;
using LidGuard.Sessions;

namespace LidGuard.Commands;

public sealed class ManagedHookStatusMessageRefreshResult
{
    public IReadOnlyList<string> ChangedProviderNames { get; init; } = [];

    public IReadOnlyList<string> WarningMessages { get; init; } = [];
}

internal static class ManagedHookStatusMessageRefresh
{
    public static ManagedHookStatusMessageRefreshResult RefreshInstalledManagedHooks()
    {
        var changedProviderNames = new List<string>();
        var warningMessages = new List<string>();

        RefreshCurrentPlatformHooks(changedProviderNames, warningMessages);
#if LIDGUARD_WINDOWS
        RefreshWslHooks(changedProviderNames, warningMessages);
#endif

        return new ManagedHookStatusMessageRefreshResult
        {
            ChangedProviderNames = changedProviderNames,
            WarningMessages = warningMessages
        };
    }

    private static void RefreshCurrentPlatformHooks(List<string> changedProviderNames, List<string> warningMessages)
    {
        RefreshCurrentPlatformHook(AgentProvider.Codex, new CodexHookInstaller(), changedProviderNames, warningMessages);
        RefreshCurrentPlatformHook(AgentProvider.Claude, new ClaudeHookInstaller(), changedProviderNames, warningMessages);
        RefreshCurrentPlatformHook(AgentProvider.GitHubCopilot, new GitHubCopilotHookInstaller(), changedProviderNames, warningMessages);
    }

    private static void RefreshCurrentPlatformHook(AgentProvider provider, IHookInstaller installer, List<string> changedProviderNames, List<string> warningMessages)
    {
        var request = installer.CreateDefaultRequest(createBackup: false);
        var providerDisplayName = ManagedProviderSelection.GetProviderDisplayName(provider);
        if (!File.Exists(request.ConfigurationFilePath))
        {
            if (ShouldWarnMissingLocalConfigurationFile(request.ConfigurationFilePath)) warningMessages.Add($"{providerDisplayName}: {CreateMissingConfigurationWarning(provider)}");
            return;
        }

        var hookCommand = HookCommandUtilities.CreateHookCommand(request.HookExecutablePath, request.HookCommandName);
        RefreshConfigurationFile(providerDisplayName, request.ConfigurationFilePath, content => RefreshManagedHooks(provider, content, hookCommand, HookCommandUtilities.GetCommandHookShellNameForCurrentPlatform()), changedProviderNames, warningMessages);
    }

#if LIDGUARD_WINDOWS
    private static void RefreshWslHooks(List<string> changedProviderNames, List<string> warningMessages)
    {
        if (!WslCommandUtilities.TryListDistros(out var distroNames, out var listMessage))
        {
            warningMessages.Add($"WSL: {listMessage}");
            return;
        }

        foreach (var distroName in distroNames)
        {
            var distroDisplayName = WslCommandUtilities.GetDistroDisplayName(distroName);
            if (!WslCommandUtilities.TryValidateWsl(distroName, out var validationMessage))
            {
                warningMessages.Add($"WSL {distroDisplayName}: {validationMessage}");
                continue;
            }

            if (!WslCommandUtilities.TryGetWslLidGuardExecutablePath(distroName, out var wslExecutablePath, out var executableMessage))
            {
                warningMessages.Add($"WSL {distroDisplayName}: {executableMessage}");
                continue;
            }

            RefreshWslHookForProvider(distroName, wslExecutablePath, AgentProvider.Codex, changedProviderNames, warningMessages);
            RefreshWslHookForProvider(distroName, wslExecutablePath, AgentProvider.Claude, changedProviderNames, warningMessages);
            RefreshWslHookForProvider(distroName, wslExecutablePath, AgentProvider.GitHubCopilot, changedProviderNames, warningMessages);
        }
    }

    private static void RefreshWslHookForProvider(
        string distroName,
        string wslExecutablePath,
        AgentProvider provider,
        List<string> changedProviderNames,
        List<string> warningMessages)
    {
        var providerDisplayName = $"{ManagedProviderSelection.GetProviderDisplayName(provider)} (WSL {WslCommandUtilities.GetDistroDisplayName(distroName)})";
        if (!WslProviderConfigurationRoots.TryGetHookConfigurationFilePath(distroName, provider, string.Empty, out var configurationFilePath, out var configurationMessage))
        {
            warningMessages.Add($"{providerDisplayName}: {configurationMessage}");
            return;
        }

        if (!WslCommandUtilities.FileExists(distroName, configurationFilePath))
        {
            if (WslManagedProviderSelection.TryHasHookProviderConfigurationRoot(distroName, provider)) warningMessages.Add($"{providerDisplayName}: {CreateMissingConfigurationWarning(provider)}");
            return;
        }

        if (!WslCommandUtilities.TryReadTextFile(distroName, configurationFilePath, out var originalContent, out var readMessage))
        {
            warningMessages.Add($"{providerDisplayName}: {readMessage}");
            return;
        }

        var hookCommandName = WslCommandUtilities.GetHookCommandName(provider);
        var hookCommand = WslCommandUtilities.CreateWslLidGuardCommand(wslExecutablePath, hookCommandName);
        var contentUpdate = RefreshManagedHooks(provider, originalContent, hookCommand, HookCommandUtilities.BashShellName);
        if (!contentUpdate.Succeeded)
        {
            warningMessages.Add($"{providerDisplayName}: {contentUpdate.Message}");
            return;
        }

        if (!contentUpdate.Changed) return;
        if (!WslCommandUtilities.TryWriteTextFile(distroName, configurationFilePath, contentUpdate.UpdatedContent, out var writeMessage))
        {
            warningMessages.Add($"{providerDisplayName}: {writeMessage}");
            return;
        }

        changedProviderNames.Add(providerDisplayName);
    }
#endif

    private static ManagedHookContentUpdate RefreshManagedHooks(AgentProvider provider, string content, string hookCommand, string hookShellName) => provider switch
    {
        AgentProvider.Codex => CodexHookConfigTomlDocument.RefreshManagedHooks(content, hookCommand, true),
        AgentProvider.Claude => ClaudeHookSettingsJsonDocument.RefreshManagedHooks(content, hookCommand, hookShellName, true),
        AgentProvider.GitHubCopilot => GitHubCopilotHookConfigurationJsonDocument.RefreshManagedHooks(content, GitHubCopilotHookConfigurationJsonDocument.CreateManagedHookCommands(hookCommand), hookShellName, true),
        _ => ManagedHookContentUpdate.Failure(LocalizationService.GetString("ManagementUnsupportedHookManagement"))
    };

    private static void RefreshConfigurationFile(string providerDisplayName, string configurationFilePath, Func<string, ManagedHookContentUpdate> refreshManagedHooks, List<string> changedProviderNames, List<string> warningMessages)
    {
        try
        {
            var contentUpdate = refreshManagedHooks(File.ReadAllText(configurationFilePath));
            if (!contentUpdate.Succeeded)
            {
                warningMessages.Add($"{providerDisplayName}: {contentUpdate.Message}");
                return;
            }

            if (!contentUpdate.Changed) return;

            File.WriteAllText(configurationFilePath, contentUpdate.UpdatedContent);
            changedProviderNames.Add(providerDisplayName);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException) { warningMessages.Add($"{providerDisplayName}: {exception.Message}"); }
    }

    private static string CreateMissingConfigurationWarning(AgentProvider provider) => $"{ManagedProviderSelection.GetProviderDisplayName(provider)} hook configuration file does not exist.";

    private static bool ShouldWarnMissingLocalConfigurationFile(string configurationFilePath)
    {
        var configurationDirectoryPath = Path.GetDirectoryName(configurationFilePath);
        return !string.IsNullOrWhiteSpace(configurationDirectoryPath) && Directory.Exists(configurationDirectoryPath);
    }
}
