# DoomedOS component catalog

Generated from ComponentCatalog and CleanupCatalog (a test keeps this file in sync). Sizes are rounded estimates of the installed footprint, marked ~; they are not measurements of a particular image. A compressed ISO shrinks by roughly a third to a half of the installed size. Services and tasks are only disabled, so they free no disk space.

Locked items are never removed: Defender, WebView2, the servicing stack and anything that breaks updates, recovery or boot.

Options: 74. Extra components: 65 removable, 15 locked.

## Options (Choose, Ghost Spectre and Tiny11 Core steps)

| Step | Id | Title | Kind | Size |
|---|---|---|---|---|
| Components | ads | Ads, recommendations and sponsored apps | Policy | registry only, ~0 MB |
| Components | camera | Camera | App | ~30 MB |
| Components | cleanup | Component store cleanup (ResetBase) | Policy | ~0.5-1.5 GB (ResetBase) |
| Components | clipchamp | Clipchamp | App | ~70 MB |
| Components | copilot-app | Copilot (app, taskbar button and policy) | App | ~10 MB |
| Components | devhome | Dev Home and Power Automate | App | ~50 MB |
| Components | edge | Edge first-run, sidebar and promos (policy only) | Policy | registry only, ~0 MB |
| Components | edge-files | Remove Edge (keep WebView2) | File | ~600 MB |
| Components | feedback | Feedback, tips and help | App | ~40 MB |
| Components | legacy | Legacy Internet Explorer | Feature | ~50 MB |
| Components | maps | Maps and Mixed Reality | App | ~40 MB |
| Components | media | Media Player and Movies | App | ~60 MB |
| Components | news-weather | News, weather and Bing apps | App | ~60 MB |
| Components | oem | OEM promotional apps | App | ~20 MB |
| Components | office-promos | Microsoft 365 promotions | App | ~25 MB |
| Components | onedrive | OneDrive sync (policy only) | Policy | registry only, ~0 MB |
| Components | onedrive-files | OneDrive installer files | File | ~120 MB |
| Components | oobe | Setup privacy and finish-setting-up nags | Policy | registry only, ~0 MB |
| Components | outlook | New Outlook and Mail | App | ~80 MB |
| Components | paint | Paint, 3D Viewer and OneNote | App | ~120 MB |
| Components | phone | Phone Link and cross-device host | App | ~120 MB |
| Components | privacy | Optional diagnostics and personalization | Policy | registry only, ~0 MB |
| Components | quickassist | Quick Assist | App | ~10 MB |
| Components | recall-feature | Recall (feature and policy) | Feature | ~50 MB |
| Components | search | Web search, Bing and Start suggestions | Policy | registry only, ~0 MB |
| Components | sec-defender-signatures | Update Defender signatures at first boot | PostInstall | first-boot setting, ~0 MB |
| Components | social | People, To Do, Family and Skype | App | ~60 MB |
| Components | solitaire | Solitaire | App | ~120 MB |
| Components | teams | Teams | App | ~90 MB |
| Components | terminal | Windows Terminal | App | ~30 MB |
| Components | utilities | Clock, Recorder and Sticky Notes | App | ~40 MB |
| Components | widgets | Widgets (board app and policy) | App | ~70 MB |
| Components | workfolders | Work Folders | Feature | ~5 MB |
| Components | xbox | Xbox and gaming overlays | App | ~150 MB |
| Components | xps | XPS printing | Feature | ~10 MB |
| GhostSpectre | gs-biometrics-off | Biometrics (Windows Hello face/fingerprint) off (warning) | Policy | registry only, ~0 MB |
| GhostSpectre | gs-consumer-reinstall | Block silent reinstall of Outlook, Dev Home and Chat | Policy | registry only, ~0 MB |
| GhostSpectre | gs-context-menu | Classic right-click menu | Policy | registry only, ~0 MB |
| GhostSpectre | gs-defer-feature-updates | Defer feature updates for 365 days | Policy | registry only, ~0 MB |
| GhostSpectre | gs-error-reporting | Windows Error Reporting uploads | Policy | registry only, ~0 MB |
| GhostSpectre | gs-explorer | File Explorer: extensions, This PC, no recent items | Policy | registry only, ~0 MB |
| GhostSpectre | gs-fast-startup-off | Fast Startup off | Policy | registry only, ~0 MB |
| GhostSpectre | gs-gamedvr | Game DVR background recording | Policy | registry only, ~0 MB |
| GhostSpectre | gs-hibernation-off | Hibernation off | PostInstall | first-boot setting, ~0 MB |
| GhostSpectre | gs-inbox-tools | Calculator, Notepad, Photos and Snipping Tool | App | ~130 MB |
| GhostSpectre | gs-memory-integrity-off | Memory Integrity (HVCI) off (warning) | Policy | registry only, ~0 MB |
| GhostSpectre | gs-mrt-off | Malicious Software Removal Tool via Windows Update off (warning) | Policy | registry only, ~0 MB |
| GhostSpectre | gs-print-spooler-off | Disable Print Spooler | PostInstall | first-boot setting, ~0 MB |
| GhostSpectre | gs-services-trim | Disable rarely used services | PostInstall | first-boot setting, ~0 MB |
| GhostSpectre | gs-setup-menu | Setup boot menu (Ghost Spectre-style) | PostInstall | adds ~0.1 MB |
| GhostSpectre | gs-startup-delay | Remove startup app delay | Policy | registry only, ~0 MB |
| GhostSpectre | gs-store | Microsoft Store | App | ~60 MB |
| GhostSpectre | gs-taskbar | Clean taskbar | Policy | registry only, ~0 MB |
| GhostSpectre | gs-toolbox | DoomedOS Toolbox (Ghost Toolbox replacement) | PostInstall | adds ~0.1 MB |
| GhostSpectre | gs-uac-never | UAC: never prompt administrators (warning) | Policy | registry only, ~0 MB |
| GhostSpectre | gs-visual-performance | Visual effects: best performance | Policy | registry only, ~0 MB |
| GhostSpectre | gs-web-media | Web Media Extensions | App | ~5 MB |
| GhostSpectre | gs-wu-drivers-off | No driver updates through Windows Update | Policy | registry only, ~0 MB |
| Tiny11Core | device-encryption | Disable automatic device encryption | Policy | registry only, ~0 MB |
| Tiny11Core | hardware-bypass | Bypass setup hardware requirements | Policy | registry only, ~0 MB |
| Tiny11Core | language-extras | Speech, OCR and handwriting payloads | Capability | ~300 MB |
| Tiny11Core | legacy-capabilities | WordPad, Steps Recorder, Math Recognizer, extra wallpapers | Capability | ~120 MB |
| Tiny11Core | remove-desktop-netfx | Desktop .NET Framework | File | ~400 MB |
| Tiny11Core | remove-extra-media | Wallpapers, sounds and help | File | ~150 MB |
| Tiny11Core | remove-ime-files | IME input methods | File | ~200 MB |
| Tiny11Core | remove-print-drivers | Printer and scanner driver payloads | File | ~100 MB |
| Tiny11Core | remove-wow64 | 32-bit application support | File | ~1 GB |
| Tiny11Core | reserved-storage | Disable reserved storage | Policy | registry only, ~0 MB |
| Tiny11Core | t11-gaming-identity | Edge Game Assist | App | ~5 MB |
| Tiny11Core | t11-hyperv | Hyper-V | Feature | ~150 MB |
| Tiny11Core | t11-media-features | Legacy Windows Media Player | Feature | ~60 MB |
| Tiny11Core | t11-sandbox | Windows Sandbox | Feature | ~50 MB |
| Tiny11Core | t11-smb1-and-legacy | SMB 1.0 and legacy components | Feature | ~15 MB |
| Tiny11Core | t11-telemetry | Telemetry services, tasks and feedback prompts | Policy | registry only, ~0 MB |

## Extra components (Remove components step)

| Group | Id | Title | Kind | Size | Size basis | Targets | Status |
|---|---|---|---|---|---|---|---|
| Capabilities | cap-dx-database | DirectX configuration database | Capability | ~5 MB | estimate: typical installed size, rounded | DirectX.Configuration.Database | Removable (caution) |
| Capabilities | cap-fax-scan | Windows Fax and Scan | Capability | ~40 MB | estimate: typical installed size, rounded | Print.Fax.Scan | Removable |
| Capabilities | cap-fonts | Supplemental language fonts | Capability | ~100 MB | estimate: typical installed size, rounded | Language.Fonts | Removable |
| Capabilities | cap-hello-face | Windows Hello Face | Capability | ~70 MB | estimate: typical installed size, rounded | Hello.Face | Removable (caution) |
| Capabilities | cap-onesync | Exchange ActiveSync engine (OneSync) | Capability | ~15 MB | estimate: typical installed size, rounded | OneCoreUAP.OneSync | Removable (caution) |
| Capabilities | cap-openssh-client | OpenSSH client | Capability | ~10 MB | estimate: typical installed size, rounded | OpenSSH.Client | Removable (caution) |
| Capabilities | cap-powershell-ise | PowerShell ISE | Capability | ~10 MB | estimate: typical installed size, rounded | Microsoft.Windows.PowerShell.ISE | Removable |
| Capabilities | cap-print-management | Print Management console | Capability | ~5 MB | estimate: typical installed size, rounded | Print.Management.Console | Removable |
| Capabilities | cap-vbscript | VBScript | Capability | ~5 MB | estimate: typical installed size, rounded | VBSCRIPT | Removable (caution) |
| Capabilities | cap-wmic | WMIC command-line tool | Capability | ~10 MB | estimate: typical installed size, rounded | WMIC | Removable |
| Media codecs | app-av1 | AV1 Video Extension | App | ~5 MB | estimate: typical installed size, rounded | Microsoft.AV1VideoExtension | Removable |
| Media codecs | app-avc-encoder | AVC Encoder Video Extension | App | ~3 MB | estimate: typical installed size, rounded | Microsoft.AVCEncoderVideoExtension | Removable |
| Media codecs | app-heif | HEIF Image Extension | App | ~5 MB | estimate: typical installed size, rounded | Microsoft.HEIFImageExtension | Removable |
| Media codecs | app-hevc | HEVC Video Extension | App | ~3 MB | estimate: typical installed size, rounded | Microsoft.HEVCVideoExtension | Removable |
| Media codecs | app-mpeg2 | MPEG-2 Video Extension | App | ~3 MB | estimate: typical installed size, rounded | Microsoft.MPEG2VideoExtension | Removable |
| Media codecs | app-raw | Raw Image Extension | App | ~15 MB | estimate: typical installed size, rounded | Microsoft.RawImageExtension | Removable |
| Media codecs | app-vp9 | VP9 Video Extensions | App | ~5 MB | estimate: typical installed size, rounded | Microsoft.VP9VideoExtensions | Removable |
| Media codecs | app-webp | WebP Image Extension | App | ~3 MB | estimate: typical installed size, rounded | Microsoft.WebpImageExtension | Removable |
| Optional features | feat-lpd-internet-printing | LPD/LPR and Internet printing | Feature | ~2 MB | estimate: typical installed size, rounded | Printing-Foundation-LPDPrintService, Printing-Foundation-LPRPortMonitor, Printing-Foundation-InternetPrinting-Client | Removable |
| Optional features | feat-mstsc | Remote Desktop Connection client | Feature | ~15 MB | estimate: typical installed size, rounded | Microsoft-RemoteDesktopConnection | Removable (caution) |
| Optional features | feat-powershell-v2 | PowerShell 2.0 engine | Feature | ~20 MB | estimate: typical installed size, rounded | MicrosoftWindowsPowerShellV2Root, MicrosoftWindowsPowerShellV2 | Removable |
| Optional features | feat-print-to-pdf | Microsoft Print to PDF | Feature | ~5 MB | estimate: typical installed size, rounded | Printing-PrintToPDFServices-Features | Removable (caution) |
| Optional features | feat-rdc | Remote Differential Compression | Feature | ~2 MB | estimate: typical installed size, rounded | MSRDC-Infrastructure | Removable |
| Optional features | feat-search-indexer | Windows Search indexer | Feature | ~50 MB | estimate: typical installed size, rounded | SearchEngine-Client-Package | Removable (caution) |
| Optional features | feat-tiff-ifilter | TIFF IFilter | Feature | ~3 MB | estimate: typical installed size, rounded | TIFFIFilter | Removable |
| Optional features | feat-wcf-port-sharing | WCF TCP port sharing | Feature | ~1 MB | estimate: typical installed size, rounded | WCF-TCP-PortSharing45 | Removable |
| Optional features (payload of disabled features) | feat-adlds | AD Lightweight Directory Services | Feature | ~10 MB | estimate: typical installed size, rounded | DirectoryServices-ADAM-Client | Removable |
| Optional features (payload of disabled features) | feat-containers | Windows Containers | Feature | ~20 MB | estimate: typical installed size, rounded | Containers | Removable |
| Optional features (payload of disabled features) | feat-dcb | Data Center Bridging | Feature | ~1 MB | estimate: typical installed size, rounded | DataCenterBridging | Removable |
| Optional features (payload of disabled features) | feat-host-guardian | Host Guardian (shielded VMs) | Feature | ~5 MB | estimate: typical installed size, rounded | HostGuardian | Removable |
| Optional features (payload of disabled features) | feat-hypervisor-platform | Windows Hypervisor Platform | Feature | ~5 MB | estimate: typical installed size, rounded | HypervisorPlatform | Removable |
| Optional features (payload of disabled features) | feat-iis | Internet Information Services (IIS) | Feature | ~60 MB | estimate: typical installed size, rounded | IIS-WebServerRole, IIS-WebServer, IIS-CommonHttpFeatures, IIS-StaticContent, IIS-DefaultDocument, IIS-DirectoryBrowsing, IIS-HttpErrors, IIS-ApplicationDevelopment, IIS-Security, IIS-RequestFiltering, IIS-HealthAndDiagnostics, IIS-HttpLogging, IIS-Performance, IIS-HttpCompressionStatic, IIS-WebServerManagementTools, IIS-ManagementConsole, IIS-HostableWebCore | Removable |
| Optional features (payload of disabled features) | feat-legacy-network-tools | Telnet, TFTP and Simple TCP/IP services | Feature | ~2 MB | estimate: typical installed size, rounded | TelnetClient, TFTP, SimpleTCP | Removable |
| Optional features (payload of disabled features) | feat-msmq | Microsoft Message Queue (MSMQ) | Feature | ~10 MB | estimate: typical installed size, rounded | MSMQ-Container, MSMQ-Server | Removable |
| Optional features (payload of disabled features) | feat-nfs | Services for NFS | Feature | ~5 MB | estimate: typical installed size, rounded | ServicesForNFS-ClientOnly, ClientForNFS-Infrastructure, NFS-Administration | Removable |
| Optional features (payload of disabled features) | feat-projfs | Projected File System | Feature | ~2 MB | estimate: typical installed size, rounded | Client-ProjFS | Removable |
| Optional features (payload of disabled features) | feat-vmp | Virtual Machine Platform | Feature | ~30 MB | estimate: typical installed size, rounded | VirtualMachinePlatform | Removable (caution) |
| Optional features (payload of disabled features) | feat-wif | Windows Identity Foundation 3.5 | Feature | ~5 MB | estimate: typical installed size, rounded | Windows-Identity-Foundation | Removable |
| Optional features (payload of disabled features) | feat-wsl | Windows Subsystem for Linux (inbox component) | Feature | ~5 MB | estimate: typical installed size, rounded | Microsoft-Windows-Subsystem-Linux | Removable (caution) |
| Scheduled tasks | task-cloud-experience | Cloud Experience Host task | Task | disables only, ~0 MB | disabled only, nothing deleted | \Microsoft\Windows\CloudExperienceHost\CreateObjectTask | Removable |
| Scheduled tasks | task-device-info | Device information collection | Task | disables only, ~0 MB | disabled only, nothing deleted | \Microsoft\Windows\Device Information\Device, \Microsoft\Windows\Device Information\Device User | Removable |
| Scheduled tasks | task-disk-footprint | Disk footprint diagnostics | Task | disables only, ~0 MB | disabled only, nothing deleted | \Microsoft\Windows\DiskFootprint\Diagnostics | Removable |
| Scheduled tasks | task-location | Location notifications | Task | disables only, ~0 MB | disabled only, nothing deleted | \Microsoft\Windows\Location\Notifications | Removable |
| Scheduled tasks | task-maps | Maps update and toast tasks | Task | disables only, ~0 MB | disabled only, nothing deleted | \Microsoft\Windows\Maps\MapsUpdateTask, \Microsoft\Windows\Maps\MapsToastTask | Removable |
| Scheduled tasks | task-net-trace | Network info gathering | Task | disables only, ~0 MB | disabled only, nothing deleted | \Microsoft\Windows\NetTrace\GatherNetworkInfo | Removable |
| Scheduled tasks | task-power-diagnostics | Power efficiency diagnostics | Task | disables only, ~0 MB | disabled only, nothing deleted | \Microsoft\Windows\Power Efficiency Diagnostics\AnalyzeSystem | Removable |
| Scheduled tasks | task-retail-demo | Retail demo cleanup | Task | disables only, ~0 MB | disabled only, nothing deleted | \Microsoft\Windows\RetailDemo\CleanupOfflineContent | Removable |
| Scheduled tasks | task-speech-models | Speech model downloads | Task | disables only, ~0 MB | disabled only, nothing deleted | \Microsoft\Windows\Speech\SpeechModelDownloadTask | Removable |
| Scheduled tasks | task-xbox-save | Xbox game save task | Task | disables only, ~0 MB | disabled only, nothing deleted | \Microsoft\XblGameSave\XblGameSaveTask | Removable |
| Services | svc-alljoyn | AllJoyn Router | Service | disables only, ~0 MB | disabled only, nothing deleted | AJRouter | Removable |
| Services | svc-diagnostics | Diagnostic Policy services | Service | disables only, ~0 MB | disabled only, nothing deleted | DPS, WdiServiceHost, WdiSystemHost, diagsvc | Removable (caution) |
| Services | svc-hotspot | Mobile hotspot and Internet Connection Sharing | Service | disables only, ~0 MB | disabled only, nothing deleted | icssvc, SharedAccess | Removable (caution) |
| Services | svc-iphelper | IP Helper | Service | disables only, ~0 MB | disabled only, nothing deleted | iphlpsvc | Removable (caution) |
| Services | svc-link-tracking | Distributed Link Tracking Client | Service | disables only, ~0 MB | disabled only, nothing deleted | TrkWks | Removable |
| Services | svc-nettcp | Net.Tcp Port Sharing | Service | disables only, ~0 MB | disabled only, nothing deleted | NetTcpPortSharing | Removable |
| Services | svc-parental | Parental Controls | Service | disables only, ~0 MB | disabled only, nothing deleted | WpcMonSvc | Removable |
| Services | svc-pca | Program Compatibility Assistant | Service | disables only, ~0 MB | disabled only, nothing deleted | PcaSvc | Removable |
| Services | svc-smartcard | Smart card services | Service | disables only, ~0 MB | disabled only, nothing deleted | SCardSvr, ScDeviceEnum, SCPolicySvc | Removable (caution) |
| Services | svc-sysmain | SysMain (Superfetch) | Service | disables only, ~0 MB | disabled only, nothing deleted | SysMain | Removable (caution) |
| Services | svc-wallet | Wallet service | Service | disables only, ~0 MB | disabled only, nothing deleted | WalletService | Removable |
| Services | svc-wsearch | Windows Search service | Service | disables only, ~0 MB | disabled only, nothing deleted | WSearch | Removable (caution) |
| Services | svc-xbox | Xbox Live background services | Service | disables only, ~0 MB | disabled only, nothing deleted | XblAuthManager, XblGameSave, XboxNetApiSvc, XboxGipSvc | Removable |
| Shell apps | app-compat-enhancements | Application Compatibility Enhancements | App | ~5 MB | estimate: typical installed size, rounded | Microsoft.ApplicationCompatibilityEnhancements | Removable |
| Shell apps | app-start-experiences | Start menu experiences app | App | ~10 MB | estimate: typical installed size, rounded | Microsoft.StartExperiencesApp | Removable (caution) |
| Shell apps | app-widgets-runtime | Widgets platform runtime | App | ~10 MB | estimate: typical installed size, rounded | Microsoft.WidgetsPlatformRuntime | Removable |
| Locked | app-defender-ui | Windows Security app | App | ~25 MB | estimate: typical installed size, rounded | Microsoft.SecHealthUI | Locked: Defender is locked. |
| Locked | app-frameworks | App frameworks (VCLibs, UI.Xaml, Windows App Runtime) | App | ~150 MB | estimate: typical installed size, rounded | Microsoft.VCLibs, Microsoft.UI.Xaml, Microsoft.WindowsAppRuntime | Locked: Shared runtimes other apps need. |
| Locked | app-winget | App Installer (winget) | App | ~40 MB | estimate: typical installed size, rounded | Microsoft.DesktopAppInstaller | Locked: Needed to reinstall apps. |
| Locked | cap-network-drivers | Ethernet and Wi-Fi driver packs | Capability | ~150 MB | estimate: typical installed size, rounded | Microsoft.Windows.Ethernet.Client, Microsoft.Windows.Wifi.Client | Locked: Network drivers are needed to get online. |
| Locked | cap-sense | Defender for Endpoint client (Sense) | Capability | ~20 MB | estimate: typical installed size, rounded | Microsoft.Windows.Sense.Client | Locked: Defender is locked. |
| Locked | feat-defender-definitions | Defender default definitions | Feature | ~120 MB | estimate: typical installed size, rounded | Windows-Defender-Default-Definitions | Locked: Defender is locked. |
| Locked | payload-boot-drivers | Storage, USB, display and input drivers | Payload | ~0 MB | estimate: typical installed size, rounded | Windows\System32\DriverStore | Locked: Boot-critical. |
| Locked | payload-defender | Microsoft Defender platform | Payload | ~250 MB | estimate: typical installed size, rounded | Program Files\Windows Defender | Locked: Defender is locked. |
| Locked | payload-servicing | Servicing stack and component store (WinSxS) | Payload | ~0 MB | estimate: typical installed size, rounded | Windows\WinSxS | Locked: Servicing is locked. |
| Locked | payload-webview2 | WebView2 runtime | Payload | ~500 MB | estimate: typical installed size, rounded | Program Files (x86)\Microsoft\EdgeWebView | Locked: WebView2 is locked. |
| Locked | payload-winre | Windows Recovery Environment (Winre.wim) | Payload | ~600 MB | estimate: typical installed size, rounded | Windows\System32\Recovery\Winre.wim | Locked: Recovery and Safe OS updates need it. |
| Locked | svc-defender | Defender and Security Center services | Service | disables only, ~0 MB | disabled only, nothing deleted | WinDefend, WdNisSvc, Sense, SecurityHealthService, wscsvc | Locked: Defender is locked. |
| Locked | svc-edgeupdate | Edge Update services | Service | disables only, ~0 MB | disabled only, nothing deleted | edgeupdate, edgeupdatem | Locked: WebView2 updates depend on them. |
| Locked | svc-update | Windows Update and servicing services | Service | disables only, ~0 MB | disabled only, nothing deleted | wuauserv, UsoSvc, WaaSMedicSvc, BITS, CryptSvc, TrustedInstaller | Locked: Windows Update and servicing are locked. |
| Locked | task-defrag | Optimize drives | Task | disables only, ~0 MB | disabled only, nothing deleted | \Microsoft\Windows\Defrag\ScheduledDefrag | Locked: Keeps SSD TRIM and storage health. |
