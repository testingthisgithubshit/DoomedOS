# DoomedOS component catalog

Generated from ComponentCatalog and CleanupCatalog (a test keeps this file in sync). Sizes are rounded estimates of the installed footprint, marked ~; they are not measurements of a particular image. A compressed ISO shrinks by roughly a third to a half of the installed size. Services and tasks are only disabled, so they free no disk space.

Necessity: **Locked · Essential** = core parts kept by DoomedOS; **Necessary** = removable, but a common Windows feature or app needs it (see the note); **Optional** = safe to remove for most people. Requires lists components this one needs: removing the listed component also removes it. Stack groups related features together in the app.

Locked items are never removed: Defender, WebView2, the servicing stack and anything that breaks updates, recovery or boot.

Options: 75. Extra components: 65 removable, 15 locked.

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
| GhostSpectre | gs-low-ram | Low-RAM optimization (SvcHost merge, MMAgent, prefetch, background apps) | Policy | RAM tweak, ~0 MB |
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

| Group | Id | Title | Kind | Size | Size basis | Targets | Status | Necessity | Needed by / note | Requires | Stack |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Capabilities | cap-dx-database | DirectX configuration database | Capability | ~5 MB | estimate: typical installed size, rounded | DirectX.Configuration.Database | Removable (caution) | Optional |  |  |  |
| Capabilities | cap-fax-scan | Windows Fax and Scan | Capability | ~40 MB | estimate: typical installed size, rounded | Print.Fax.Scan | Removable | Optional |  |  | Printing and scanning |
| Capabilities | cap-fonts | Supplemental language fonts | Capability | ~100 MB | estimate: typical installed size, rounded | Language.Fonts | Removable | Necessary | Showing East Asian and other scripts that use the supplemental fonts. |  |  |
| Capabilities | cap-hello-face | Windows Hello Face | Capability | ~70 MB | estimate: typical installed size, rounded | Hello.Face | Removable (caution) | Necessary | Signing in with Windows Hello face recognition. |  |  |
| Capabilities | cap-onesync | Exchange ActiveSync engine (OneSync) | Capability | ~15 MB | estimate: typical installed size, rounded | OneCoreUAP.OneSync | Removable (caution) | Necessary | Mail and contacts sync for Exchange ActiveSync accounts. |  |  |
| Capabilities | cap-openssh-client | OpenSSH client | Capability | ~10 MB | estimate: typical installed size, rounded | OpenSSH.Client | Removable (caution) | Necessary | The ssh and scp commands (remote shells, Git over SSH). |  |  |
| Capabilities | cap-powershell-ise | PowerShell ISE | Capability | ~10 MB | estimate: typical installed size, rounded | Microsoft.Windows.PowerShell.ISE | Removable | Optional |  |  | .NET and PowerShell extras |
| Capabilities | cap-print-management | Print Management console | Capability | ~5 MB | estimate: typical installed size, rounded | Print.Management.Console | Removable | Optional |  |  | Printing and scanning |
| Capabilities | cap-vbscript | VBScript | Capability | ~5 MB | estimate: typical installed size, rounded | VBSCRIPT | Removable (caution) | Necessary | Old .vbs scripts, some installers and logon scripts. |  |  |
| Capabilities | cap-wmic | WMIC command-line tool | Capability | ~10 MB | estimate: typical installed size, rounded | WMIC | Removable | Optional |  |  |  |
| Media codecs | app-av1 | AV1 Video Extension | App | ~5 MB | estimate: typical installed size, rounded | Microsoft.AV1VideoExtension | Removable | Necessary | AV1 video from streaming sites and newer cameras. |  | Media codecs |
| Media codecs | app-avc-encoder | AVC Encoder Video Extension | App | ~3 MB | estimate: typical installed size, rounded | Microsoft.AVCEncoderVideoExtension | Removable | Necessary | H.264 video encoding in some capture and editing apps. |  | Media codecs |
| Media codecs | app-heif | HEIF Image Extension | App | ~5 MB | estimate: typical installed size, rounded | Microsoft.HEIFImageExtension | Removable | Necessary | Opening HEIC/HEIF photos from iPhones and many Android phones. |  | Media codecs |
| Media codecs | app-hevc | HEVC Video Extension | App | ~3 MB | estimate: typical installed size, rounded | Microsoft.HEVCVideoExtension | Removable | Necessary | Playing H.265/HEVC videos (phone and camera video, some films). |  | Media codecs |
| Media codecs | app-mpeg2 | MPEG-2 Video Extension | App | ~3 MB | estimate: typical installed size, rounded | Microsoft.MPEG2VideoExtension | Removable | Necessary | DVD and broadcast MPEG-2 video. |  | Media codecs |
| Media codecs | app-raw | Raw Image Extension | App | ~15 MB | estimate: typical installed size, rounded | Microsoft.RawImageExtension | Removable | Necessary | Thumbnails and previews of camera RAW photos. |  | Media codecs |
| Media codecs | app-vp9 | VP9 Video Extensions | App | ~5 MB | estimate: typical installed size, rounded | Microsoft.VP9VideoExtensions | Removable | Necessary | VP9 video on the web and in some apps. |  | Media codecs |
| Media codecs | app-webp | WebP Image Extension | App | ~3 MB | estimate: typical installed size, rounded | Microsoft.WebpImageExtension | Removable | Necessary | WebP images in Photos and Explorer thumbnails. |  | Media codecs |
| Optional features | feat-lpd-internet-printing | LPD/LPR and Internet printing | Feature | ~2 MB | estimate: typical installed size, rounded | Printing-Foundation-LPDPrintService, Printing-Foundation-LPRPortMonitor, Printing-Foundation-InternetPrinting-Client | Removable | Optional |  |  | Printing and scanning |
| Optional features | feat-mstsc | Remote Desktop Connection client | Feature | ~15 MB | estimate: typical installed size, rounded | Microsoft-RemoteDesktopConnection | Removable (caution) | Necessary | Connecting to other PCs with Remote Desktop. |  |  |
| Optional features | feat-powershell-v2 | PowerShell 2.0 engine | Feature | ~20 MB | estimate: typical installed size, rounded | MicrosoftWindowsPowerShellV2Root, MicrosoftWindowsPowerShellV2 | Removable | Optional |  |  | .NET and PowerShell extras |
| Optional features | feat-print-to-pdf | Microsoft Print to PDF | Feature | ~5 MB | estimate: typical installed size, rounded | Printing-PrintToPDFServices-Features | Removable (caution) | Necessary | Saving documents as PDF with Microsoft Print to PDF. |  | Printing and scanning |
| Optional features | feat-rdc | Remote Differential Compression | Feature | ~2 MB | estimate: typical installed size, rounded | MSRDC-Infrastructure | Removable | Optional |  |  |  |
| Optional features | feat-search-indexer | Windows Search indexer | Feature | ~50 MB | estimate: typical installed size, rounded | SearchEngine-Client-Package | Removable (caution) | Necessary | Fast Start and Explorer search, including file contents. |  | Windows Search |
| Optional features | feat-tiff-ifilter | TIFF IFilter | Feature | ~3 MB | estimate: typical installed size, rounded | TIFFIFilter | Removable | Optional |  |  | Printing and scanning |
| Optional features | feat-wcf-port-sharing | WCF TCP port sharing | Feature | ~1 MB | estimate: typical installed size, rounded | WCF-TCP-PortSharing45 | Removable | Optional |  |  | .NET and PowerShell extras |
| Optional features (payload of disabled features) | feat-adlds | AD Lightweight Directory Services | Feature | ~10 MB | estimate: typical installed size, rounded | DirectoryServices-ADAM-Client | Removable | Optional |  |  |  |
| Optional features (payload of disabled features) | feat-containers | Windows Containers | Feature | ~20 MB | estimate: typical installed size, rounded | Containers | Removable | Optional |  |  | Linux and virtualization |
| Optional features (payload of disabled features) | feat-dcb | Data Center Bridging | Feature | ~1 MB | estimate: typical installed size, rounded | DataCenterBridging | Removable | Optional |  |  |  |
| Optional features (payload of disabled features) | feat-host-guardian | Host Guardian (shielded VMs) | Feature | ~5 MB | estimate: typical installed size, rounded | HostGuardian | Removable | Optional |  |  | Linux and virtualization |
| Optional features (payload of disabled features) | feat-hypervisor-platform | Windows Hypervisor Platform | Feature | ~5 MB | estimate: typical installed size, rounded | HypervisorPlatform | Removable | Necessary | Hardware acceleration in VirtualBox, VMware or QEMU. |  | Linux and virtualization |
| Optional features (payload of disabled features) | feat-iis | Internet Information Services (IIS) | Feature | ~60 MB | estimate: typical installed size, rounded | IIS-WebServerRole, IIS-WebServer, IIS-CommonHttpFeatures, IIS-StaticContent, IIS-DefaultDocument, IIS-DirectoryBrowsing, IIS-HttpErrors, IIS-ApplicationDevelopment, IIS-Security, IIS-RequestFiltering, IIS-HealthAndDiagnostics, IIS-HttpLogging, IIS-Performance, IIS-HttpCompressionStatic, IIS-WebServerManagementTools, IIS-ManagementConsole, IIS-HostableWebCore | Removable | Optional |  |  | Web server (IIS) |
| Optional features (payload of disabled features) | feat-legacy-network-tools | Telnet, TFTP and Simple TCP/IP services | Feature | ~2 MB | estimate: typical installed size, rounded | TelnetClient, TFTP, SimpleTCP | Removable | Optional |  |  |  |
| Optional features (payload of disabled features) | feat-msmq | Microsoft Message Queue (MSMQ) | Feature | ~10 MB | estimate: typical installed size, rounded | MSMQ-Container, MSMQ-Server | Removable | Optional |  |  |  |
| Optional features (payload of disabled features) | feat-nfs | Services for NFS | Feature | ~5 MB | estimate: typical installed size, rounded | ServicesForNFS-ClientOnly, ClientForNFS-Infrastructure, NFS-Administration | Removable | Optional |  |  |  |
| Optional features (payload of disabled features) | feat-projfs | Projected File System | Feature | ~2 MB | estimate: typical installed size, rounded | Client-ProjFS | Removable | Optional |  |  |  |
| Optional features (payload of disabled features) | feat-vmp | Virtual Machine Platform | Feature | ~30 MB | estimate: typical installed size, rounded | VirtualMachinePlatform | Removable (caution) | Necessary | WSL 2 and Android or emulator apps. |  | Linux and virtualization |
| Optional features (payload of disabled features) | feat-wif | Windows Identity Foundation 3.5 | Feature | ~5 MB | estimate: typical installed size, rounded | Windows-Identity-Foundation | Removable | Optional |  |  |  |
| Optional features (payload of disabled features) | feat-wsl | Windows Subsystem for Linux (inbox component) | Feature | ~5 MB | estimate: typical installed size, rounded | Microsoft-Windows-Subsystem-Linux | Removable (caution) | Necessary | Running Linux with Windows Subsystem for Linux. | feat-vmp | Linux and virtualization |
| Scheduled tasks | task-cloud-experience | Cloud Experience Host task | Task | disables only, ~0 MB | disabled only, nothing deleted | \Microsoft\Windows\CloudExperienceHost\CreateObjectTask | Removable | Optional |  |  |  |
| Scheduled tasks | task-device-info | Device information collection | Task | disables only, ~0 MB | disabled only, nothing deleted | \Microsoft\Windows\Device Information\Device, \Microsoft\Windows\Device Information\Device User | Removable | Optional |  |  |  |
| Scheduled tasks | task-disk-footprint | Disk footprint diagnostics | Task | disables only, ~0 MB | disabled only, nothing deleted | \Microsoft\Windows\DiskFootprint\Diagnostics | Removable | Optional |  |  |  |
| Scheduled tasks | task-location | Location notifications | Task | disables only, ~0 MB | disabled only, nothing deleted | \Microsoft\Windows\Location\Notifications | Removable | Optional |  |  | Maps and location |
| Scheduled tasks | task-maps | Maps update and toast tasks | Task | disables only, ~0 MB | disabled only, nothing deleted | \Microsoft\Windows\Maps\MapsUpdateTask, \Microsoft\Windows\Maps\MapsToastTask | Removable | Optional |  |  | Maps and location |
| Scheduled tasks | task-net-trace | Network info gathering | Task | disables only, ~0 MB | disabled only, nothing deleted | \Microsoft\Windows\NetTrace\GatherNetworkInfo | Removable | Optional |  |  |  |
| Scheduled tasks | task-power-diagnostics | Power efficiency diagnostics | Task | disables only, ~0 MB | disabled only, nothing deleted | \Microsoft\Windows\Power Efficiency Diagnostics\AnalyzeSystem | Removable | Optional |  |  |  |
| Scheduled tasks | task-retail-demo | Retail demo cleanup | Task | disables only, ~0 MB | disabled only, nothing deleted | \Microsoft\Windows\RetailDemo\CleanupOfflineContent | Removable | Optional |  |  |  |
| Scheduled tasks | task-speech-models | Speech model downloads | Task | disables only, ~0 MB | disabled only, nothing deleted | \Microsoft\Windows\Speech\SpeechModelDownloadTask | Removable | Optional |  |  |  |
| Scheduled tasks | task-xbox-save | Xbox game save task | Task | disables only, ~0 MB | disabled only, nothing deleted | \Microsoft\XblGameSave\XblGameSaveTask | Removable | Necessary | Cloud save sync for Xbox and Game Pass games. | svc-xbox | Xbox gaming |
| Services | svc-alljoyn | AllJoyn Router | Service | disables only, ~0 MB | disabled only, nothing deleted | AJRouter | Removable | Optional |  |  |  |
| Services | svc-diagnostics | Diagnostic Policy services | Service | disables only, ~0 MB | disabled only, nothing deleted | DPS, WdiServiceHost, WdiSystemHost, diagsvc | Removable (caution) | Necessary | Windows troubleshooters and problem detection. |  |  |
| Services | svc-hotspot | Mobile hotspot and Internet Connection Sharing | Service | disables only, ~0 MB | disabled only, nothing deleted | icssvc, SharedAccess | Removable (caution) | Necessary | Mobile hotspot and sharing this PC's internet connection. |  |  |
| Services | svc-iphelper | IP Helper | Service | disables only, ~0 MB | disabled only, nothing deleted | iphlpsvc | Removable (caution) | Necessary | IPv6 transition tunnels and some VPN clients. |  |  |
| Services | svc-link-tracking | Distributed Link Tracking Client | Service | disables only, ~0 MB | disabled only, nothing deleted | TrkWks | Removable | Optional |  |  |  |
| Services | svc-nettcp | Net.Tcp Port Sharing | Service | disables only, ~0 MB | disabled only, nothing deleted | NetTcpPortSharing | Removable | Optional |  | feat-wcf-port-sharing | .NET and PowerShell extras |
| Services | svc-parental | Parental Controls | Service | disables only, ~0 MB | disabled only, nothing deleted | WpcMonSvc | Removable | Optional |  |  |  |
| Services | svc-pca | Program Compatibility Assistant | Service | disables only, ~0 MB | disabled only, nothing deleted | PcaSvc | Removable | Optional |  |  |  |
| Services | svc-smartcard | Smart card services | Service | disables only, ~0 MB | disabled only, nothing deleted | SCardSvr, ScDeviceEnum, SCPolicySvc | Removable (caution) | Necessary | Smart card readers and virtual smart cards. |  |  |
| Services | svc-sysmain | SysMain (Superfetch) | Service | disables only, ~0 MB | disabled only, nothing deleted | SysMain | Removable (caution) | Necessary | App prefetching; noticeable mainly on hard drives. |  |  |
| Services | svc-wallet | Wallet service | Service | disables only, ~0 MB | disabled only, nothing deleted | WalletService | Removable | Optional |  |  |  |
| Services | svc-wsearch | Windows Search service | Service | disables only, ~0 MB | disabled only, nothing deleted | WSearch | Removable (caution) | Necessary | Fast Start and Explorer search; runs the search indexer. | feat-search-indexer | Windows Search |
| Services | svc-xbox | Xbox Live background services | Service | disables only, ~0 MB | disabled only, nothing deleted | XblAuthManager, XblGameSave, XboxNetApiSvc, XboxGipSvc | Removable | Necessary | Xbox and Game Pass sign-in, cloud saves and Xbox accessories. |  | Xbox gaming |
| Shell apps | app-compat-enhancements | Application Compatibility Enhancements | App | ~5 MB | estimate: typical installed size, rounded | Microsoft.ApplicationCompatibilityEnhancements | Removable | Optional |  |  |  |
| Shell apps | app-start-experiences | Start menu experiences app | App | ~10 MB | estimate: typical installed size, rounded | Microsoft.StartExperiencesApp | Removable (caution) | Necessary | Start menu companion and recommendation panels. |  |  |
| Shell apps | app-widgets-runtime | Widgets platform runtime | App | ~10 MB | estimate: typical installed size, rounded | Microsoft.WidgetsPlatformRuntime | Removable | Optional |  |  | Widgets |
| Locked | app-defender-ui | Windows Security app | App | ~25 MB | estimate: typical installed size, rounded | Microsoft.SecHealthUI | Locked: Defender is locked. | Locked · Essential |  |  | Microsoft Defender |
| Locked | app-frameworks | App frameworks (VCLibs, UI.Xaml, Windows App Runtime) | App | ~150 MB | estimate: typical installed size, rounded | Microsoft.VCLibs, Microsoft.UI.Xaml, Microsoft.WindowsAppRuntime | Locked: Shared runtimes other apps need. | Locked · Essential |  |  |  |
| Locked | app-winget | App Installer (winget) | App | ~40 MB | estimate: typical installed size, rounded | Microsoft.DesktopAppInstaller | Locked: Needed to reinstall apps. | Locked · Essential |  |  |  |
| Locked | cap-network-drivers | Ethernet and Wi-Fi driver packs | Capability | ~150 MB | estimate: typical installed size, rounded | Microsoft.Windows.Ethernet.Client, Microsoft.Windows.Wifi.Client | Locked: Network drivers are needed to get online. | Locked · Essential |  |  |  |
| Locked | cap-sense | Defender for Endpoint client (Sense) | Capability | ~20 MB | estimate: typical installed size, rounded | Microsoft.Windows.Sense.Client | Locked: Defender is locked. | Locked · Essential |  |  | Microsoft Defender |
| Locked | feat-defender-definitions | Defender default definitions | Feature | ~120 MB | estimate: typical installed size, rounded | Windows-Defender-Default-Definitions | Locked: Defender is locked. | Locked · Essential |  |  | Microsoft Defender |
| Locked | payload-boot-drivers | Storage, USB, display and input drivers | Payload | ~0 MB | estimate: typical installed size, rounded | Windows\System32\DriverStore | Locked: Boot-critical. | Locked · Essential |  |  |  |
| Locked | payload-defender | Microsoft Defender platform | Payload | ~250 MB | estimate: typical installed size, rounded | Program Files\Windows Defender | Locked: Defender is locked. | Locked · Essential |  |  | Microsoft Defender |
| Locked | payload-servicing | Servicing stack and component store (WinSxS) | Payload | ~0 MB | estimate: typical installed size, rounded | Windows\WinSxS | Locked: Servicing is locked. | Locked · Essential |  |  | Servicing and updates |
| Locked | payload-webview2 | WebView2 runtime | Payload | ~500 MB | estimate: typical installed size, rounded | Program Files (x86)\Microsoft\EdgeWebView | Locked: WebView2 is locked. | Locked · Essential |  |  | WebView2 |
| Locked | payload-winre | Windows Recovery Environment (Winre.wim) | Payload | ~600 MB | estimate: typical installed size, rounded | Windows\System32\Recovery\Winre.wim | Locked: Recovery and Safe OS updates need it. | Locked · Essential |  |  |  |
| Locked | svc-defender | Defender and Security Center services | Service | disables only, ~0 MB | disabled only, nothing deleted | WinDefend, WdNisSvc, Sense, SecurityHealthService, wscsvc | Locked: Defender is locked. | Locked · Essential |  |  | Microsoft Defender |
| Locked | svc-edgeupdate | Edge Update services | Service | disables only, ~0 MB | disabled only, nothing deleted | edgeupdate, edgeupdatem | Locked: WebView2 updates depend on them. | Locked · Essential |  |  | WebView2 |
| Locked | svc-update | Windows Update and servicing services | Service | disables only, ~0 MB | disabled only, nothing deleted | wuauserv, UsoSvc, WaaSMedicSvc, BITS, CryptSvc, TrustedInstaller | Locked: Windows Update and servicing are locked. | Locked · Essential |  |  | Servicing and updates |
| Locked | task-defrag | Optimize drives | Task | disables only, ~0 MB | disabled only, nothing deleted | \Microsoft\Windows\Defrag\ScheduledDefrag | Locked: Keeps SSD TRIM and storage health. | Locked · Essential |  |  |  |
