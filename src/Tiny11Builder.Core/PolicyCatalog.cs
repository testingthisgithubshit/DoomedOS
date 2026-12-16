namespace Tiny11Builder.Core;

public static class PolicyCatalog
{
    public static IReadOnlyList<PolicyValue> ForOption(string id)
    {
        var values = new List<PolicyValue>();
        void Machine(string key, string name, object value) => values.Add(new(PolicyHive.Software, key, name, value));
        void User(string key, string name, object value) => values.Add(new(PolicyHive.DefaultUser, key, name, value));
        const string cloud = @"Policies\Microsoft\Windows\CloudContent";
        const string userCloud = @"Software\Policies\Microsoft\Windows\CloudContent";
        const string content = @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager";
        switch (id)
        {
            case "ads":
                foreach (var name in new[] { "DisableWindowsConsumerFeatures", "DisableConsumerAccountStateContent", "DisableCloudOptimizedContent" })
                    Machine(cloud, name, 1);
                foreach (var name in new[] { "DisableWindowsSpotlightFeatures", "DisableThirdPartySuggestions", "DisableTailoredExperiencesWithDiagnosticData" })
                    User(userCloud, name, 1);
                foreach (var name in new[]
                {
                    "ContentDeliveryAllowed", "OemPreInstalledAppsEnabled", "PreInstalledAppsEnabled",
                    "SilentInstalledAppsEnabled", "SoftLandingEnabled", "SubscribedContentEnabled", "SystemPaneSuggestionsEnabled",
                    "SubscribedContent-310093Enabled", "SubscribedContent-338388Enabled", "SubscribedContent-338389Enabled",
                    "SubscribedContent-338393Enabled", "SubscribedContent-353694Enabled", "SubscribedContent-353696Enabled"
                }) User(content, name, 0);
                User(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ShowSyncProviderNotifications", 0);
                Machine(@"Policies\Microsoft\PushToInstall", "DisablePushToInstall", 1);
                Machine(@"Policies\Microsoft\Teams", "DisableInstallation", 1);
                Machine(@"Policies\Microsoft\Windows\Windows Mail", "PreventRun", 1);
                break;
            case "privacy":
                Machine(@"Policies\Microsoft\Windows\DataCollection", "AllowTelemetry", 1);
                Machine(@"Policies\Microsoft\Windows\AdvertisingInfo", "DisabledByGroupPolicy", 1);
                User(@"Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo", "Enabled", 0);
                User(@"Software\Microsoft\Windows\CurrentVersion\Privacy", "TailoredExperiencesWithDiagnosticDataEnabled", 0);
                User(@"Software\Microsoft\Speech_OneCore\Settings\OnlineSpeechPrivacy", "HasAccepted", 0);
                User(@"Software\Microsoft\Input\TIPC", "Enabled", 0);
                User(@"Software\Microsoft\InputPersonalization", "RestrictImplicitInkCollection", 1);
                User(@"Software\Microsoft\InputPersonalization", "RestrictImplicitTextCollection", 1);
                User(@"Software\Microsoft\InputPersonalization\TrainedDataStore", "HarvestContacts", 0);
                break;
            case "copilot":
                Machine(@"Policies\Microsoft\Windows\WindowsCopilot", "TurnOffWindowsCopilot", 1);
                User(@"Software\Policies\Microsoft\Windows\WindowsCopilot", "TurnOffWindowsCopilot", 1);
                Machine(@"Policies\Microsoft\Windows\WindowsAI", "DisableAIDataAnalysis", 1);
                User(@"Software\Policies\Microsoft\Windows\WindowsAI", "DisableAIDataAnalysis", 1);
                User(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ShowCopilotButton", 0);
                break;
            case "widgets":
                Machine(@"Policies\Microsoft\Dsh", "AllowNewsAndInterests", 0);
                break;
            case "search":
                User(@"Software\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions", 1);
                Machine(@"Policies\Microsoft\Windows\Windows Search", "AllowCloudSearch", 0);
                Machine(@"Policies\Microsoft\Windows\Windows Search", "EnableDynamicContentInWSB", 0);
                break;
            case "onedrive":
                Machine(@"Policies\Microsoft\Windows\OneDrive", "DisableFileSyncNGSC", 1);
                break;
            case "edge":
                foreach (var name in new[] { "HideFirstRunExperience" }) Machine(@"Policies\Microsoft\Edge", name, 1);
                foreach (var name in new[] { "HubsSidebarEnabled", "ShowRecommendationsEnabled", "UserFeedbackAllowed", "SpotlightExperiencesAndRecommendationsEnabled" })
                    Machine(@"Policies\Microsoft\Edge", name, 0);
                break;
            case "oobe":
                Machine(@"Policies\Microsoft\Windows\OOBE", "DisablePrivacyExperience", 1);
                User(@"Software\Microsoft\Windows\CurrentVersion\UserProfileEngagement", "ScoobeSystemSettingEnabled", 0);
                User(content, "SubscribedContent-310093Enabled", 0);
                User(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarMn", 0);
                Machine(@"Policies\Microsoft\Windows\Windows Chat", "ChatIcon", 3);
                break;
            case "hardware-bypass":
                foreach (var name in new[] { "BypassCPUCheck", "BypassRAMCheck", "BypassSecureBootCheck", "BypassStorageCheck", "BypassTPMCheck" })
                    values.Add(new(PolicyHive.System, @"Setup\LabConfig", name, 1));
                values.Add(new(PolicyHive.System, @"Setup\MoSetup", "AllowUpgradesWithUnsupportedTPMOrCPU", 1));
                User(@"Control Panel\UnsupportedHardwareNotificationCache", "SV1", 0);
                User(@"Control Panel\UnsupportedHardwareNotificationCache", "SV2", 0);
                break;
            case "reserved-storage":
                Machine(@"Microsoft\Windows\CurrentVersion\ReserveManager", "ShippedWithReserves", 0);
                break;
            // ---- Fork additions (see CleanupCatalog). Values come from the Tiny11 / Ghost Spectre registry diffs.
            case "t11-telemetry":
                values.Add(new(PolicyHive.System, @"{ControlSet}\Services\DiagTrack", "Start", 4));
                values.Add(new(PolicyHive.System, @"{ControlSet}\Services\dmwappushservice", "Start", 4));
                Machine(@"Policies\Microsoft\Windows\DataCollection", "DoNotShowFeedbackNotifications", 1);
                Machine(@"Policies\Microsoft\Windows\DataCollection", "LimitDiagnosticLogCollection", 1);
                Machine(@"Policies\Microsoft\Windows\DataCollection", "LimitDumpCollection", 1);
                Machine(@"Policies\Microsoft\Windows\DataCollection", "AllowDeviceNameInTelemetry", 0);
                Machine(@"Policies\Microsoft\Windows\AppCompat", "AITEnable", 0);
                Machine(@"Policies\Microsoft\Windows\AppCompat", "DisableInventory", 1);
                User(@"Software\Microsoft\Siuf\Rules", "NumberOfSIUFInPeriod", 0);
                break;
            case "gs-consumer-reinstall":
                foreach (var job in new[] { "OutlookUpdate", "DevHomeUpdate", "CrossDeviceUpdate", "TFLUpdate", "LXP", "IA" })
                    Machine($@"Microsoft\Windows\CurrentVersion\WindowsUpdate\Orchestrator\UScheduler\{job}", "workCompleted", 1);
                Machine(@"Microsoft\Windows\CurrentVersion\Communications", "ConfigureChatAutoInstall", 0);
                break;
            case "gs-explorer":
                User(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "HideFileExt", 0);
                User(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "LaunchTo", 1);
                User(@"Software\Microsoft\Windows\CurrentVersion\Explorer", "ShowRecent", 0);
                User(@"Software\Microsoft\Windows\CurrentVersion\Explorer", "ShowFrequent", 0);
                break;
            case "gs-context-menu":
                User(@"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32", "", "");
                break;
            case "gs-taskbar":
                User(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ShowTaskViewButton", 0);
                User(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarDa", 0);
                User(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarMn", 0);
                User(@"Software\Microsoft\Windows\CurrentVersion\Search", "SearchboxTaskbarMode", 1);
                break;
            case "gs-start-web":
                User(@"Software\Microsoft\Windows\CurrentVersion\Search", "BingSearchEnabled", 0);
                User(@"Software\Microsoft\Windows\CurrentVersion\Search", "CortanaConsent", 0);
                User(@"Software\Microsoft\Windows\CurrentVersion\SearchSettings", "IsDynamicSearchBoxEnabled", 0);
                User(content, "SystemPaneSuggestionsEnabled", 0);
                User(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Start_IrisRecommendations", 0);
                break;
            case "gs-visual-performance":
                User(@"Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects", "VisualFXSetting", 3);
                foreach (var effect in new[] { "AnimateMinMax", "ComboBoxAnimation", "ControlAnimations", "CursorShadow", "DropShadow",
                             "DWMAeroPeekEnabled", "DWMSaveThumbnailEnabled", "ListBoxSmoothScrolling", "ListviewAlphaSelect",
                             "ListviewShadow", "MenuAnimation", "SelectionFade", "TaskbarAnimations", "TooltipAnimation" })
                    User($@"Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects\{effect}", "DefaultValue", 0);
                User(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarAnimations", 0);
                User(@"Software\Microsoft\Windows\DWM", "EnableAeroPeek", 0);
                User(@"Control Panel\Desktop\WindowMetrics", "MinAnimate", "0");
                break;
            case "gs-gamedvr":
                User(@"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", 0);
                User(@"System\GameConfigStore", "GameDVR_Enabled", 0);
                Machine(@"Policies\Microsoft\Windows\GameDVR", "AllowGameDVR", 0);
                break;
            case "gs-error-reporting":
                Machine(@"Policies\Microsoft\Windows\Windows Error Reporting", "Disabled", 1);
                Machine(@"Microsoft\Windows\Windows Error Reporting", "Disabled", 1);
                break;
            case "gs-startup-delay":
                User(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Serialize", "StartupDelayInMSec", 0);
                break;
            case "gs-fast-startup-off":
                values.Add(new(PolicyHive.System, @"{ControlSet}\Control\Session Manager\Power", "HiberbootEnabled", 0));
                break;
            case "gs-wu-drivers-off":
                Machine(@"Policies\Microsoft\Windows\WindowsUpdate", "ExcludeWUDriversInQualityUpdate", 1);
                Machine(@"Policies\Microsoft\Windows\DriverSearching", "SearchOrderConfig", 0);
                break;
            case "gs-defer-feature-updates":
                Machine(@"Policies\Microsoft\Windows\WindowsUpdate", "DeferFeatureUpdates", 1);
                Machine(@"Policies\Microsoft\Windows\WindowsUpdate", "DeferFeatureUpdatesPeriodInDays", 365);
                break;
            case "gs-uac-never":
                Machine(@"Microsoft\Windows\CurrentVersion\Policies\System", "ConsentPromptBehaviorAdmin", 0);
                Machine(@"Microsoft\Windows\CurrentVersion\Policies\System", "EnableLUA", 1);
                break;
            case "gs-memory-integrity-off":
                values.Add(new(PolicyHive.System, @"{ControlSet}\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity", "Enabled", 0));
                break;
            case "gs-mrt-off":
                Machine(@"Policies\Microsoft\MRT", "DontOfferThroughWUAU", 1);
                break;
            case "gs-biometrics-off":
                Machine(@"Policies\Microsoft\Biometrics", "Enabled", 0);
                break;
            case "device-encryption":
                values.Add(new(PolicyHive.System, @"{ControlSet}\Control\BitLocker", "PreventDeviceEncryption", 1));
                break;
        }
        return values;
    }
}
