namespace Tiny11Builder.Core;

/// <summary>
/// Components this fork never removes or disables: Microsoft Defender and everything it depends on, the WebView2
/// runtime (and the updater that services it), and the servicing stack / component store / Windows Update.
/// <see cref="Enforce"/> runs inside <see cref="BuildRecipe.ValidateOptions"/>, so the GUI, the command line,
/// recipe files and resumed jobs all go through the same guard. There is no override.
/// </summary>
public static class LockedComponents
{
    public sealed record LockedItem(string Group, string Name, string Why);

    /// <summary>Human-readable list shown by <c>--list-locked</c>, the README and the review page.</summary>
    public static IReadOnlyList<LockedItem> Summary { get; } =
    [
        new("Microsoft Defender", "WinDefend, WdFilter, WdBoot, WdNisDrv, WdNisSvc, MsSecFlt, MsSecCore, Sense",
            "Antivirus engine, boot/filter drivers, network inspection and the endpoint sensor."),
        new("Microsoft Defender", "SecurityHealthService, wscsvc, Windows Security app (Microsoft.SecHealthUI)",
            "Windows Security Center and the Windows Security app."),
        new("Microsoft Defender", "SmartScreen (smartscreen.exe, Microsoft.Windows.AppRep.ChxApp, SmartScreen policies)",
            "Reputation checks for downloads and apps."),
        new("Microsoft Defender", "Defender scheduled tasks, platform and signature folders",
            "Program Files\\Windows Defender, ProgramData\\Microsoft\\Windows Defender and the Windows Defender task folder."),
        new("WebView2", "Program Files (x86)\\Microsoft\\EdgeWebView, EdgeUpdate, System32\\Microsoft-Edge-Webview, Microsoft.Win32WebViewHost",
            "Runtime used by Widgets, Teams, Outlook, many installers and third-party apps. EdgeUpdate keeps it patched."),
        new("Servicing", "WinSxS component store, servicing stack, TrustedInstaller, CBS",
            "Required for Windows Update, sfc /scannow, DISM /RestoreHealth and adding features later."),
        new("Servicing", "wuauserv, UsoSvc, WaaSMedicSvc, BITS, CryptSvc, DoSvc and Windows Update policies that switch updates off",
            "Keeps security updates and Defender platform updates flowing."),
        new("Compatibility", "Tiny11 Core mode and the 'remove WOW64' payload group",
            "Core disables Defender and prunes WinSxS; removing WOW64 breaks the 32-bit WebView2 updater (EdgeUpdate)."),
    ];

    private static readonly HashSet<string> Services = new(StringComparer.OrdinalIgnoreCase)
    {
        // Defender and Security Center
        "WinDefend", "WdFilter", "WdBoot", "WdNisDrv", "WdNisSvc", "MsSecFlt", "MsSecCore", "MsSecWfp", "Sense",
        "SecurityHealthService", "wscsvc", "SgrmBroker", "SgrmAgent", "webthreatdefsvc", "webthreatdefusersvc",
        // Servicing and Windows Update
        "TrustedInstaller", "wuauserv", "UsoSvc", "WaaSMedicSvc", "BITS", "CryptSvc", "DoSvc", "msiserver",
        // WebView2 / Edge updater (WebView2 is serviced by EdgeUpdate)
        "edgeupdate", "edgeupdatem", "MicrosoftEdgeElevationService",
    };

    private static readonly string[] AppPrefixes =
    [
        "Microsoft.SecHealthUI", "Microsoft.Windows.SecHealthUI", "Microsoft.Windows.AppRep.ChxApp",
        "Microsoft.Win32WebViewHost", "Microsoft.WindowsAppRuntime", "Microsoft.VCLibs", "Microsoft.UI.Xaml",
        "Microsoft.DesktopAppInstaller", // winget: the toolbox and the Store reinstall path depend on it
    ];

    private static readonly string[] PackageAndFeatureMarkers =
    [
        "Windows-Defender", "Defender", "SecHealth", "SecurityHealth", "SmartScreen", "AppRep",
        "ServicingStack", "Servicing-Stack", "Package_for_ServicingStack", "WindowsUpdate", "Windows-Update",
        "WebView", "EdgeWebView", "Microsoft-Edge-Webview", "UpdateStack", "Microsoft-Windows-Client-Desktop-Required",
    ];

    private static readonly string[] LockedPaths =
    [
        @"Program Files\Windows Defender", @"Program Files (x86)\Windows Defender",
        @"Program Files\Windows Defender Advanced Threat Protection", @"ProgramData\Microsoft\Windows Defender",
        @"Windows\System32\smartscreen.exe", @"Windows\System32\SecurityHealthService.exe",
        @"Windows\System32\SecurityHealthSystray.exe", @"Windows\System32\drivers\wd",
        @"Windows\System32\Tasks\Microsoft\Windows\Windows Defender",
        @"Program Files (x86)\Microsoft\EdgeWebView", @"Program Files\Microsoft\EdgeWebView",
        @"Program Files (x86)\Microsoft\EdgeUpdate", @"Program Files\Microsoft\EdgeUpdate",
        @"Windows\System32\Microsoft-Edge-Webview", @"Windows\SystemApps\Microsoft.Win32WebViewHost_cw5n1h2txyewy",
        @"Windows\WinSxS", @"Windows\servicing", @"Windows\SoftwareDistribution", @"Windows\System32\CatRoot",
        @"Windows\SysWOW64", @"Windows\SysArm32",
    ];

    /// <summary>Cleanup option ids that conflict with the locks. They stay in the catalog so old recipes get a clear error.</summary>
    public static IReadOnlySet<string> LockedOptionIds { get; } = new HashSet<string>(StringComparer.Ordinal) { "remove-wow64" };

    private static readonly string[] PolicyKeyMarkers =
    [
        @"Policies\Microsoft\Windows Defender", @"Microsoft\Windows Defender", @"Windows Defender Security Center",
        @"Policies\Microsoft\Windows\System\EnableSmartScreen", @"PhishingFilter", @"AppHost\EnableWebContentEvaluation",
        @"Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update",
    ];

    private static readonly HashSet<string> LockedPolicyNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "EnableSmartScreen", "SmartScreenEnabled", "ShellSmartScreenLevel", "DisableAntiSpyware", "DisableRealtimeMonitoring",
        "DisableWindowsUpdateAccess", "NoAutoUpdate", "SetDisableUXWUAccess", "DoNotConnectToWindowsUpdateInternetLocations",
        "PausedFeatureStatus", "PausedQualityStatus", "PauseFeatureUpdatesEndTime", "PauseQualityUpdatesEndTime",
        "PauseUpdatesExpiryTime", "DisableOSUpgrade",
    };

    public static bool IsLockedService(string name) =>
        Services.Contains(name) || name.StartsWith("Wd", StringComparison.OrdinalIgnoreCase) && name.Length <= 10 && name is not "WdiServiceHost" and not "WdiSystemHost";

    public static bool IsLockedApp(string packageOrDisplayName) =>
        AppPrefixes.Any(prefix => packageOrDisplayName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));

    public static bool IsLockedPackageOrFeature(string identity) =>
        PackageAndFeatureMarkers.Any(marker => identity.Contains(marker, StringComparison.OrdinalIgnoreCase));

    public static bool IsLockedPath(string relative)
    {
        var normalized = relative.Replace('/', '\\').Trim('\\');
        return LockedPaths.Any(locked =>
            normalized.Equals(locked, StringComparison.OrdinalIgnoreCase) ||
            normalized.StartsWith(locked + "\\", StringComparison.OrdinalIgnoreCase) ||
            // Removing a parent of a locked path removes the locked path too.
            locked.StartsWith(normalized + "\\", StringComparison.OrdinalIgnoreCase));
    }

    public static bool IsLockedPolicy(PolicyValue value)
    {
        if (LockedPolicyNames.Contains(value.Name)) return true;
        var key = value.Key;
        if (PolicyKeyMarkers.Any(marker => key.Contains(marker, StringComparison.OrdinalIgnoreCase))) return true;
        var servicePrefix = @"\Services\";
        var at = key.IndexOf(servicePrefix, StringComparison.OrdinalIgnoreCase);
        if (at >= 0)
        {
            var service = key[(at + servicePrefix.Length)..].Split('\\')[0];
            if (IsLockedService(service)) return true;
        }
        return false;
    }

    public static bool IsLocked(ImageItemKind kind, string identity) => kind switch
    {
        ImageItemKind.Service => IsLockedService(identity),
        ImageItemKind.ProvisionedApp or ImageItemKind.SystemApp => IsLockedApp(identity) || IsLockedPackageOrFeature(identity),
        ImageItemKind.Feature or ImageItemKind.Capability or ImageItemKind.Package => IsLockedPackageOrFeature(identity),
        // Individual WinSxS component folders are the servicing store itself.
        ImageItemKind.ComponentPayload => true,
        ImageItemKind.FilePayload => IsLockedPath(identity),
        _ => false
    };

    /// <summary>Every reason a recipe would touch a locked component. Empty means the recipe is allowed.</summary>
    public static IReadOnlyList<string> Violations(BuildRecipe recipe)
    {
        var problems = new List<string>();
        if (recipe.Flavor == BuildFlavor.Core || recipe.Mode == BuildMode.Tiny11Core)
            problems.Add("Tiny11 Core disables Defender and Windows Update and prunes the component store. This fork keeps them; use Tiny11 or Custom.");
        foreach (var id in recipe.SelectedOptions ?? [])
        {
            if (LockedOptionIds.Contains(id))
                problems.Add($"Cleanup option '{id}' would break a locked component (WebView2 updater / 32-bit servicing).");
            var option = CleanupCatalog.Options.FirstOrDefault(o => o.Id == id);
            if (option is null) continue;
            if (option.Kind == OptionKind.App)
                foreach (var target in option.Targets.Where(IsLockedApp))
                    problems.Add($"Cleanup option '{id}' targets locked app {target}.");
            if (option.Kind is OptionKind.Feature or OptionKind.Capability)
                foreach (var target in option.Targets.Where(IsLockedPackageOrFeature))
                    problems.Add($"Cleanup option '{id}' targets locked component {target}.");
            if (option.Kind == OptionKind.File)
                foreach (var target in option.Targets.Where(IsLockedPath))
                    problems.Add($"Cleanup option '{id}' deletes locked path {target}.");
            foreach (var value in PolicyCatalog.ForOption(id).Where(IsLockedPolicy))
                problems.Add($"Cleanup option '{id}' writes {value.Key}\\{value.Name}, which would weaken a locked component.");
            foreach (var service in PostInstallCatalog.ServicesFor(id).Where(IsLockedService))
                problems.Add($"Cleanup option '{id}' disables locked service {service}.");
            foreach (var task in PostInstallCatalog.TasksFor(id).Where(IsLockedTask))
                problems.Add($"Cleanup option '{id}' disables locked scheduled task {task}.");
        }
        foreach (var action in recipe.ExpertActions ?? [])
            if (action is not null && IsLocked(action.Kind, action.Identity))
                problems.Add($"Custom action '{action.Mode} {action.Kind}: {action.Identity}' touches a locked component " +
                             (action.Kind == ImageItemKind.ComponentPayload ? "(WinSxS component store)." : "(Defender, WebView2 or servicing)."));
        return problems;
    }

    public static bool IsLockedTask(string path) =>
        path.Contains("Windows Defender", StringComparison.OrdinalIgnoreCase) ||
        path.Contains("UpdateOrchestrator", StringComparison.OrdinalIgnoreCase) ||
        path.Contains("WindowsUpdate", StringComparison.OrdinalIgnoreCase) ||
        path.Contains("WaaSMedic", StringComparison.OrdinalIgnoreCase) ||
        path.Contains("Servicing", StringComparison.OrdinalIgnoreCase) ||
        path.Contains("ExploitGuard", StringComparison.OrdinalIgnoreCase) ||
        path.Contains("AppID\\SmartScreen", StringComparison.OrdinalIgnoreCase);

    public const string RefusalPrefix = "This recipe would remove or weaken a locked component (Defender, WebView2 or the servicing stack):";

    public static InvalidDataException Refuse(IEnumerable<string> problems) =>
        new(RefusalPrefix + "\n- " + string.Join("\n- ", problems));

    public static void Enforce(BuildRecipe recipe)
    {
        var problems = Violations(recipe);
        if (problems.Count > 0)
            throw Refuse(problems);
    }
}

