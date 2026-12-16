# Tiny11 Builder (locked-safe fork)

**Build a smaller Windows 11 installer that still has Defender, WebView2 and Windows Update.**

This is a fork of [ntdevlabs/tiny11builder](https://github.com/ntdevlabs/tiny11builder) (WinUI 0.2.0). It adds:

- **One exe.** The release is a single `Tiny11Builder.exe` at the top level. No more hundreds of DLLs next to it.
- **Every Tiny11 and Ghost Spectre change is an opt-in checkbox** (Custom mode), plus ready-made profiles, a recipe/JSON mode and a command line.
- **Locked components.** Microsoft Defender (and everything it depends on), WebView2 and the servicing stack / Windows Update cannot be removed. The GUI hides those choices, and one guard refuses any recipe, profile or command line that would touch them.
- **Tiny11 Toolbox.** A readable PowerShell replacement for Ghost Spectre's "Ghost Toolbox". No bundled binaries or encrypted archives.

The upstream app, its build engine, resume support and safety checks are unchanged apart from the points above.
For the full upstream walkthrough see the [usage guide](docs/usage.md).

## Download

Get it from the [Actions artifacts](../../actions/workflows/build.yml) of the latest green run (`Tiny11Builder-fork-win-x64`), or from Releases if one is published:

| File | What it is |
| --- | --- |
| `Tiny11Builder-fork-<version>-win-x64.exe` | The app on its own. |
| `Tiny11Builder-fork-<version>-win-x64.zip` | `Tiny11Builder.exe` + `extras\` (README, licenses, docs, recipes and profiles). |
| `*.sha256` | Checksums. |

The exe needs administrator rights (DISM). It is self-contained: on first start it unpacks its runtime to `%TEMP%\.net\Tiny11Builder\`.

## Why the old release had so many DLLs (and what changed)

Upstream publishes the WinUI 3 app **self-contained and unpackaged** (`SelfContained` + `WindowsAppSDKSelfContained`) as a plain folder. That copies the entire .NET runtime, the Windows App SDK / WinUI runtime and their resources next to the exe, which comes to several hundred files.

This fork keeps self-contained deployment, so nothing needs installing, and adds **.NET single-file publishing** (`PublishSingleFile`, `IncludeAllContentForSelfExtract`, `IncludeNativeLibrariesForSelfExtract`, `EnableCompressionInSingleFile`). Microsoft supports this for unpackaged self-contained WinUI 3 apps from Windows App SDK 1.5 on. `scripts/package.ps1` fails the build if publishing leaves anything but `Tiny11Builder.exe`.

**Trimming is deliberately off.** WinUI/CsWinRT projections and the reflection-based System.Text.Json used for recipes and checkpoints are not trim-safe, and a trimmed build that breaks would only fail at run time on your PC. Compression gets most of the size benefit without that risk.

## Using it

### GUI
Run `Tiny11Builder.exe`, choose **Tiny11** or **Custom**, and pick your options. **Tiny11 Core is greyed out** (see Locked components). The fork's extra choices are in Custom under these categories: *Fork: Tiny11 extras*, *Fork: Ghost Spectre extras*, *Fork: post-install*, *Fork: installer* and *Fork: security-weakening (off by default)*. You can load a profile from `extras\recipes\profiles\` with **Load recipe**.

### Command line / config file
```
Tiny11Builder.exe --list-features [--json]
Tiny11Builder.exe --list-locked
Tiny11Builder.exe --list-profiles
Tiny11Builder.exe --export-profile barebones-defender my.json   # then edit my.json
Tiny11Builder.exe --validate my.json
Tiny11Builder.exe --build my.json --source D:\BINDOWS\Win11.iso --index 6 --output D:\BINDOWS\tiny.iso
Tiny11Builder.exe --build --profile barebones-defender --source D:\Win11.iso --output D:\tiny.iso --enable gs-taskbar --disable gs-services-trim
```
`--accept-risk` is required when you enable a security-weakening option or an advanced payload group. Exit codes: `0` ok, `1` usage, `2` refused (invalid or locked), `3` build failed.
Because it is a GUI-subsystem exe, use `start /wait Tiny11Builder.exe ...` in cmd, or pipe it in PowerShell (`.\Tiny11Builder.exe --list-features | Out-Host`) so the prompt waits for output.

### Profiles (`recipes/profiles/`)
| Profile | What it does |
| --- | --- |
| `barebones-defender` | Tiny11 app and Edge removal, Tiny11 telemetry trims, Sandbox/SMB1/legacy WMP off, Explorer and Start clean-up, no WU driver updates, services trim, Toolbox, Defender signatures updated at first boot. Keeps hardware checks and automatic device encryption. Local account allowed. |
| `tiny11-safe` | The original Tiny11 preset plus the extra Tiny11 (NTLite) trims. |
| `ghost-style-safe` | Ghost Spectre-like result (no Store or inbox tools, tuned shell, Toolbox, hardware bypass) without Ghost's security-weakening defaults. |

## Locked components (never removed)

| Group | Kept |
| --- | --- |
| Microsoft Defender | WinDefend, WdFilter, WdBoot, WdNisDrv, WdNisSvc, MsSecFlt/MsSecCore, Sense, SecurityHealthService, wscsvc, the Windows Security app (`Microsoft.SecHealthUI`), SmartScreen (`smartscreen.exe`, `AppRep.ChxApp`, its policies), Defender tasks, platform and signature folders |
| WebView2 | `EdgeWebView`, **EdgeUpdate** (it keeps WebView2 patched), `System32\Microsoft-Edge-Webview`, `Microsoft.Win32WebViewHost` |
| Servicing | WinSxS / component store, servicing stack and CBS packages, TrustedInstaller, wuauserv, UsoSvc, WaaSMedicSvc, BITS, CryptSvc, DoSvc, and Windows Update "off" policies |
| Refused modes/options | Tiny11 Core (custom Core too) and `remove-wow64` (the WebView2 updater is 32-bit) |

How it is enforced: `LockedComponents.Enforce` runs inside `BuildRecipe.ValidateOptions`, which the GUI, the CLI, recipe loading and job resume all call. App removal is checked again against the real package list during the build. Custom actions on locked services, packages, apps or paths, any WinSxS component folder, and any registry write that disables Defender, SmartScreen or updates are all refused. There is no override switch. `edge-files` now removes only the Edge browser.

## Opt-in features

Everything below is unchecked by default, Custom-only and never part of the Tiny11 or Tiny11 Core presets. Origins: **T11** = from the Tiny11 (NTLite 26300) diff, **GS** = from the Ghost Spectre 25H2 diff, **Fork** = new here, **Upstream** = already in tiny11builder.

**Apps**
- GS `gs-store`: Microsoft Store and its purchase helper (reinstall from the Toolbox)
- GS `gs-inbox-tools`: Calculator, Notepad, Photos, Snipping Tool
- GS `gs-widgets-app`: Widgets board (Web Experience Pack). WebView2 is kept.
- GS `gs-crossdevice`: Cross Device Experience Host
- GS `gs-web-media`: Web Media Extensions (other codecs kept)
- T11 `t11-gaming-identity`: Xbox identity provider and Edge Game Assist
- Upstream: Copilot, Outlook/Mail, Teams, Xbox, News/Weather, Office promos, Clipchamp, Solitaire, Phone Link, Feedback/Tips, Dev Home, People/To Do, Maps, Media Player, Clock/Recorder/Sticky Notes, Quick Assist, Paint/3D Viewer/OneNote, Camera, Terminal, OEM promos, Edge browser (`edge-files`, WebView2 kept), OneDrive setup

**Optional features**
- T11 `t11-hyperv`: Hyper-V (Memory Integrity, WSL 2 and VM Platform keep working)
- T11 `t11-sandbox`: Windows Sandbox
- T11 `t11-media-features`: legacy Windows Media Player
- T11 `t11-smb1-and-legacy`: SMB 1.0, DirectPlay
- Upstream: XPS, Work Folders, IE mode, Recall, speech/OCR capabilities, retired accessories

**Privacy and telemetry**
- T11 `t11-telemetry`: DiagTrack and dmwappushservice disabled, no feedback prompts, limited log and dump uploads, AppCompat inventory off
- T11 `t11-telemetry-tasks`: disables (doesn't delete) 21 appraiser, CEIP, feedback, WinSAT and Family Safety tasks at first boot
- GS `gs-error-reporting`: no crash report uploads
- GS `gs-consumer-reinstall`: stops the update orchestrator silently reinstalling Outlook, Dev Home, Cross Device and Teams, and stops Chat auto-install
- Upstream: ads/suggestions, optional diagnostics, Copilot/Recall, Widgets, web search, OneDrive sync, Edge promos, OOBE nags

**Shell and performance**
- GS `gs-explorer`: file extensions shown, Explorer opens to This PC, no recent or frequent items
- GS `gs-context-menu`: classic right-click menu
- GS `gs-taskbar`: no Task View, Widgets or Chat buttons, search as an icon
- GS `gs-start-web`: no Bing in Start, no suggestions
- GS `gs-visual-performance`: best-performance visual effects (font smoothing kept)
- GS `gs-gamedvr`: Game DVR background capture off
- GS `gs-startup-delay`: no startup-app delay
- GS `gs-fast-startup-off`: Fast Startup off
- GS `gs-hibernation-off`: hibernation off at first boot
- GS `gs-services-trim`: 20 rarely used services disabled at first boot if present (Maps, Retail Demo, BranchCache, Phone, SMS router, Offline Files, Fax, Remote Registry, PNRP/P2P...)

**Updates**
- GS-style `gs-wu-drivers-off`: Windows Update doesn't replace drivers (useful with NVIDIA)
- GS replacement `gs-defer-feature-updates`: version upgrades wait 365 days while monthly security updates keep coming (Pro+)
- Upstream: reserved storage off, component cleanup without ResetBase

**Setup**
- Upstream: `hardware-bypass` (TPM/CPU/RAM/Secure Boot/storage), local account (BypassNRO), device encryption off
- GS `gs-setup-menu`: **Setup boot menu**. When the USB boots, a text menu appears before Windows Setup: install, command prompt, file browser, load a driver, list disks, DiskPart, Registry Editor, restart or shut down. It is an open batch script in boot.wim and replaces Ghost's LaunchBar/Explorer++ WinPE launcher. See [Ghost Spectre reference notes](docs/ghost-spectre-reference.md).

**Post-install tools**
- GS `gs-toolbox`: **Tiny11 Toolbox** in Start (runs as admin), with a grouped menu or `-Action <name>`. It covers the useful Ghost Toolbox items: winget and Microsoft Store installs (browsers, media, games and launchers, tools, Store inbox apps, VC++ 2005-2022 and DirectX bundles), Store reinstall and inbox-app re-registration, Miracast, .NET 3.5, Defender status and signature update, WinRE, local users, update scan, resume updates, update-cache cleanup, temp/component cleanup (no ResetBase), DISM/sfc repair, event-log clearing, CompactOS, time-zone sync, the classic menu, Take Ownership, notifications, Copilot, Spotlight, dark mode, clipboard history, visual effects, gaming tweaks, hibernation, Fast Startup, SysMain, page file, telemetry tasks and the spooler. UAC and Memory Integrity toggles warn and ask you to type YES first. The full coverage table is in [docs/ghost-spectre-reference.md](docs/ghost-spectre-reference.md). Start menu and desktop shortcuts run `cmd.exe /C "%ProgramFiles%\Tiny11 Toolbox\Toolbox.cmd"`, which relaunches itself elevated with `am_admin`, the same design as Ghost's `run.ghost.cmd am_admin` but in a visible folder. Source: `%ProgramFiles%\Tiny11 Toolbox\Toolbox.ps1`, log: `%ProgramData%\Tiny11Toolbox\toolbox.log`.
- Fork `sec-defender-signatures`: `Update-MpSignature` during setup
- GS `gs-print-spooler-off` (warning): no printing or Print to PDF until re-enabled

**Security-weakening (off by default, need the advanced-risk acknowledgement / `--accept-risk`)**
- GS `gs-uac-never`: no UAC prompt for admins (EnableLUA stays on)
- GS `gs-memory-integrity-off`: HVCI off
- GS `gs-mrt-off`: no monthly MSRT
- GS `gs-biometrics-off`: Windows Hello biometrics off

First-boot actions are written to `%WINDIR%\Setup\Scripts\Tiny11\PostInstall.ps1` and run once from `SetupComplete.cmd`, with a log next to the script. An existing OEM `SetupComplete.cmd` is kept and extended.

## Ghost Spectre behaviour left out on purpose

| Ghost Spectre does | Here |
| --- | --- |
| Deletes Defender signatures (`*.vdm`), kills MsMpEng, disables WdNisSvc/Sense, deletes the Defender task folder, turns SmartScreen off | Not offered. Locked. |
| Removes Edge **and WebView2** | Only Edge can be removed. WebView2 is locked. |
| Pauses Windows Update until 2077 | Not offered. `gs-defer-feature-updates` is the safe alternative. |
| Disables every network adapter at first boot | Not offered (no benefit, breaks setup). Use the local-account option instead. |
| Runs as the built-in Administrator / removes FilterAdministratorToken | Not offered. |
| Sets DisableTaskMgr during setup | Not offered. |
| Activator, edition switcher, sound mod, driver updater, ViVeTool flags, StartAllBack (Ghost Toolbox) | Not offered. |
| Unpacks encrypted `update.dll` / `updateau.dll` archives (Ghost Toolbox, autorun.exe, NSudo, ViVeTool flags, wallpapers, fonts, 7-Zip/CPU-Z installers) | Not redistributed. The Toolbox reimplements the useful parts with winget. |
| UAC never prompts, Memory Integrity off, spooler off | Opt-in only, with warnings, off by default. |

## Building from source

```
dotnet test tests\Tiny11Builder.Core.Tests\Tiny11Builder.Core.Tests.csproj -c Release
pwsh scripts\package.ps1 -Architecture x64     # artifacts\release\Tiny11Builder-fork-<ver>-win-x64.{exe,zip}
```
CI (`.github/workflows/build.yml`, windows-latest) runs the PowerShell syntax check, PSScriptAnalyzer, the unit tests (including the guard, feature-catalog and CLI tests), builds x64 and ARM64, and smoke-tests the x64 exe: profiles validate, and Core and locked options are refused.

Upstream tests that check Tiny11 Core behaviour are skipped with a reason (`ForkSkips.Core`), because this fork refuses Core. The upstream PowerShell scripts `tiny11maker.ps1` and `tiny11Coremaker.ps1` were removed: they delete WebView2 and Defender, and the app replaces them. They are still in upstream history.

## Credits

Tiny11 Builder by [ntdevlabs](https://github.com/ntdevlabs/tiny11builder). Please support upstream: [Sponsor](https://github.com/sponsors/ntdevlabs) · [Ko-fi](https://ko-fi.com/ntdev).
Ghost Spectre and Tiny11 images were used only as references, by comparing their registry, files and setup scripts against stock Windows. No code or binaries from them are included.
[Attribution and distribution notices](NOTICE.md) · [Translation guide](docs/translation.md)
