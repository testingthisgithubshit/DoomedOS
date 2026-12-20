namespace Tiny11Builder.Core;

public static class CleanupCatalog
{
    public static IReadOnlyList<CleanupOption> Options { get; } =
    [
        App("copilot-app", "Copilot (app, taskbar button and policy)", "Remove the preinstalled Copilot apps, hide the Copilot taskbar button and turn Copilot off by policy. Shared runtimes and shell components stay.", true, true,
            "Microsoft.Copilot", "Microsoft.Windows.Copilot", "Microsoft.549981C3F5F10"),
        App("outlook", "New Outlook and Mail", "Remove Outlook and the retired Mail / Calendar apps.", true, true,
            "Microsoft.OutlookForWindows", "microsoft.windowscommunicationsapps"),
        App("teams", "Teams", "Remove personal Teams clients.", true, true, "MSTeams", "MicrosoftTeams", "Microsoft.Windows.Teams"),
        App("xbox", "Xbox and gaming overlays", "Remove Xbox apps and Game Bar. Gaming sign-in and recording may be unavailable.", true, true,
            "Microsoft.GamingApp", "Microsoft.XboxApp", "Microsoft.Xbox.TCUI", "Microsoft.XboxGameOverlay",
            "Microsoft.XboxGamingOverlay", "Microsoft.XboxIdentityProvider", "Microsoft.XboxSpeechToTextOverlay"),
        App("news-weather", "News, weather and Bing apps", "Remove packaged feed apps; local Windows Search is preserved.", true, true,
            "Microsoft.BingNews", "Microsoft.BingWeather", "Microsoft.BingSearch"),
        App("office-promos", "Microsoft 365 promotions", "Remove Office Hub and Office push-notification promotional apps.", true, true,
            "Microsoft.MicrosoftOfficeHub", "Microsoft.OfficePushNotificationUtility"),
        App("clipchamp", "Clipchamp", "Remove the bundled video editor.", true, true, "Clipchamp.Clipchamp"),
        App("solitaire", "Solitaire", "Remove bundled games.", true, true, "Microsoft.MicrosoftSolitaireCollection"),
        App("phone", "Phone Link and cross-device host", "Remove Phone Link and both cross-device hosts used for mobile-device integration. Cross-device features stop working.", true, true,
            "Microsoft.YourPhone", "Microsoft.Windows.CrossDevice", "MicrosoftWindows.CrossDevice"),
        App("widgets", "Widgets (board app and policy)", "Remove the Web Experience Pack that draws Widgets, turn Widgets off by policy and hide its taskbar entry. WebView2 is kept.", true, true,
            "MicrosoftWindows.Client.WebExperience"),
        App("feedback", "Feedback, tips and help", "Remove Feedback Hub, Get Help, and introductory apps.", true, true,
            "Microsoft.WindowsFeedbackHub", "Microsoft.GetHelp", "Microsoft.Getstarted"),
        App("devhome", "Dev Home and Power Automate", "Remove Dev Home and Power Automate Desktop.", true, true,
            "Microsoft.Windows.DevHome", "Microsoft.PowerAutomateDesktop"),
        App("social", "People, To Do, Family and Skype", "Remove optional organizer and communication apps.", true, true,
            "Microsoft.People", "Microsoft.Todos", "Microsoft.SkypeApp", "MicrosoftCorporationII.MicrosoftFamily"),
        App("maps", "Maps and Mixed Reality", "Remove retired Maps and Mixed Reality clients.", true, true,
            "Microsoft.WindowsMaps", "Microsoft.MixedReality.Portal"),
        App("media", "Media Player and Movies", "Remove bundled media playback apps; codecs and shared frameworks remain.", false, true,
            "Microsoft.ZuneMusic", "Microsoft.ZuneVideo"),
        App("utilities", "Clock, Recorder and Sticky Notes", "Remove optional personal utilities.", false, true,
            "Microsoft.WindowsAlarms", "Microsoft.WindowsSoundRecorder", "Microsoft.MicrosoftStickyNotes"),
        App("quickassist", "Quick Assist", "Remove Microsoft's remote-assistance client.", false, true, "MicrosoftCorporationII.QuickAssist"),
        App("paint", "Paint, 3D Viewer and OneNote", "Remove Paint, 3D Viewer and OneNote. Leave unchecked to keep them.", false, false,
            "Microsoft.Paint", "Microsoft.MSPaint", "Microsoft.Microsoft3DViewer", "Microsoft.Office.OneNote"),
        App("camera", "Camera", "Remove the Camera app, not camera drivers.", false, false, "Microsoft.WindowsCamera"),
        App("terminal", "Windows Terminal", "Remove Terminal. PowerShell and Command Prompt remain.", false, false, "Microsoft.WindowsTerminal"),
        App("oem", "OEM promotional apps", "Remove Intel management status and Dolby promotional applications, not drivers.", false, false,
            "AppUp.IntelManagementandSecurityStatus", "DolbyLaboratories.DolbyAccess", "DolbyLaboratories.DolbyDigitalPlusDecoderOEM"),
        new("edge-files", "Remove Edge (keep WebView2)", "Delete the Edge browser files. WebView2 and its updater are locked and kept, so apps that need WebView2 keep working. Updates may reinstall Edge.",
            "Advanced / original builder", OptionKind.File, false, false, []),
        new("onedrive-files", "OneDrive installer files", "Remove both architecture-specific OneDrive installers from the offline image.",
            "Advanced / original builder", OptionKind.File, false, false, []),
        new("language-extras", "Speech, OCR and handwriting payloads", "Remove the speech, text-to-speech, OCR and handwriting capabilities in every image language through DISM; basic language support stays. Voice typing, Narrator voices and OCR stop working.",
            "Optional features", OptionKind.Capability, false, false,
            ["Language.Handwriting", "Language.OCR", "Language.Speech", "Language.TextToSpeech"]),
        new("legacy-capabilities", "WordPad, Steps Recorder, Math Recognizer, extra wallpapers", "Remove WordPad, Steps Recorder, Math Recognizer and the extended wallpaper pack where installed. The legacy Media Player is its own choice.",
            "Optional features", OptionKind.Capability, false, true,
            ["Microsoft.Windows.WordPad", "App.StepsRecorder", "MathRecognizer", "Microsoft.Windows.Wallpaper.Extended"]),
        Feature("xps", "XPS printing", "Disable optional XPS printing and remove its payload.", false, true, "Printing-XPSServices-Features"),
        Feature("workfolders", "Work Folders", "Disable enterprise Work Folders sync and remove its payload.", false, true, "WorkFolders-Client"),
        Feature("legacy", "Legacy Internet Explorer", "Disable the retired Internet Explorer optional feature where present.", true, true,
            "Internet-Explorer-Optional-amd64", "Internet-Explorer-Optional-arm64"),
        Feature("recall-feature", "Recall (feature and policy)", "Turn Recall off by policy and remove its optional-feature payload when this image exposes it to DISM.", true, true, "Recall"),
        Policy("ads", "Ads, recommendations and sponsored apps", "Suppress consumer content, Settings suggestions, Explorer promotions and welcome tips.", true, true),
        Policy("privacy", "Optional diagnostics and personalization", "Keep required diagnostic data. Disable advertising ID, personalized suggestions and input collection.", true, true),
                Policy("search", "Web search, Bing and Start suggestions", "Turn off Bing web results, web suggestions, cloud search, search highlights and Start recommendations for new users; local search stays.", true, true),
        Policy("onedrive", "OneDrive sync (policy only)", "Disable OneDrive sync by policy. OneDrive binaries are retained; use this only if you do not need sync.", true, true),
        Policy("edge", "Edge first-run, sidebar and promos (policy only)", "Suppress first-run, sidebar and recommendations. Preserve Edge and WebView2 for app compatibility.", true, true),
        Policy("oobe", "Setup privacy and finish-setting-up nags", "Suppress privacy setup and post-sign-in setup suggestions without creating accounts or accepting the EULA.", true, true),
        Policy("cleanup", "Component store cleanup (ResetBase)", "Remove superseded component versions and reset the component base: the biggest single size saving. Servicing and Windows Update keep working; already installed updates can no longer be uninstalled.", true, true),
        Policy("hardware-bypass", "Bypass setup hardware requirements", "Set CPU, RAM, TPM, storage and Secure Boot bypass values in setup and Windows. Unsupported hardware may not work.", false, false),
        Policy("reserved-storage", "Disable reserved storage", "Stop reserving disk space for updates. This can leave less space available during servicing.", false, false),
        Policy("device-encryption", "Disable automatic device encryption", "Prevent automatic BitLocker device encryption; do not use if you require encryption by default.", false, false),
        NativePayloadOptions.Option("remove-wow64", "32-bit application support", "Remove SysWOW64 and 32-bit shared files. 32-bit applications will not work."),
        NativePayloadOptions.Option("remove-desktop-netfx", "Desktop .NET Framework", "Remove desktop .NET payloads and native-image caches. Managed applications may stop working."),
        NativePayloadOptions.Option("remove-ime-files", "IME input methods", "Remove Asian-language input-method payloads. Keep this group unchecked if you need those input methods."),
        NativePayloadOptions.Option("remove-print-drivers", "Printer and scanner driver payloads", "Remove matching printer/scanner driver-store folders. Storage, USB, display and network drivers are not selected."),
        NativePayloadOptions.Option("remove-extra-media", "Wallpapers, sounds and help", "Remove bundled wallpapers, system sounds, help files and optional cursor artwork."),
        // ---- Fork additions: Tiny11 (NTLite 26300) and Ghost Spectre 25H2 changes, all opt-in and Custom-only.
        // Every entry is unchecked by default and never part of the Tiny11 or Tiny11 Core presets.
        Extra(App("gs-store", "Microsoft Store", "Ghost Spectre: remove the Store and its purchase helper. Store apps and some app updates stop until you reinstall it (Toolbox: Reinstall Microsoft Store). winget stays.",
            false, false, "Microsoft.WindowsStore", "Microsoft.StorePurchaseApp", "Microsoft.Services.Store.Engagement"), "Ghost Spectre"),
        Extra(App("gs-inbox-tools", "Calculator, Notepad, Photos and Snipping Tool", "Ghost Spectre: remove the small inbox tools. Reinstall any of them later with winget or the Store.",
            false, false, "Microsoft.WindowsCalculator", "Microsoft.WindowsNotepad", "Microsoft.Windows.Photos", "Microsoft.ScreenSketch"), "Ghost Spectre"),
        Extra(App("gs-web-media", "Web Media Extensions", "Ghost Spectre: remove OGG/Vorbis/Theora web media codecs. HEVC, AV1, VP9, HEIF and WebP codecs stay.",
            false, false, "Microsoft.WebMediaExtensions"), "Ghost Spectre"),
        Extra(App("t11-gaming-identity", "Edge Game Assist", "Tiny11: remove Edge Game Assist, the in-game browser overlay. Xbox sign-in is a separate choice (Xbox and gaming overlays).",
            false, false, "Microsoft.Edge.GameAssist"), "Tiny11"),
        Extra(Feature("t11-hyperv", "Hyper-V", "Tiny11: disable Hyper-V and remove its payload. Memory Integrity, WSL 2 and Virtual Machine Platform do not need it and keep working.",
            false, false, "Microsoft-Hyper-V-All", "Microsoft-Hyper-V", "Microsoft-Hyper-V-Tools-All", "Microsoft-Hyper-V-Management-PowerShell",
            "Microsoft-Hyper-V-Hypervisor", "Microsoft-Hyper-V-Services", "Microsoft-Hyper-V-Management-Clients"), "Tiny11"),
        Extra(Feature("t11-sandbox", "Windows Sandbox", "Tiny11: disable Windows Sandbox and remove its payload.", false, false, "Containers-DisposableClientVM"), "Tiny11"),
        Extra(Feature("t11-media-features", "Legacy Windows Media Player", "Tiny11: remove the legacy Windows Media Player optional feature and capability. The modern Media Player app is a separate choice.",
            false, false, "WindowsMediaPlayer"), "Tiny11"),
        Extra(Feature("t11-smb1-and-legacy", "SMB 1.0 and legacy components", "Tiny11: remove SMB 1.0 client/server and DirectPlay where present. This improves security; very old NAS boxes may need SMB 1.",
            false, false, "SMB1Protocol", "SMB1Protocol-Client", "SMB1Protocol-Server", "SMB1Protocol-Deprecation", "DirectPlay", "LegacyComponents"), "Tiny11"),
        Extra(Policy("t11-telemetry", "Telemetry services, tasks and feedback prompts", "Tiny11: set the Connected User Experiences (DiagTrack) and WAP push services to disabled, stop feedback prompts, limit diagnostic log and dump uploads, and disable the compatibility-appraiser, CEIP, feedback and WinSAT scheduled tasks at first boot (disabled, not deleted). Required diagnostic data level is left to the 'privacy' option."), "Tiny11"),
        Extra(Policy("gs-consumer-reinstall", "Block silent reinstall of Outlook, Dev Home and Chat", "Ghost Spectre: mark the update orchestrator's Outlook/Dev Home/Cross-device/Teams reinstall jobs as done and stop Chat auto-install. Pair with the matching app removals."), "Ghost Spectre"),
        Extra(Policy("gs-explorer", "File Explorer: extensions, This PC, no recent items", "Ghost Spectre: show file extensions, open Explorer to This PC, hide recent and frequent items in Home."), "Ghost Spectre"),
        Extra(Policy("gs-context-menu", "Classic right-click menu", "Ghost Spectre: use the full Windows 10 style context menu for new users. The Toolbox can switch it back."), "Ghost Spectre"),
        Extra(Policy("gs-taskbar", "Clean taskbar", "Ghost Spectre: hide the Task View button and use a search icon instead of the search box. Widgets and Chat buttons are handled by their own choices."), "Ghost Spectre"),
        Extra(Policy("gs-low-ram", "Low-RAM optimization (SvcHost merge, MMAgent, prefetch, background apps)", "Ghost Spectre-style idle RAM trim: merges svchost services up to 64 GB, disables Memory Compression/Page Combining/Application PreLaunch at first boot, turns off Prefetch/Superfetch, global background UWP apps, Delivery Optimization P2P, transparency, and WerSvc/DusmSvc. Defender, WebView2 and Windows Update stay locked. Typical idle RAM: ~1.2-2.0 GB with Defender on (~0.8-1.2 GB if VBS/HVCI is off and SysMain/Search are also disabled in Remove components)."), "Ghost Spectre"),
        Extra(Policy("gs-visual-performance", "Visual effects: best performance", "Ghost Spectre: turn off animations, shadows and peek for new users; font smoothing and thumbnails stay on."), "Ghost Spectre"),
        Extra(Policy("gs-gamedvr", "Game DVR background recording", "Ghost Spectre: turn off Game Bar background capture (Game DVR). Game Mode is unaffected."), "Ghost Spectre"),
        Extra(Policy("gs-error-reporting", "Windows Error Reporting uploads", "Ghost Spectre: stop sending crash reports to Microsoft. Local event logs are kept."), "Ghost Spectre"),
        Extra(Policy("gs-startup-delay", "Remove startup app delay", "Ghost Spectre: start Run-key apps immediately after sign-in instead of after Windows' built-in delay."), "Ghost Spectre"),
        Extra(Policy("gs-fast-startup-off", "Fast Startup off", "Ghost Spectre: make Shut down a real shutdown. Fixes dual-boot and driver-update issues; cold boots get a little slower."), "Ghost Spectre"),
        Extra(Policy("gs-wu-drivers-off", "No driver updates through Windows Update", "Ghost Spectre-style: keep Windows Update from replacing GPU and other drivers. Security and quality updates are unaffected."), "Ghost Spectre"),
        Extra(Policy("gs-defer-feature-updates", "Defer feature updates for 365 days", "Safe replacement for Ghost Spectre's 'pause updates until 2077': feature (version) upgrades wait a year; monthly security updates keep installing. Pro and higher."), "Ghost Spectre"),
        Extra(new CleanupOption("gs-services-trim", "Disable rarely used services", "Ghost Spectre: at first boot set Maps, Retail Demo, BranchCache, Phone, SMS router, Offline Files, Fax, Remote Registry and similar services to Disabled if present. Security, audio, Bluetooth, touch and biometrics services are excluded.",
            "Fork: post-install", OptionKind.PostInstall, false, false, []), "Ghost Spectre"),
        Extra(new CleanupOption("gs-hibernation-off", "Hibernation off", "Ghost Spectre: run powercfg /hibernate off at first boot to free hiberfil.sys space. Laptops lose hibernate on low battery; Fast Startup is also turned off.",
            "Fork: post-install", OptionKind.PostInstall, false, false, []), "Ghost Spectre"),
        Extra(new CleanupOption("gs-print-spooler-off", "Disable Print Spooler", "Ghost Spectre (warning): no printing, scanning-to-print or Microsoft Print to PDF until re-enabled from the Toolbox. Reduces print-related attack surface.",
            "Fork: post-install", OptionKind.PostInstall, false, false, []), "Ghost Spectre"),
        Extra(new CleanupOption("gs-toolbox", Branding.ToolboxName + " (Ghost Toolbox replacement)", "Ghost Spectre: add a readable PowerShell toolbox to Start (runs as administrator): winget app installs, Store reinstall, Defender status/update, cleanup, repair, .NET 3.5 and reversible tweaks. No bundled binaries.",
            "Fork: post-install", OptionKind.PostInstall, false, false, []), "Ghost Spectre"),
        Extra(new CleanupOption(SetupMenu.OptionId, "Setup boot menu (Ghost Spectre-style)", "Ghost Spectre: when the USB boots, show a text menu before Windows Setup: install, command prompt, file browser, load a driver, list disks, DiskPart, Registry Editor, restart or shut down. Open batch script in boot.wim; nothing is added to the installed Windows.",
            "Fork: installer", OptionKind.PostInstall, false, false, []), "Ghost Spectre"),
        Extra(new CleanupOption("sec-defender-signatures", "Update Defender signatures at first boot", "Fork addition: try Update-MpSignature during setup so protection is current before the first sign-in. Falls back to Windows Update if offline.",
            "Fork: post-install", OptionKind.PostInstall, false, false, []), "Fork"),
        Extra(Policy("gs-uac-never", "UAC: never prompt administrators (warning)", "Ghost Spectre default, OFF here. Administrators get no elevation prompt, so any program you approve to run as admin, or malware riding on it, changes the system silently. UAC (EnableLUA) itself stays on."), "Ghost Spectre", weakensSecurity: true),
        Extra(Policy("gs-memory-integrity-off", "Memory Integrity (HVCI) off (warning)", "Ghost Spectre default, OFF here. Lets unsigned or vulnerable kernel drivers load. Use only for a specific incompatible driver; some anti-cheat titles require it on."), "Ghost Spectre", weakensSecurity: true),
        Extra(Policy("gs-mrt-off", "Malicious Software Removal Tool via Windows Update off (warning)", "Ghost Spectre: stop the monthly MSRT download. Defender keeps real-time protection, but you lose that extra monthly sweep."), "Ghost Spectre", weakensSecurity: true),
        Extra(Policy("gs-biometrics-off", "Biometrics (Windows Hello face/fingerprint) off (warning)", "Ghost Spectre: disable biometric sign-in by policy. You will need a PIN or password."), "Ghost Spectre", weakensSecurity: true)
    ];

    private static CleanupOption Extra(CleanupOption option, string origin, bool weakensSecurity = false) => option with
    {
        Category = weakensSecurity ? "Fork: security-weakening (off by default)" :
            option.Kind == OptionKind.PostInstall ? option.Category :
            origin == "Tiny11" ? "Fork: Tiny11 extras" : "Fork: Ghost Spectre extras",
        CustomOnly = true, Origin = origin, WeakensSecurity = weakensSecurity
    };

    private static CleanupOption App(string id, string title, string description, bool balanced, bool minimal, params string[] targets)
        => new(id, title, description, "Bundled apps", OptionKind.App, balanced, minimal, targets);
    private static CleanupOption Feature(string id, string title, string description, bool balanced, bool minimal, params string[] targets)
        => new(id, title, description, "Optional features", OptionKind.Feature, balanced, minimal, targets);
    private static CleanupOption Policy(string id, string title, string description)
        => Policy(id, title, description, false, false);
    private static CleanupOption Policy(string id, string title, string description, bool balanced, bool minimal)
        => new(id, title, description, "Windows settings", OptionKind.Policy, balanced, minimal, []);

    public static string[] ForPreset(CleanupPreset preset) => Options.Where(o => !o.CustomOnly)
        .Where(o => preset switch
        {
            CleanupPreset.Balanced => o.Balanced,
            CleanupPreset.Minimal => o.Minimal,
            CleanupPreset.Original => o.Kind == OptionKind.App || o.Id is not ("language-extras" or "legacy-capabilities"),
            _ => false
        })
        .Select(o => o.Id).ToArray();

    public static string[] ForMode(BuildMode mode) => mode switch
    {
        BuildMode.Tiny11 => ForPreset(CleanupPreset.Original),
        BuildMode.Tiny11Core => Options.Where(o => o.Minimal || o.Id is
            "language-extras" or "edge-files" or "onedrive-files" or
            "hardware-bypass" or "reserved-storage" or "device-encryption")
            .Select(o => o.Id).ToArray(),
        BuildMode.Custom => [],
        _ => throw new ArgumentOutOfRangeException(nameof(mode))
    };

    public static BuildMode ModeForRecipe(BuildRecipe recipe)
    {
        if (recipe.Mode is { } mode) return mode;
        var preset = recipe.Flavor == BuildFlavor.Core ? BuildMode.Tiny11Core : BuildMode.Tiny11;
        return !recipe.ShrinkBootImage && recipe.ExpertActions.Length == 0 && recipe.IsoSizeLimitBytes is null &&
            recipe.SelectedOptions.ToHashSet(StringComparer.Ordinal).SetEquals(ForMode(preset))
            ? preset : BuildMode.Custom;
    }

    public static bool MatchesApp(CleanupOption option, ProvisionedApp app) =>
        option.Kind == OptionKind.App && option.Targets.Any(target =>
            app.DisplayName.Equals(target, StringComparison.OrdinalIgnoreCase) &&
            app.PackageName.StartsWith(target + "_", StringComparison.OrdinalIgnoreCase));
}
