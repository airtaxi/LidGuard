using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using LidGuard.Localization;
using LidGuard.Sessions;

namespace LidGuard.Hooks;

public static class ClaudeHookSettingsJsonDocument
{
    public const string ClaudeCodeSettingsSchemaUrl = "https://json.schemastore.org/claude-code-settings.json";

    private const string HooksPropertyName = JsonHookConfigurationDocument.HooksPropertyName;
    private static readonly JsonSerializerOptions s_jsonSerializerOptions = new() { Encoder = JavaScriptEncoder.Create(UnicodeRanges.All), WriteIndented = true };
    private static readonly (string HookEventName, Func<string> GetStatusMessage, string Matcher)[] s_requiredHookDefinitions =
    [
        (ClaudeHookEventNames.UserPromptSubmit, () => LocalizationService.GetString("HookStatusMessageStartingTurnProtection"), string.Empty),
        (ClaudeHookEventNames.PreToolUse, () => LocalizationService.GetString("HookStatusMessageRecordingClaudeToolActivity"), string.Empty),
        (ClaudeHookEventNames.PostToolUse, () => LocalizationService.GetString("HookStatusMessageRecordingClaudeToolCompletionActivity"), string.Empty),
        (ClaudeHookEventNames.PostToolUseFailure, () => LocalizationService.GetString("HookStatusMessageRecordingClaudeFailedToolActivity"), string.Empty),
        (ClaudeHookEventNames.SubagentStart, () => LocalizationService.GetString("HookStatusMessageRecordingClaudeSubagentActivity"), string.Empty),
        (ClaudeHookEventNames.SubagentStop, () => LocalizationService.GetString("HookStatusMessageRecordingClaudeSubagentCompletionActivity"), string.Empty),
        (ClaudeHookEventNames.TaskCreated, () => LocalizationService.GetString("HookStatusMessageRecordingClaudeBackgroundTaskActivity"), string.Empty),
        (ClaudeHookEventNames.TaskCompleted, () => LocalizationService.GetString("HookStatusMessageRecordingClaudeBackgroundTaskCompletion"), string.Empty),
        (ClaudeHookEventNames.Stop, () => LocalizationService.GetString("HookStatusMessageStoppingSessionProtection"), string.Empty),
        (ClaudeHookEventNames.StopFailure, () => LocalizationService.GetString("HookStatusMessageStoppingSessionProtection"), string.Empty),
        (ClaudeHookEventNames.Elicitation, () => LocalizationService.GetString("HookStatusMessageCancelingClosedLidElicitationRequest"), string.Empty),
        (ClaudeHookEventNames.PermissionRequest, () => LocalizationService.GetString("HookStatusMessageRespondingToClosedLidPermissionRequest"), string.Empty),
        (ClaudeHookEventNames.Notification, () => LocalizationService.GetString("HookStatusMessageRecordingClaudeSoftLockTelemetry"), ClaudeSoftLockSignalSource.NotificationMatcher),
        (ClaudeHookEventNames.SessionEnd, () => LocalizationService.GetString("HookStatusMessageStoppingSessionProtection"), string.Empty)
    ];

    public static string CreateSettingsJsonSnippet(string hookCommand) => CreateSettingsJsonSnippet(hookCommand, HookCommandUtilities.GetCommandHookShellNameForCurrentPlatform());

    public static string CreateSettingsJsonSnippet(string hookCommand, string hookShellName)
    {
        var settingsObject = new JsonObject
        {
            ["$schema"] = ClaudeCodeSettingsSchemaUrl,
            [HooksPropertyName] = CreateHooksObject(hookCommand, hookShellName)
        };

        return settingsObject.ToJsonString(s_jsonSerializerOptions);
    }

    public static string CreateHooksJsonSnippet(string hookCommand) => CreateHooksJsonSnippet(hookCommand, HookCommandUtilities.GetCommandHookShellNameForCurrentPlatform());

    public static string CreateHooksJsonSnippet(string hookCommand, string hookShellName) => CreateHooksObject(hookCommand, hookShellName).ToJsonString(s_jsonSerializerOptions);

    public static HookInstallationInspection InspectSettingsJson(string configurationFilePath, string hookExecutablePath, string hookCommand, string content, bool configurationFileExists)
        => InspectSettingsJson(configurationFilePath, hookExecutablePath, hookCommand, content, configurationFileExists, HookCommandUtilities.GetCommandHookShellNameForCurrentPlatform());

    public static HookInstallationInspection InspectSettingsJson(string configurationFilePath, string hookExecutablePath, string hookCommand, string content, bool configurationFileExists, string expectedHookShellName)
    {
        if (!TryParseSettingsRoot(content, out var settingsObject, out var parseMessage))
        {
            return new HookInstallationInspection
            {
                Provider = AgentProvider.Claude,
                Status = HookInstallationStatus.Unknown,
                ConfigurationFilePath = configurationFilePath,
                HookExecutablePath = hookExecutablePath,
                HookCommand = hookCommand,
                ConfigurationFileExists = configurationFileExists,
                Message = parseMessage
            };
        }

        var hasHooksProperty = settingsObject.TryGetPropertyValue(HooksPropertyName, out var hooksNode);
        if (!hasHooksProperty)
        {
            return new HookInstallationInspection
            {
                Provider = AgentProvider.Claude,
                Status = HookInstallationStatus.NotInstalled,
                ConfigurationFilePath = configurationFilePath,
                HookExecutablePath = hookExecutablePath,
                HookCommand = hookCommand,
                ConfigurationFileExists = configurationFileExists,
                Message = "Claude hook is not installed."
            };
        }

        if (hooksNode is not JsonObject hooksObject)
        {
            return new HookInstallationInspection
            {
                Provider = AgentProvider.Claude,
                Status = HookInstallationStatus.Unknown,
                ConfigurationFilePath = configurationFilePath,
                HookExecutablePath = hookExecutablePath,
                HookCommand = hookCommand,
                ConfigurationFileExists = configurationFileExists,
                Message = "Claude hooks setting must be a JSON object."
            };
        }

        if (!TryInspectHookEvent(hooksObject, ClaudeHookEventNames.UserPromptSubmit, hookCommand, string.Empty, expectedHookShellName, out var userPromptSubmitInspection, out parseMessage) || !TryInspectHookEvent(hooksObject, ClaudeHookEventNames.PreToolUse, hookCommand, string.Empty, expectedHookShellName, out var preToolUseInspection, out parseMessage) || !TryInspectHookEvent(hooksObject, ClaudeHookEventNames.PostToolUse, hookCommand, string.Empty, expectedHookShellName, out var postToolUseInspection, out parseMessage) || !TryInspectHookEvent(hooksObject, ClaudeHookEventNames.PostToolUseFailure, hookCommand, string.Empty, expectedHookShellName, out var postToolUseFailureInspection, out parseMessage) || !TryInspectHookEvent(hooksObject, ClaudeHookEventNames.SubagentStart, hookCommand, string.Empty, expectedHookShellName, out var subagentStartInspection, out parseMessage) || !TryInspectHookEvent(hooksObject, ClaudeHookEventNames.SubagentStop, hookCommand, string.Empty, expectedHookShellName, out var subagentStopInspection, out parseMessage) || !TryInspectHookEvent(hooksObject, ClaudeHookEventNames.TaskCreated, hookCommand, string.Empty, expectedHookShellName, out var taskCreatedInspection, out parseMessage) || !TryInspectHookEvent(hooksObject, ClaudeHookEventNames.TaskCompleted, hookCommand, string.Empty, expectedHookShellName, out var taskCompletedInspection, out parseMessage) || !TryInspectHookEvent(hooksObject, ClaudeHookEventNames.Stop, hookCommand, string.Empty, expectedHookShellName, out var stopInspection, out parseMessage) || !TryInspectHookEvent(hooksObject, ClaudeHookEventNames.StopFailure, hookCommand, string.Empty, expectedHookShellName, out var stopFailureInspection, out parseMessage) || !TryInspectHookEvent(hooksObject, ClaudeHookEventNames.Elicitation, hookCommand, string.Empty, expectedHookShellName, out var elicitationInspection, out parseMessage) || !TryInspectHookEvent(hooksObject, ClaudeHookEventNames.PermissionRequest, hookCommand, string.Empty, expectedHookShellName, out var permissionRequestInspection, out parseMessage) || !TryInspectHookEvent(hooksObject, ClaudeHookEventNames.Notification, hookCommand, ClaudeSoftLockSignalSource.NotificationMatcher, expectedHookShellName, out var notificationInspection, out parseMessage) || !TryInspectHookEvent(hooksObject, ClaudeHookEventNames.SessionEnd, hookCommand, string.Empty, expectedHookShellName, out var sessionEndInspection, out parseMessage))
        {
            return new HookInstallationInspection
            {
                Provider = AgentProvider.Claude,
                Status = HookInstallationStatus.Unknown,
                ConfigurationFilePath = configurationFilePath,
                HookExecutablePath = hookExecutablePath,
                HookCommand = hookCommand,
                ConfigurationFileExists = configurationFileExists,
                Checks = new Dictionary<HookInstallationCheck, bool>
                {
                    [HookInstallationCheck.HooksObject] = true
                },
                Message = parseMessage
            };
        }

        var hasManagedHookEntries = userPromptSubmitInspection.HasManagedHook || preToolUseInspection.HasManagedHook || postToolUseInspection.HasManagedHook || postToolUseFailureInspection.HasManagedHook || subagentStartInspection.HasManagedHook || subagentStopInspection.HasManagedHook || taskCreatedInspection.HasManagedHook || taskCompletedInspection.HasManagedHook || stopInspection.HasManagedHook || stopFailureInspection.HasManagedHook || elicitationInspection.HasManagedHook || permissionRequestInspection.HasManagedHook || notificationInspection.HasManagedHook || sessionEndInspection.HasManagedHook;
        var hasExpectedHookCommand = userPromptSubmitInspection.HasExpectedCommand && preToolUseInspection.HasExpectedCommand && postToolUseInspection.HasExpectedCommand && postToolUseFailureInspection.HasExpectedCommand && subagentStartInspection.HasExpectedCommand && subagentStopInspection.HasExpectedCommand && taskCreatedInspection.HasExpectedCommand && taskCompletedInspection.HasExpectedCommand && stopInspection.HasExpectedCommand && stopFailureInspection.HasExpectedCommand && elicitationInspection.HasExpectedCommand && permissionRequestInspection.HasExpectedCommand && notificationInspection.HasExpectedCommand && sessionEndInspection.HasExpectedCommand;
        var hasExpectedNotificationMatcher = userPromptSubmitInspection.HasExpectedMatcher && preToolUseInspection.HasExpectedMatcher && postToolUseInspection.HasExpectedMatcher && postToolUseFailureInspection.HasExpectedMatcher && subagentStartInspection.HasExpectedMatcher && subagentStopInspection.HasExpectedMatcher && taskCreatedInspection.HasExpectedMatcher && taskCompletedInspection.HasExpectedMatcher && stopInspection.HasExpectedMatcher && stopFailureInspection.HasExpectedMatcher && elicitationInspection.HasExpectedMatcher && permissionRequestInspection.HasExpectedMatcher && notificationInspection.HasExpectedMatcher && sessionEndInspection.HasExpectedMatcher;
        var hasExpectedHookTimeout = TryHasExpectedHookTimeouts(hooksObject, out parseMessage);
        if (!string.IsNullOrWhiteSpace(parseMessage))
        {
            return new HookInstallationInspection
            {
                Provider = AgentProvider.Claude,
                Status = HookInstallationStatus.Unknown,
                ConfigurationFilePath = configurationFilePath,
                HookExecutablePath = hookExecutablePath,
                HookCommand = hookCommand,
                ConfigurationFileExists = configurationFileExists,
                Checks = new Dictionary<HookInstallationCheck, bool>
                {
                    [HookInstallationCheck.HooksObject] = true
                },
                Message = parseMessage
            };
        }
        var hasExpectedHookShell = userPromptSubmitInspection.HasExpectedShell && preToolUseInspection.HasExpectedShell && postToolUseInspection.HasExpectedShell && postToolUseFailureInspection.HasExpectedShell && subagentStartInspection.HasExpectedShell && subagentStopInspection.HasExpectedShell && taskCreatedInspection.HasExpectedShell && taskCompletedInspection.HasExpectedShell && stopInspection.HasExpectedShell && stopFailureInspection.HasExpectedShell && elicitationInspection.HasExpectedShell && permissionRequestInspection.HasExpectedShell && notificationInspection.HasExpectedShell && sessionEndInspection.HasExpectedShell;
        var isInstalled = userPromptSubmitInspection.HasManagedHook && preToolUseInspection.HasManagedHook && postToolUseInspection.HasManagedHook && postToolUseFailureInspection.HasManagedHook && subagentStartInspection.HasManagedHook && subagentStopInspection.HasManagedHook && taskCreatedInspection.HasManagedHook && taskCompletedInspection.HasManagedHook && stopInspection.HasManagedHook && stopFailureInspection.HasManagedHook && elicitationInspection.HasManagedHook && permissionRequestInspection.HasManagedHook && notificationInspection.HasManagedHook && sessionEndInspection.HasManagedHook && hasExpectedHookCommand && hasExpectedNotificationMatcher && hasExpectedHookTimeout && hasExpectedHookShell;
        var status = isInstalled ? HookInstallationStatus.Installed : hasManagedHookEntries ? HookInstallationStatus.NeedsUpdate : HookInstallationStatus.NotInstalled;
        var message = isInstalled ? "Claude hook is installed." : hasManagedHookEntries ? "Claude hook is installed but needs update." : "Claude hook is not installed.";

        return new HookInstallationInspection
        {
            Provider = AgentProvider.Claude,
            Status = status,
            ConfigurationFilePath = configurationFilePath,
            HookExecutablePath = hookExecutablePath,
            HookCommand = hookCommand,
            ConfigurationFileExists = configurationFileExists,
            Checks = new Dictionary<HookInstallationCheck, bool>
            {
                [HookInstallationCheck.HooksObject] = true,
                [HookInstallationCheck.ManagedHookEntries] = hasManagedHookEntries,
                [HookInstallationCheck.ExpectedHookCommand] = hasExpectedHookCommand,
                [HookInstallationCheck.ExpectedNotificationMatcher] = hasExpectedNotificationMatcher,
                [HookInstallationCheck.ExpectedHookShell] = hasExpectedHookShell,
                [HookInstallationCheck.NotificationHook] = notificationInspection.HasManagedHook,
                [HookInstallationCheck.PostToolUseFailureHook] = postToolUseFailureInspection.HasManagedHook,
                [HookInstallationCheck.PostToolUseHook] = postToolUseInspection.HasManagedHook,
                [HookInstallationCheck.PreToolUseHook] = preToolUseInspection.HasManagedHook,
                [HookInstallationCheck.UserPromptSubmitHook] = userPromptSubmitInspection.HasManagedHook,
                [HookInstallationCheck.StopHook] = stopInspection.HasManagedHook,
                [HookInstallationCheck.StopFailureHook] = stopFailureInspection.HasManagedHook,
                [HookInstallationCheck.SubagentStartHook] = subagentStartInspection.HasManagedHook,
                [HookInstallationCheck.SubagentStopHook] = subagentStopInspection.HasManagedHook,
                [HookInstallationCheck.TaskCreatedHook] = taskCreatedInspection.HasManagedHook,
                [HookInstallationCheck.TaskCompletedHook] = taskCompletedInspection.HasManagedHook,
                [HookInstallationCheck.ElicitationHook] = elicitationInspection.HasManagedHook,
                [HookInstallationCheck.PermissionRequestHook] = permissionRequestInspection.HasManagedHook,
                [HookInstallationCheck.SessionEndHook] = sessionEndInspection.HasManagedHook
            },
            Message = message
        };
    }

    public static bool TryInstallManagedHooks(string content, string hookCommand, out string updatedContent, out string message) => TryInstallManagedHooks(content, hookCommand, HookCommandUtilities.GetCommandHookShellNameForCurrentPlatform(), out updatedContent, out message);

    public static bool TryInstallManagedHooks(string content, string hookCommand, string hookShellName, out string updatedContent, out string message)
    {
        updatedContent = string.Empty;
        if (!TryParseSettingsRoot(content, out var settingsObject, out message)) return false;
        if (!JsonHookConfigurationDocument.TryGetOrCreateHooksObject(settingsObject, "Claude hooks setting must be a JSON object.", out var hooksObject, out message)) return false;

        if (!settingsObject.TryGetPropertyValue("$schema", out _) && settingsObject.Count == 1) settingsObject["$schema"] = ClaudeCodeSettingsSchemaUrl;

        foreach (var hookDefinition in s_requiredHookDefinitions)
        {
            var managedHookDefinition = new ManagedHookDefinition(hookDefinition.HookEventName, hookCommand, hookShellName, hookDefinition.GetStatusMessage(), hookDefinition.Matcher);
            if (!TryUpsertManagedHook(hooksObject, managedHookDefinition, out message)) return false;
        }

        updatedContent = settingsObject.ToJsonString(s_jsonSerializerOptions) + Environment.NewLine;
        return true;
    }

    public static ManagedHookContentUpdate RemoveManagedHooks(string content)
    {
        if (!TryParseSettingsRoot(content, out var settingsObject, out var message)) return ManagedHookContentUpdate.Failure(message);
        if (!settingsObject.TryGetPropertyValue(HooksPropertyName, out var hooksNode) || hooksNode is null) return ManagedHookContentUpdate.Success(content, false);
        if (hooksNode is not JsonObject hooksObject) return ManagedHookContentUpdate.Failure("Claude hooks setting must be a JSON object.");

        var changed = false;
        foreach (var hookDefinition in s_requiredHookDefinitions) changed |= RemoveManagedHook(hooksObject, hookDefinition.HookEventName);

        if (!changed) return ManagedHookContentUpdate.Success(content, false);
        if (hooksObject.Count == 0) settingsObject.Remove(HooksPropertyName);

        return ManagedHookContentUpdate.Success(settingsObject.ToJsonString(s_jsonSerializerOptions) + Environment.NewLine, true);
    }

    public static ManagedHookContentUpdate RefreshManagedHookStatusMessages(string content) => RefreshManagedHooks(content, string.Empty, string.Empty, refreshCommand: false);

    public static ManagedHookContentUpdate RefreshManagedHooks(string content, string hookCommand, string hookShellName, bool refreshCommand)
    {
        if (!TryParseSettingsRoot(content, out var settingsObject, out var message)) return ManagedHookContentUpdate.Failure(message);
        if (!settingsObject.TryGetPropertyValue(HooksPropertyName, out var hooksNode) || hooksNode is null) return ManagedHookContentUpdate.Success(content, false);
        if (hooksNode is not JsonObject hooksObject) return ManagedHookContentUpdate.Failure("Claude hooks setting must be a JSON object.");

        var changed = false;
        foreach (var hookDefinition in s_requiredHookDefinitions)
        {
            var managedHookDefinition = new ManagedHookDefinition(hookDefinition.HookEventName, hookCommand, hookShellName, hookDefinition.GetStatusMessage(), hookDefinition.Matcher);
            if (!TryRefreshManagedHook(hooksObject, managedHookDefinition, refreshCommand, out var hookChanged, out message)) return ManagedHookContentUpdate.Failure(message);

            changed |= hookChanged;
        }

        if (!changed) return ManagedHookContentUpdate.Success(content, false);

        return ManagedHookContentUpdate.Success(settingsObject.ToJsonString(s_jsonSerializerOptions) + Environment.NewLine, true);
    }

    private static JsonObject CreateHooksObject(string hookCommand, string hookShellName)
    {
        var hooksObject = new JsonObject();
        foreach (var hookDefinition in s_requiredHookDefinitions)
        {
            var managedHookDefinition = new ManagedHookDefinition(hookDefinition.HookEventName, hookCommand, hookShellName, hookDefinition.GetStatusMessage(), hookDefinition.Matcher);
            hooksObject[hookDefinition.HookEventName] = JsonHookConfigurationDocument.CreateJsonArrayWithSingleNode(CreateManagedHookMatcher(managedHookDefinition));
        }

        return hooksObject;
    }

    private static bool TryParseSettingsRoot(string content, out JsonObject settingsObject, out string message)
    {
        settingsObject = new JsonObject();
        message = string.Empty;
        if (string.IsNullOrWhiteSpace(content)) return true;

        try
        {
            var rootNode = JsonNode.Parse(content);
            if (rootNode is JsonObject existingSettingsObject)
            {
                settingsObject = existingSettingsObject;
                return true;
            }

            message = "Claude settings file must contain a JSON object.";
            return false;
        }
        catch (JsonException exception)
        {
            message = $"Claude settings file could not be parsed: {exception.Message}";
            return false;
        }
    }

    private static bool TryInspectHookEvent(JsonObject hooksObject, string hookEventName, string expectedHookCommand, string expectedMatcher, string expectedHookShellName, out JsonHookEventInspection inspection, out string message)
    {
        var criteria = new JsonHookInspectionCriteria
        {
            ProviderDisplayName = "Claude",
            HookEventName = hookEventName,
            ExpectedMatcher = expectedMatcher,
            IsManagedHookDefinition = hookDefinitionObject => IsLidGuardClaudeHookCommand(JsonHookConfigurationDocument.GetStringProperty(hookDefinitionObject, "command")),
            HasExpectedCommand = hookDefinitionObject => HasExpectedHookCommand(hookDefinitionObject, expectedHookCommand),
            HasExpectedShell = hookDefinitionObject => HasExpectedHookShell(hookDefinitionObject, expectedHookShellName)
        };
        return JsonHookConfigurationDocument.TryInspectNestedCommandHookEvent(hooksObject, criteria, out inspection, out message);
    }

    private static bool TryUpsertManagedHook(JsonObject hooksObject, ManagedHookDefinition managedHookDefinition, out string message)
    {
        var hookEventName = managedHookDefinition.HookEventName;
        message = string.Empty;

        if (!hooksObject.TryGetPropertyValue(hookEventName, out var hookEventNode) || hookEventNode is null)
        {
            hooksObject[hookEventName] = JsonHookConfigurationDocument.CreateJsonArrayWithSingleNode(CreateManagedHookMatcher(managedHookDefinition));
            return true;
        }

        if (hookEventNode is not JsonArray hookMatchers)
        {
            message = $"Claude hook event '{hookEventName}' must be a JSON array.";
            return false;
        }

        foreach (var hookMatcherNode in hookMatchers)
        {
            if (hookMatcherNode is not JsonObject hookMatcherObject)
            {
                message = $"Claude hook matcher for '{hookEventName}' must be a JSON object.";
                return false;
            }

            if (hookMatcherObject["hooks"] is not JsonArray hookDefinitions)
            {
                message = $"Claude hook matcher for '{hookEventName}' must contain a hooks array.";
                return false;
            }

            foreach (var hookDefinitionNode in hookDefinitions)
            {
                if (hookDefinitionNode is not JsonObject hookDefinitionObject)
                {
                    message = $"Claude hook definition for '{hookEventName}' must be a JSON object.";
                    return false;
                }

                var command = JsonHookConfigurationDocument.GetStringProperty(hookDefinitionObject, "command");
                if (!IsLidGuardClaudeHookCommand(command)) continue;

                ReplaceManagedHookDefinition(hookMatcherObject, hookDefinitionObject, managedHookDefinition);
                return true;
            }
        }

        JsonHookConfigurationDocument.AddJsonNode(hookMatchers, CreateManagedHookMatcher(managedHookDefinition));
        return true;
    }

    private static bool RemoveManagedHook(JsonObject hooksObject, string hookEventName) => JsonHookConfigurationDocument.RemoveNestedManagedCommandHooks(hooksObject, hookEventName, IsLidGuardClaudeHookCommand);

    private static JsonObject CreateManagedHookMatcher(ManagedHookDefinition managedHookDefinition)
    {
        var hookMatcherObject = new JsonObject
        {
            ["hooks"] = JsonHookConfigurationDocument.CreateJsonArrayWithSingleNode(CreateManagedHookDefinitionObject(managedHookDefinition))
        };

        if (!string.IsNullOrWhiteSpace(managedHookDefinition.Matcher)) hookMatcherObject["matcher"] = managedHookDefinition.Matcher;
        return hookMatcherObject;
    }

    private static JsonObject CreateManagedHookDefinitionObject(ManagedHookDefinition managedHookDefinition)
    {
        return new JsonObject
        {
            ["type"] = "command",
            ["command"] = managedHookDefinition.Command,
            ["shell"] = managedHookDefinition.ShellName,
            ["timeout"] = GetExpectedTimeoutSeconds(),
            ["statusMessage"] = managedHookDefinition.StatusMessage
        };
    }

    private static void ReplaceManagedHookDefinition(JsonObject hookMatcherObject, JsonObject hookDefinitionObject, ManagedHookDefinition managedHookDefinition)
    {
        if (string.IsNullOrWhiteSpace(managedHookDefinition.Matcher)) hookMatcherObject.Remove("matcher");
        else hookMatcherObject["matcher"] = managedHookDefinition.Matcher;

        hookDefinitionObject.Clear();
        hookDefinitionObject["type"] = "command";
        hookDefinitionObject["command"] = managedHookDefinition.Command;
        hookDefinitionObject["shell"] = managedHookDefinition.ShellName;
        hookDefinitionObject["timeout"] = GetExpectedTimeoutSeconds();
        hookDefinitionObject["statusMessage"] = managedHookDefinition.StatusMessage;
    }

    private static bool HasExpectedHookCommand(JsonObject hookDefinitionObject, string expectedHookCommand) => JsonHookConfigurationDocument.GetStringProperty(hookDefinitionObject, "command").Equals(expectedHookCommand, StringComparison.Ordinal);

    private static bool HasExpectedHookShell(JsonObject hookDefinitionObject, string expectedHookShellName) => JsonHookConfigurationDocument.GetStringProperty(hookDefinitionObject, "shell").Equals(expectedHookShellName, StringComparison.OrdinalIgnoreCase);

    private static int GetExpectedTimeoutSeconds() => ManagedHookTimeoutConfiguration.GetInstalledHookTimeoutSeconds();

    private static bool TryHasExpectedHookTimeouts(JsonObject hooksObject, out string message)
    {
        message = string.Empty;
        var expectedTimeoutSeconds = GetExpectedTimeoutSeconds();
        foreach (var hookDefinition in s_requiredHookDefinitions) if (!TryHasExpectedHookTimeout(hooksObject, hookDefinition.HookEventName, hookDefinition.Matcher, expectedTimeoutSeconds, out message)) return false;

        return true;
    }

    private static bool TryHasExpectedHookTimeout(JsonObject hooksObject, string hookEventName, string expectedMatcher, int expectedTimeoutSeconds, out string message)
    {
        message = string.Empty;
        if (!hooksObject.TryGetPropertyValue(hookEventName, out var hookEventNode) || hookEventNode is null) return false;
        if (hookEventNode is not JsonArray hookMatchers)
        {
            message = $"Claude hook event '{hookEventName}' must be a JSON array.";
            return false;
        }

        foreach (var hookMatcherNode in hookMatchers)
        {
            if (hookMatcherNode is not JsonObject hookMatcherObject)
            {
                message = $"Claude hook matcher for '{hookEventName}' must be a JSON object.";
                return false;
            }

            if (!MatcherEquals(JsonHookConfigurationDocument.GetStringProperty(hookMatcherObject, "matcher"), expectedMatcher)) continue;
            if (hookMatcherObject["hooks"] is not JsonArray hookDefinitions)
            {
                message = $"Claude hook matcher for '{hookEventName}' must contain a hooks array.";
                return false;
            }

            foreach (var hookDefinitionNode in hookDefinitions)
            {
                if (hookDefinitionNode is not JsonObject hookDefinitionObject)
                {
                    message = $"Claude hook definition for '{hookEventName}' must be a JSON object.";
                    return false;
                }

                var command = JsonHookConfigurationDocument.GetStringProperty(hookDefinitionObject, "command");
                if (!IsLidGuardClaudeHookCommand(command)) continue;
                return HasSufficientTimeoutValue(hookDefinitionObject, expectedTimeoutSeconds);
            }
        }

        return false;
    }

    private static bool TryRefreshManagedHook(JsonObject hooksObject, ManagedHookDefinition managedHookDefinition, bool refreshCommand, out bool changed, out string message)
    {
        var hookEventName = managedHookDefinition.HookEventName;
        var statusMessage = managedHookDefinition.StatusMessage;
        changed = false;
        message = string.Empty;
        if (!hooksObject.TryGetPropertyValue(hookEventName, out var hookEventNode) || hookEventNode is null) return true;
        if (hookEventNode is not JsonArray hookMatchers)
        {
            message = $"Claude hook event '{hookEventName}' must be a JSON array.";
            return false;
        }

        foreach (var hookMatcherNode in hookMatchers)
        {
            if (hookMatcherNode is not JsonObject hookMatcherObject)
            {
                message = $"Claude hook matcher for '{hookEventName}' must be a JSON object.";
                return false;
            }

            if (hookMatcherObject["hooks"] is not JsonArray hookDefinitions)
            {
                message = $"Claude hook matcher for '{hookEventName}' must contain a hooks array.";
                return false;
            }

            foreach (var hookDefinitionNode in hookDefinitions)
            {
                if (hookDefinitionNode is not JsonObject hookDefinitionObject)
                {
                    message = $"Claude hook definition for '{hookEventName}' must be a JSON object.";
                    return false;
                }

                var command = JsonHookConfigurationDocument.GetStringProperty(hookDefinitionObject, "command");
                if (!IsLidGuardClaudeHookCommand(command)) continue;

                if (refreshCommand)
                {
                    if (!MatcherEquals(JsonHookConfigurationDocument.GetStringProperty(hookMatcherObject, "matcher"), managedHookDefinition.Matcher) || !HasExpectedHookCommand(hookDefinitionObject, managedHookDefinition.Command) || !HasExpectedHookShell(hookDefinitionObject, managedHookDefinition.ShellName) || !HasExpectedTimeoutValue(hookDefinitionObject, GetExpectedTimeoutSeconds()) || !JsonHookConfigurationDocument.GetStringProperty(hookDefinitionObject, "statusMessage").Equals(statusMessage, StringComparison.Ordinal))
                    {
                        ReplaceManagedHookDefinition(hookMatcherObject, hookDefinitionObject, managedHookDefinition);
                        changed = true;
                    }

                    continue;
                }

                if (!HasExpectedTimeoutValue(hookDefinitionObject, GetExpectedTimeoutSeconds()))
                {
                    hookDefinitionObject["timeout"] = GetExpectedTimeoutSeconds();
                    changed = true;
                }

                if (!JsonHookConfigurationDocument.GetStringProperty(hookDefinitionObject, "statusMessage").Equals(statusMessage, StringComparison.Ordinal))
                {
                    hookDefinitionObject["statusMessage"] = statusMessage;
                    changed = true;
                }
            }
        }

        return true;
    }

    private static bool HasExpectedTimeoutValue(JsonObject hookDefinitionObject, int expectedTimeoutSeconds) => hookDefinitionObject["timeout"] is JsonValue timeoutValue && timeoutValue.TryGetValue<int>(out var timeoutSeconds) && timeoutSeconds == expectedTimeoutSeconds;

    private static bool HasSufficientTimeoutValue(JsonObject hookDefinitionObject, int expectedTimeoutSeconds) => hookDefinitionObject["timeout"] is JsonValue timeoutValue && timeoutValue.TryGetValue<int>(out var timeoutSeconds) && timeoutSeconds >= expectedTimeoutSeconds;

    private static bool MatcherEquals(string actualMatcher, string expectedMatcher)
    {
        if (string.IsNullOrWhiteSpace(expectedMatcher)) return string.IsNullOrWhiteSpace(actualMatcher);
        return actualMatcher.Equals(expectedMatcher, StringComparison.Ordinal);
    }

    private static bool IsLidGuardClaudeHookCommand(string command)
    {
        if (string.IsNullOrWhiteSpace(command)) return false;
        return command.Contains("lidguard", StringComparison.OrdinalIgnoreCase) && command.Contains("claude-hook", StringComparison.OrdinalIgnoreCase);
    }
}
