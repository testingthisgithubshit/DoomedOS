using System.Globalization;
using System.Text;

namespace Tiny11Builder.Core;

/// <summary>How a component in <see cref="ComponentCatalog"/> is removed or turned off.</summary>
public enum ComponentKind { App, Capability, Feature, Service, Task, Payload }

/// <summary>How much of Windows relies on a component.</summary>
public enum ComponentNecessity
{
    /// <summary>Safe to remove for most people: bloat, legacy or rarely used extras.</summary>
    Optional,
    /// <summary>Removable, but some common Windows feature or app needs it (see NecessityNote).</summary>
    Necessary,
    /// <summary>Core part of Windows that DoomedOS keeps; never removable.</summary>
    Essential
}

/// <summary>
/// One removable (or deliberately locked) part of Windows that is not already a choice on the option steps.
/// Sizes are rounded estimates of the installed footprint ("~"), never measured values for a specific image.
/// </summary>
public sealed record ComponentItem(string Id, ComponentKind Kind, string Group, string Title, string Description,
    string[] Targets, double SizeMB)
{
    public bool Locked { get; init; }
    public string LockReason { get; init; } = "";
    /// <summary>Something people still use may stop working; shown as a caution.</summary>
    public bool Caution { get; init; }
    /// <summary>Necessity tier; locked items are always Essential.</summary>
    public ComponentNecessity Necessity { get; init; }
    /// <summary>Short plain note on what needs a Necessary component.</summary>
    public string NecessityNote { get; init; } = "";
    /// <summary>Ids of components this one needs: removing those breaks this one too.</summary>
    public string[] DependsOn { get; init; } = [];
    /// <summary>Related-feature family shown as one visual stack ("" = none).</summary>
    public string StackGroup { get; init; } = "";
    public string NecessityLabel => Necessity switch
    {
        ComponentNecessity.Essential => "Locked · Essential",
        ComponentNecessity.Necessary => "Necessary",
        _ => "Optional"
    };
    public string SizeLabel => ComponentCatalog.SizeLabel(Kind, SizeMB);
    public string SizeBasis => Kind is ComponentKind.Service or ComponentKind.Task ? "disabled only, nothing deleted" :
        "estimate: typical installed size, rounded";
}

/// <summary>
/// The "Remove components" step: every additional app, capability, optional feature, service and scheduled task
/// DoomedOS can remove or disable, plus the items that stay locked. Nothing here duplicates an option: the
/// duplicate test proves that no target is owned by both an option and a component.
/// </summary>
public static class ComponentCatalog
{
    public const string RegistryOnlyLabel = "registry only, ~0 MB";

    private static ComponentItem App(string id, string group, string title, string description, double mb, params string[] packages) =>
        new(id, ComponentKind.App, group, title, description, packages, mb);
    private static ComponentItem Cap(string id, string group, string title, string description, double mb, params string[] names) =>
        new(id, ComponentKind.Capability, group, title, description, names, mb);
    private static ComponentItem Feat(string id, string group, string title, string description, double mb, params string[] names) =>
        new(id, ComponentKind.Feature, group, title, description, names, mb);
    private static ComponentItem Svc(string id, string group, string title, string description, params string[] names) =>
        new(id, ComponentKind.Service, group, title, description, names, 0);
    private static ComponentItem Task(string id, string group, string title, string description, params string[] paths) =>
        new(id, ComponentKind.Task, group, title, description, paths, 0);
    private static ComponentItem Locked(ComponentItem item, string reason) => item with { Locked = true, LockReason = reason };
    private static ComponentItem Careful(ComponentItem item) => item with { Caution = true };

    private static IReadOnlyList<ComponentItem> Defined { get; } =
    [
        // ---- Store apps (provisioned Appx) not covered by an option
        App("app-av1", "Media codecs", "AV1 Video Extension", "AV1 video decoding for Photos, Media Player and browsers that use Media Foundation.", 5, "Microsoft.AV1VideoExtension"),
        App("app-avc-encoder", "Media codecs", "AVC Encoder Video Extension", "H.264 encoding used by some capture and editing apps.", 3, "Microsoft.AVCEncoderVideoExtension"),
        App("app-heif", "Media codecs", "HEIF Image Extension", "Opens .heic/.heif photos from phones.", 5, "Microsoft.HEIFImageExtension"),
        App("app-hevc", "Media codecs", "HEVC Video Extension", "H.265 video where preinstalled (often OEM images only).", 3, "Microsoft.HEVCVideoExtension"),
        App("app-mpeg2", "Media codecs", "MPEG-2 Video Extension", "MPEG-2 video playback.", 3, "Microsoft.MPEG2VideoExtension"),
        App("app-raw", "Media codecs", "Raw Image Extension", "Camera RAW thumbnails and viewing.", 15, "Microsoft.RawImageExtension"),
        App("app-vp9", "Media codecs", "VP9 Video Extensions", "VP9 video decoding (common on the web).", 5, "Microsoft.VP9VideoExtensions"),
        App("app-webp", "Media codecs", "WebP Image Extension", "WebP thumbnails and viewing in Explorer and Photos.", 3, "Microsoft.WebpImageExtension"),
        Careful(App("app-start-experiences", "Shell apps", "Start menu experiences app", "Start menu side panels (phone companion and recommendations). Start itself keeps working.", 10, "Microsoft.StartExperiencesApp")),
        App("app-widgets-runtime", "Shell apps", "Widgets platform runtime", "Runtime used only by Widgets; pointless once the Widgets board is removed.", 10, "Microsoft.WidgetsPlatformRuntime"),
        App("app-compat-enhancements", "Shell apps", "Application Compatibility Enhancements", "Compatibility data package for older desktop apps.", 5, "Microsoft.ApplicationCompatibilityEnhancements"),
        Locked(App("app-defender-ui", "Locked", "Windows Security app", "Defender's user interface.", 25, "Microsoft.SecHealthUI"), "Defender is locked."),
        Locked(App("app-winget", "Locked", "App Installer (winget)", "winget and .msix installs; the Toolbox and Store reinstall depend on it.", 40, "Microsoft.DesktopAppInstaller"), "Needed to reinstall apps."),
        Locked(App("app-frameworks", "Locked", "App frameworks (VCLibs, UI.Xaml, Windows App Runtime)", "Shared runtimes many apps need.", 150, "Microsoft.VCLibs", "Microsoft.UI.Xaml", "Microsoft.WindowsAppRuntime"), "Shared runtimes other apps need."),

        // ---- Features on Demand (DISM capabilities)
        Careful(Cap("cap-hello-face", "Capabilities", "Windows Hello Face", "Face sign-in software. PIN, password and fingerprint keep working.", 70, "Hello.Face")),
        Cap("cap-powershell-ise", "Capabilities", "PowerShell ISE", "The legacy PowerShell script editor. PowerShell itself stays.", 10, "Microsoft.Windows.PowerShell.ISE"),
        Careful(Cap("cap-openssh-client", "Capabilities", "OpenSSH client", "The ssh/scp commands.", 10, "OpenSSH.Client")),
        Cap("cap-fax-scan", "Capabilities", "Windows Fax and Scan", "The legacy fax and scanning app.", 40, "Print.Fax.Scan"),
        Cap("cap-print-management", "Capabilities", "Print Management console", "printmanagement.msc for print servers.", 5, "Print.Management.Console"),
        Careful(Cap("cap-vbscript", "Capabilities", "VBScript", "Deprecated script engine. Some old installers and logon scripts still use it.", 5, "VBSCRIPT")),
        Cap("cap-wmic", "Capabilities", "WMIC command-line tool", "Deprecated wmic.exe. WMI and PowerShell CIM cmdlets stay.", 10, "WMIC"),
        Careful(Cap("cap-dx-database", "Capabilities", "DirectX configuration database", "Per-game DirectX compatibility settings. A few older games may misbehave.", 5, "DirectX.Configuration.Database")),
        Cap("cap-fonts", "Capabilities", "Supplemental language fonts", "Extra East Asian and other script fonts installed as Features on Demand. Text in those scripts may show as boxes.", 100, "Language.Fonts"),
        Careful(Cap("cap-onesync", "Capabilities", "Exchange ActiveSync engine (OneSync)", "Mail/contacts sync engine used by legacy Mail and some account types.", 15, "OneCoreUAP.OneSync")),
        Locked(Cap("cap-network-drivers", "Locked", "Ethernet and Wi-Fi driver packs", "Inbox network drivers.", 150, "Microsoft.Windows.Ethernet.Client", "Microsoft.Windows.Wifi.Client"), "Network drivers are needed to get online."),
        Locked(Cap("cap-sense", "Locked", "Defender for Endpoint client (Sense)", "Defender component.", 20, "Microsoft.Windows.Sense.Client"), "Defender is locked."),

        // ---- Optional features (payload removed with /Disable-Feature /Remove)
        Feat("feat-powershell-v2", "Optional features", "PowerShell 2.0 engine", "Deprecated engine kept for very old scripts. Current PowerShell stays.", 20, "MicrosoftWindowsPowerShellV2Root", "MicrosoftWindowsPowerShellV2"),
        Feat("feat-rdc", "Optional features", "Remote Differential Compression", "Delta-sync API used by some old file-replication tools.", 2, "MSRDC-Infrastructure"),
        Careful(Feat("feat-print-to-pdf", "Optional features", "Microsoft Print to PDF", "The virtual PDF printer.", 5, "Printing-PrintToPDFServices-Features")),
        Careful(Feat("feat-search-indexer", "Optional features", "Windows Search indexer", "Background indexing. Start and Explorer search still work but become slow and cannot search file contents.", 50, "SearchEngine-Client-Package")),
        Careful(Feat("feat-mstsc", "Optional features", "Remote Desktop Connection client", "mstsc.exe for connecting to other PCs.", 15, "Microsoft-RemoteDesktopConnection")),
        Feat("feat-wcf-port-sharing", "Optional features", "WCF TCP port sharing", "Server-side .NET Framework WCF feature.", 1, "WCF-TCP-PortSharing45"),
        Feat("feat-iis", "Optional features (payload of disabled features)", "Internet Information Services (IIS)", "Web server role payload. Disabled by default; this removes its files.", 60,
            "IIS-WebServerRole", "IIS-WebServer", "IIS-CommonHttpFeatures", "IIS-StaticContent", "IIS-DefaultDocument", "IIS-DirectoryBrowsing", "IIS-HttpErrors",
            "IIS-ApplicationDevelopment", "IIS-Security", "IIS-RequestFiltering", "IIS-HealthAndDiagnostics", "IIS-HttpLogging", "IIS-Performance",
            "IIS-HttpCompressionStatic", "IIS-WebServerManagementTools", "IIS-ManagementConsole", "IIS-HostableWebCore"),
        Feat("feat-msmq", "Optional features (payload of disabled features)", "Microsoft Message Queue (MSMQ)", "Enterprise messaging server payload.", 10, "MSMQ-Container", "MSMQ-Server"),
        Feat("feat-legacy-network-tools", "Optional features (payload of disabled features)", "Telnet, TFTP and Simple TCP/IP services", "Retired network clients and services.", 2, "TelnetClient", "TFTP", "SimpleTCP"),
        Careful(Feat("feat-wsl", "Optional features (payload of disabled features)", "Windows Subsystem for Linux (inbox component)", "The inbox WSL feature. The Store WSL package needs it.", 5, "Microsoft-Windows-Subsystem-Linux")),
        Careful(Feat("feat-vmp", "Optional features (payload of disabled features)", "Virtual Machine Platform", "Needed by WSL 2 and Android/emulator apps.", 30, "VirtualMachinePlatform")),
        Feat("feat-hypervisor-platform", "Optional features (payload of disabled features)", "Windows Hypervisor Platform", "API for third-party hypervisors (VirtualBox/QEMU acceleration).", 5, "HypervisorPlatform"),
        Feat("feat-containers", "Optional features (payload of disabled features)", "Windows Containers", "Docker-style Windows containers.", 20, "Containers"),
        Feat("feat-projfs", "Optional features (payload of disabled features)", "Projected File System", "Used by some source-control tools (VFS for Git).", 2, "Client-ProjFS"),
        Feat("feat-nfs", "Optional features (payload of disabled features)", "Services for NFS", "NFS client for Unix file shares.", 5, "ServicesForNFS-ClientOnly", "ClientForNFS-Infrastructure", "NFS-Administration"),
        Feat("feat-dcb", "Optional features (payload of disabled features)", "Data Center Bridging", "Server networking QoS feature.", 1, "DataCenterBridging"),
        Feat("feat-wif", "Optional features (payload of disabled features)", "Windows Identity Foundation 3.5", "Legacy claims-identity library.", 5, "Windows-Identity-Foundation"),
        Feat("feat-host-guardian", "Optional features (payload of disabled features)", "Host Guardian (shielded VMs)", "Guarded fabric client for shielded VMs.", 5, "HostGuardian"),
        Feat("feat-lpd-internet-printing", "Optional features", "LPD/LPR and Internet printing", "Unix-style and HTTP printing protocols.", 2, "Printing-Foundation-LPDPrintService", "Printing-Foundation-LPRPortMonitor", "Printing-Foundation-InternetPrinting-Client"),
        Feat("feat-tiff-ifilter", "Optional features", "TIFF IFilter", "OCR-indexes TIFF files for search.", 3, "TIFFIFilter"),
        Feat("feat-adlds", "Optional features (payload of disabled features)", "AD Lightweight Directory Services", "LDAP directory server payload.", 10, "DirectoryServices-ADAM-Client"),
        Locked(Feat("feat-defender-definitions", "Locked", "Defender default definitions", "Initial Defender signatures.", 120, "Windows-Defender-Default-Definitions"), "Defender is locked."),

        // ---- Services (set to Disabled at first boot; nothing is deleted)
        Careful(Svc("svc-sysmain", "Services", "SysMain (Superfetch)", "Prefetches apps into memory. Can help on hard drives; little effect on SSDs.", "SysMain")),
        Careful(Svc("svc-wsearch", "Services", "Windows Search service", "Runs the indexer. Search gets slower and cannot find file contents.", "WSearch")),
        Svc("svc-xbox", "Services", "Xbox Live background services", "Xbox sign-in, cloud saves and accessory services.", "XblAuthManager", "XblGameSave", "XboxNetApiSvc", "XboxGipSvc"),
        Careful(Svc("svc-diagnostics", "Services", "Diagnostic Policy services", "Problem detection used by the troubleshooters.", "DPS", "WdiServiceHost", "WdiSystemHost", "diagsvc")),
        Svc("svc-pca", "Services", "Program Compatibility Assistant", "Pop-ups about apps that may not have installed correctly.", "PcaSvc"),
        Svc("svc-link-tracking", "Services", "Distributed Link Tracking Client", "Repairs shortcuts to files moved across NTFS volumes on a network.", "TrkWks"),
        Svc("svc-parental", "Services", "Parental Controls", "Family Safety enforcement.", "WpcMonSvc"),
        Svc("svc-wallet", "Services", "Wallet service", "Payments wallet used by retired apps.", "WalletService"),
        Careful(Svc("svc-hotspot", "Services", "Mobile hotspot and Internet Connection Sharing", "Sharing this PC's connection.", "icssvc", "SharedAccess")),
        Svc("svc-alljoyn", "Services", "AllJoyn Router", "Retired IoT device protocol.", "AJRouter"),
        Svc("svc-nettcp", "Services", "Net.Tcp Port Sharing", "Server-side WCF service.", "NetTcpPortSharing"),
        Careful(Svc("svc-smartcard", "Services", "Smart card services", "Smart card readers and virtual smart cards stop working.", "SCardSvr", "ScDeviceEnum", "SCPolicySvc")),
        Careful(Svc("svc-iphelper", "Services", "IP Helper", "IPv6 transition tunnels; some VPNs need it.", "iphlpsvc")),
        Locked(Svc("svc-update", "Locked", "Windows Update and servicing services", "Windows Update, Update Orchestrator, Medic, BITS, Cryptographic Services and TrustedInstaller.",
            "wuauserv", "UsoSvc", "WaaSMedicSvc", "BITS", "CryptSvc", "TrustedInstaller"), "Windows Update and servicing are locked."),
        Locked(Svc("svc-defender", "Locked", "Defender and Security Center services", "Defender antivirus, network inspection, Sense and Security Center.",
            "WinDefend", "WdNisSvc", "Sense", "SecurityHealthService", "wscsvc"), "Defender is locked."),
        Locked(Svc("svc-edgeupdate", "Locked", "Edge Update services", "Also update the WebView2 runtime.", "edgeupdate", "edgeupdatem"), "WebView2 updates depend on them."),

        // ---- Scheduled tasks (disabled at first boot; not deleted)
        Task("task-maps", "Scheduled tasks", "Maps update and toast tasks", "Offline-maps update checks.", @"\Microsoft\Windows\Maps\MapsUpdateTask", @"\Microsoft\Windows\Maps\MapsToastTask"),
        Task("task-xbox-save", "Scheduled tasks", "Xbox game save task", "Cloud save sync for Xbox games.", @"\Microsoft\XblGameSave\XblGameSaveTask"),
        Task("task-cloud-experience", "Scheduled tasks", "Cloud Experience Host task", "Background account and setup-experience work.", @"\Microsoft\Windows\CloudExperienceHost\CreateObjectTask"),
        Task("task-disk-footprint", "Scheduled tasks", "Disk footprint diagnostics", "Storage usage diagnostics.", @"\Microsoft\Windows\DiskFootprint\Diagnostics"),
        Task("task-location", "Scheduled tasks", "Location notifications", "Location-usage notifications.", @"\Microsoft\Windows\Location\Notifications"),
        Task("task-retail-demo", "Scheduled tasks", "Retail demo cleanup", "Store demo-mode content.", @"\Microsoft\Windows\RetailDemo\CleanupOfflineContent"),
        Task("task-net-trace", "Scheduled tasks", "Network info gathering", "Collects network diagnostics.", @"\Microsoft\Windows\NetTrace\GatherNetworkInfo"),
        Task("task-power-diagnostics", "Scheduled tasks", "Power efficiency diagnostics", "Periodic power analysis.", @"\Microsoft\Windows\Power Efficiency Diagnostics\AnalyzeSystem"),
        Task("task-speech-models", "Scheduled tasks", "Speech model downloads", "Downloads speech recognition models.", @"\Microsoft\Windows\Speech\SpeechModelDownloadTask"),
        Task("task-device-info", "Scheduled tasks", "Device information collection", "Collects device information for Microsoft services.", @"\Microsoft\Windows\Device Information\Device", @"\Microsoft\Windows\Device Information\Device User"),
        Locked(Task("task-defrag", "Locked", "Optimize drives", "SSD TRIM and drive optimization.", @"\Microsoft\Windows\Defrag\ScheduledDefrag"), "Keeps SSD TRIM and storage health."),

        // ---- Other payloads (shown so the list is complete; all locked)
        Locked(new("payload-winre", ComponentKind.Payload, "Locked", "Windows Recovery Environment (Winre.wim)", "Reset this PC, Startup Repair and Safe OS updates.", [@"Windows\System32\Recovery\Winre.wim"], 600), "Recovery and Safe OS updates need it."),
        Locked(new("payload-servicing", ComponentKind.Payload, "Locked", "Servicing stack and component store (WinSxS)", "Installs updates and optional features. ResetBase cleanup already removes superseded versions.", [@"Windows\WinSxS"], 0), "Servicing is locked."),
        Locked(new("payload-defender", ComponentKind.Payload, "Locked", "Microsoft Defender platform", "Antivirus engine and platform files.", [@"Program Files\Windows Defender"], 250), "Defender is locked."),
        Locked(new("payload-webview2", ComponentKind.Payload, "Locked", "WebView2 runtime", "Used by Widgets, Teams, Office, installers and many apps.", [@"Program Files (x86)\Microsoft\EdgeWebView"], 500), "WebView2 is locked."),
        Locked(new("payload-boot-drivers", ComponentKind.Payload, "Locked", "Storage, USB, display and input drivers", "Needed to boot and to see disks and screens.", [@"Windows\System32\DriverStore"], 0), "Boot-critical."),
    ];

    /// <summary>Marks an item as needed by a common Windows feature, with a plain note on what needs it.</summary>
    private static ComponentItem Needed(ComponentItem item, string note) => item with { Necessity = ComponentNecessity.Necessary, NecessityNote = note };
    private static ComponentItem Requires(ComponentItem item, params string[] ids) => item with { DependsOn = ids };

    private static readonly Dictionary<string, string> StackGroups = new(StringComparer.Ordinal)
    {
        ["Printing and scanning"] = "cap-fax-scan|feat-print-to-pdf|feat-lpd-internet-printing|cap-print-management|feat-tiff-ifilter",
        ["Windows Search"] = "feat-search-indexer|svc-wsearch",
        ["Linux and virtualization"] = "feat-vmp|feat-wsl|feat-hypervisor-platform|feat-containers|feat-host-guardian",
        ["Media codecs"] = "app-hevc|app-heif|app-vp9|app-av1|app-webp|app-raw|app-mpeg2|app-avc-encoder",
        ["Xbox gaming"] = "svc-xbox|task-xbox-save",
        ["Widgets"] = "app-widgets-runtime",
        [".NET and PowerShell extras"] = "feat-wcf-port-sharing|svc-nettcp|cap-powershell-ise|feat-powershell-v2",
        ["Maps and location"] = "task-maps|task-location",
        ["Web server (IIS)"] = "feat-iis",
        ["Microsoft Defender"] = "payload-defender|app-defender-ui|cap-sense|feat-defender-definitions|svc-defender",
        ["Servicing and updates"] = "payload-servicing|svc-update",
        ["WebView2"] = "payload-webview2|svc-edgeupdate",
    };

    public static IReadOnlyList<ComponentItem> All { get; } = Classify(Defined);

    private static IReadOnlyList<ComponentItem> Classify(IReadOnlyList<ComponentItem> items)
    {
        var needs = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["app-hevc"] = "Playing H.265/HEVC videos (phone and camera video, some films).",
            ["app-heif"] = "Opening HEIC/HEIF photos from iPhones and many Android phones.",
            ["app-vp9"] = "VP9 video on the web and in some apps.",
            ["app-av1"] = "AV1 video from streaming sites and newer cameras.",
            ["app-webp"] = "WebP images in Photos and Explorer thumbnails.",
            ["app-raw"] = "Thumbnails and previews of camera RAW photos.",
            ["app-mpeg2"] = "DVD and broadcast MPEG-2 video.",
            ["app-avc-encoder"] = "H.264 video encoding in some capture and editing apps.",
            ["cap-hello-face"] = "Signing in with Windows Hello face recognition.",
            ["cap-openssh-client"] = "The ssh and scp commands (remote shells, Git over SSH).",
            ["cap-vbscript"] = "Old .vbs scripts, some installers and logon scripts.",
            ["cap-fonts"] = "Showing East Asian and other scripts that use the supplemental fonts.",
            ["cap-onesync"] = "Mail and contacts sync for Exchange ActiveSync accounts.",
            ["feat-print-to-pdf"] = "Saving documents as PDF with Microsoft Print to PDF.",
            ["feat-search-indexer"] = "Fast Start and Explorer search, including file contents.",
            ["svc-wsearch"] = "Fast Start and Explorer search; runs the search indexer.",
            ["feat-mstsc"] = "Connecting to other PCs with Remote Desktop.",
            ["feat-wsl"] = "Running Linux with Windows Subsystem for Linux.",
            ["feat-vmp"] = "WSL 2 and Android or emulator apps.",
            ["feat-hypervisor-platform"] = "Hardware acceleration in VirtualBox, VMware or QEMU.",
            ["svc-sysmain"] = "App prefetching; noticeable mainly on hard drives.",
            ["svc-xbox"] = "Xbox and Game Pass sign-in, cloud saves and Xbox accessories.",
            ["svc-diagnostics"] = "Windows troubleshooters and problem detection.",
            ["svc-hotspot"] = "Mobile hotspot and sharing this PC's internet connection.",
            ["svc-smartcard"] = "Smart card readers and virtual smart cards.",
            ["svc-iphelper"] = "IPv6 transition tunnels and some VPN clients.",
            ["task-xbox-save"] = "Cloud save sync for Xbox and Game Pass games.",
            ["app-start-experiences"] = "Start menu companion and recommendation panels.",
        };
        var depends = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            // WSL 2 runs on the Virtual Machine Platform.
            ["feat-wsl"] = ["feat-vmp"],
            // The Windows Search service runs the search indexer.
            ["svc-wsearch"] = ["feat-search-indexer"],
            // The Xbox cloud-save task runs through the Xbox Live game save service.
            ["task-xbox-save"] = ["svc-xbox"],
            // Net.Tcp Port Sharing is installed by the WCF TCP port sharing feature.
            ["svc-nettcp"] = ["feat-wcf-port-sharing"],
        };
        var groupOf = StackGroups.SelectMany(g => g.Value.Split('|').Select(id => (id, g.Key)))
            .ToDictionary(x => x.id, x => x.Key, StringComparer.Ordinal);
        return items.Select(item =>
        {
            var result = item;
            if (item.Locked) result = result with { Necessity = ComponentNecessity.Essential };
            else if (needs.TryGetValue(item.Id, out var note)) result = result with { Necessity = ComponentNecessity.Necessary, NecessityNote = note };
            if (depends.TryGetValue(item.Id, out var deps)) result = result with { DependsOn = deps };
            if (groupOf.TryGetValue(item.Id, out var group)) result = result with { StackGroup = group };
            return result;
        }).ToArray();
    }

    /// <summary>Order of stack groups: the base item first, then the items that need it.</summary>
    public static IReadOnlyList<ComponentItem> StackOrder(string group)
    {
        var members = All.Where(item => item.StackGroup == group).ToArray();
        var ids = StackGroups.TryGetValue(group, out var order) ? order.Split('|') : [];
        return members.OrderBy(item => Array.IndexOf(ids, item.Id)).ToArray();
    }

    /// <summary>Removable components that (directly or indirectly) need <paramref name="id"/>.</summary>
    public static IReadOnlyList<ComponentItem> Dependents(string id)
    {
        var found = new List<ComponentItem>();
        var queue = new Queue<string>([id]);
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var item in All.Where(i => !i.Locked && i.DependsOn.Contains(current, StringComparer.Ordinal) && !found.Contains(i)))
            {
                found.Add(item);
                queue.Enqueue(item.Id);
            }
        }
        return found;
    }

    /// <summary>Dependency problems: missing ids, self or circular links, a locked item needing a removable one, removable items needing locked ones.</summary>
    public static IReadOnlyList<string> DependencyProblems()
    {
        var problems = new List<string>();
        foreach (var item in All)
            foreach (var dep in item.DependsOn)
            {
                var parent = Find(dep);
                if (parent is null) { problems.Add($"{item.Id} depends on missing {dep}"); continue; }
                if (dep == item.Id) problems.Add($"{item.Id} depends on itself");
                if (item.Locked && !parent.Locked) problems.Add($"locked {item.Id} depends on removable {dep}");
                if (!item.Locked && parent.Locked) problems.Add($"{item.Id} depends on locked {dep}");
                if (item.StackGroup.Length > 0 && parent.StackGroup != item.StackGroup) problems.Add($"{item.Id} and {dep} are in different stacks");
            }
        foreach (var item in All)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var stack = new Stack<string>(item.DependsOn);
            while (stack.Count > 0)
            {
                var id = stack.Pop();
                if (id == item.Id) { problems.Add($"circular dependency through {item.Id}"); break; }
                if (!seen.Add(id)) continue;
                foreach (var dep in Find(id)?.DependsOn ?? []) stack.Push(dep);
            }
        }
        foreach (var (group, ids) in StackGroups)
            foreach (var id in ids.Split('|'))
                if (Find(id) is null) problems.Add($"stack {group} lists missing {id}");
        return problems.Distinct(StringComparer.Ordinal).ToArray();
    }

    public static ComponentItem? Find(string id) => All.FirstOrDefault(item => item.Id == id);

    public static IReadOnlyList<ComponentItem> Selected(IEnumerable<string> ids, ComponentKind? kind = null)
    {
        var set = ids.ToHashSet(StringComparer.Ordinal);
        return All.Where(item => set.Contains(item.Id) && !item.Locked && (kind is null || item.Kind == kind)).ToArray();
    }

    public static bool MatchesApp(ComponentItem item, ProvisionedApp app) => item.Kind == ComponentKind.App &&
        item.Targets.Any(target => app.DisplayName.Equals(target, StringComparison.OrdinalIgnoreCase) ||
                                   app.PackageName.StartsWith(target + "_", StringComparison.OrdinalIgnoreCase));

    public static bool MatchesCapability(ComponentItem item, string identity) => item.Kind == ComponentKind.Capability &&
        item.Targets.Any(p => identity.StartsWith(p + ".", StringComparison.OrdinalIgnoreCase) || identity.StartsWith(p + "~", StringComparison.OrdinalIgnoreCase));

    /// <summary>Normalised targets, in the same form as <see cref="OptionTargets.For"/>, for the duplicate test.</summary>
    public static IReadOnlyList<string> TargetsOf(ComponentItem item) => item.Targets.Select(t => item.Kind switch
    {
        ComponentKind.App => "appx:",
        ComponentKind.Capability => "capability:",
        ComponentKind.Feature => "feature:",
        ComponentKind.Service => "service:",
        ComponentKind.Task => "task:",
        _ => "file:"
    } + t.ToLowerInvariant()).ToArray();

    public static string SizeLabel(ComponentKind kind, double mb) => kind is ComponentKind.Service or ComponentKind.Task ?
        "disables only, ~0 MB" : FormatMB(mb);

    public static string FormatMB(double mb) => mb >= 1000 ?
        "~" + (mb / 1000).ToString("0.#", CultureInfo.InvariantCulture) + " GB" :
        "~" + mb.ToString("0", CultureInfo.InvariantCulture) + " MB";

    /// <summary>The selected removable component ids plus every removable component that needs one of them.</summary>
    public static string[] WithDependents(IEnumerable<string> ids)
    {
        var set = Selected(ids).Select(item => item.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var id in set.ToArray())
            foreach (var dependent in Dependents(id)) set.Add(dependent.Id);
        return All.Where(item => set.Contains(item.Id)).Select(item => item.Id).ToArray();
    }

    public static double TotalMB(IEnumerable<string> ids) => Selected(ids).Sum(item => item.SizeMB);

    // ---- Sizes for the option steps (rounded installed-size estimates; registry-only choices are ~0 MB).
    private static readonly Dictionary<string, double> OptionMB = new(StringComparer.Ordinal)
    {
        ["copilot-app"] = 10, ["outlook"] = 80, ["teams"] = 90, ["xbox"] = 150, ["news-weather"] = 60, ["office-promos"] = 25,
        ["clipchamp"] = 70, ["solitaire"] = 120, ["phone"] = 120, ["widgets"] = 70, ["feedback"] = 40, ["devhome"] = 50,
        ["social"] = 60, ["maps"] = 40, ["media"] = 60, ["utilities"] = 40, ["quickassist"] = 10, ["paint"] = 120,
        ["camera"] = 30, ["terminal"] = 30, ["oem"] = 20, ["edge-files"] = 600, ["onedrive-files"] = 120,
        ["language-extras"] = 300, ["legacy-capabilities"] = 120, ["xps"] = 10, ["workfolders"] = 5, ["legacy"] = 50,
        ["recall-feature"] = 50, ["cleanup"] = 1000, ["remove-wow64"] = 1000, ["remove-desktop-netfx"] = 400,
        ["remove-ime-files"] = 200, ["remove-print-drivers"] = 100, ["remove-extra-media"] = 150, ["gs-store"] = 60,
        ["gs-inbox-tools"] = 130, ["gs-web-media"] = 5, ["t11-gaming-identity"] = 5, ["t11-hyperv"] = 150, ["t11-sandbox"] = 50,
        ["t11-media-features"] = 60, ["t11-smb1-and-legacy"] = 15,
    };

    /// <summary>Approximate disk saving of an option, in MB (0 for registry and first-boot settings).</summary>
    public static double OptionSizeMB(string id) => OptionMB.TryGetValue(id, out var mb) ? mb : 0;

    public static string OptionSizeLabel(CleanupOption option)
    {
        if (option.Id == "cleanup") return "~0.5-1.5 GB (ResetBase)";
        if (option.Id == "gs-toolbox" || option.Id == SetupMenu.OptionId) return "adds ~0.1 MB";
        if (option.Id == "gs-low-ram") return "RAM tweak, ~0 MB";
        if (OptionMB.TryGetValue(option.Id, out var mb)) return FormatMB(mb);
        return option.Kind == OptionKind.PostInstall ? "first-boot setting, ~0 MB" : RegistryOnlyLabel;
    }

    // ---- docs/components.md and docs/components.csv
    public static string Markdown()
    {
        var text = new StringBuilder();
        text.Append("# DoomedOS component catalog\n\n");
        text.Append("Generated from ComponentCatalog and CleanupCatalog (a test keeps this file in sync). Sizes are rounded estimates of the installed footprint, marked ~; ");
        text.Append("they are not measurements of a particular image. A compressed ISO shrinks by roughly a third to a half of the installed size. Services and tasks are only disabled, so they free no disk space.\n\n");
        text.Append("Necessity: **Locked · Essential** = core parts kept by DoomedOS; **Necessary** = removable, but a common Windows feature or app needs it (see the note); **Optional** = safe to remove for most people. ");
        text.Append("Requires lists components this one needs: removing the listed component also removes it. Stack groups related features together in the app.\n\n");
        text.Append("Locked items are never removed: Defender, WebView2, the servicing stack and anything that breaks updates, recovery or boot.\n\n");
        text.Append("Options: " + CleanupCatalog.Options.Count + ". Extra components: " + All.Count(i => !i.Locked) + " removable, " + All.Count(i => i.Locked) + " locked.\n\n");
        text.Append("## Options (Choose, Ghost Spectre and Tiny11 Core steps)\n\n| Step | Id | Title | Kind | Size |\n|---|---|---|---|---|\n");
        foreach (var option in CleanupCatalog.Options.OrderBy(o => OptionPresentation.StepOf(o)).ThenBy(o => o.Id, StringComparer.Ordinal))
            text.Append("| " + OptionPresentation.StepOf(option) + " | " + option.Id + " | " + Cell(option.Title) + " | " + option.Kind + " | " + OptionSizeLabel(option) + " |\n");
        text.Append("\n## Extra components (Remove components step)\n\n| Group | Id | Title | Kind | Size | Size basis | Targets | Status | Necessity | Needed by / note | Requires | Stack |\n|---|---|---|---|---|---|---|---|---|---|---|---|\n");
        foreach (var item in All.OrderBy(i => i.Locked).ThenBy(i => i.Group, StringComparer.Ordinal).ThenBy(i => i.Id, StringComparer.Ordinal))
            text.Append("| " + Cell(item.Group) + " | " + item.Id + " | " + Cell(item.Title) + " | " + item.Kind + " | " + item.SizeLabel + " | " + item.SizeBasis + " | " +
                        Cell(string.Join(", ", item.Targets)) + " | " +
                        (item.Locked ? "Locked: " + Cell(item.LockReason) : item.Caution ? "Removable (caution)" : "Removable") + " | " +
                        item.NecessityLabel + " | " + Cell(item.NecessityNote) + " | " + Cell(string.Join(", ", item.DependsOn)) + " | " + Cell(item.StackGroup) + " |\n");
        return text.ToString();
    }

    public static string Csv()
    {
        var text = new StringBuilder("source,id,title,kind,group,size_mb_approx,size_label,size_basis,locked,targets,necessity,necessity_note,requires,stack\n");
        foreach (var option in CleanupCatalog.Options)
            text.Append(string.Join(",", "option", option.Id, Quote(option.Title), option.Kind, OptionPresentation.StepOf(option),
                OptionSizeMB(option.Id).ToString(CultureInfo.InvariantCulture), Quote(OptionSizeLabel(option)), "estimate", "false",
                Quote(string.Join(";", OptionTargets.For(option.Id))), "", "", "", "")).Append('\n');
        foreach (var item in All)
            text.Append(string.Join(",", "component", item.Id, Quote(item.Title), item.Kind, Quote(item.Group),
                item.SizeMB.ToString(CultureInfo.InvariantCulture), Quote(item.SizeLabel), Quote(item.SizeBasis), item.Locked ? "true" : "false",
                Quote(string.Join(";", item.Targets)), item.NecessityLabel, Quote(item.NecessityNote),
                Quote(string.Join(";", item.DependsOn)), Quote(item.StackGroup))).Append('\n');
        return text.ToString();
    }

    private static string Cell(string value) => value.Replace("|", "\\|", StringComparison.Ordinal);
    private static string Quote(string value) => "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
}
