# DoomedOS

**Build a smaller Windows 11 installer that still has Defender, WebView2 and Windows Update.**

DoomedOS started as a fork of [ntdevlabs/tiny11builder](https://github.com/ntdevlabs/tiny11builder) (WinUI 0.2.0) and is now its own app:

- **Pick an edition on the main screen:** **Barebones**, **Compact** or **Superlite**, or **Custom** for the full checklist. Every edition passes the same locked guard.
- **Clean release folder:** `DoomedOS.exe` is the only file at the top level. The runtime, the Windows App SDK and every DLL are in `lib\`. Nothing unpacks to `%TEMP%`.
- **Every Tiny11 and Ghost Spectre change is opt-in.** Each one is a checkbox in Custom and can also be set from recipes/JSON and the command line.
- **Locked components:** Microsoft Defender (and everything it depends on), WebView2 and the servicing stack / Windows Update can never be removed.
- **DoomedOS Toolbox:** a readable replacement for Ghost Spectre's "Ghost Toolbox", installed to `Program Files\DoomedOS Toolbox`.
- **DoomedOS Setup Menu:** an optional menu shown when the installer boots.

## Download

Download `DoomedOS-win-x64` (or `-arm64`) from the [Actions artifacts](../../actions/workflows/build.yml) of the latest green run. Each one holds `DoomedOS-<version>-win-<arch>.zip` and a `.sha256` file. Extract the whole zip and run `DoomedOS.exe`:

```
DoomedOS.exe   <- the only file at the top: a small native launcher
lib\           <- DoomedOS.App.exe + the .NET runtime, Windows App SDK/WinUI and all DLLs (ReadyToRun)
extras\        <- README, NOTICE, docs, recipes/profiles and third-party licenses
```

`DoomedOS.exe` asks for administrator rights once, because building an image needs DISM. It then starts `lib\DoomedOS.App.exe` with your arguments and working directory, passes its exit code back, and makes taskbar pins point at `DoomedOS.exe`. Keep the exe next to `lib\`; it doesn't work on its own.

## Main screen: editions

The main screen has four cards. Each edition card shows a description, an estimate and an expandable **What this removes and changes** list. The list is generated from the edition's real option set. **Use <edition>** pre-fills every option and takes you to the image step, and you can still change anything on *Remove components*. **Custom** opens the full checklist or loads a recipe. Two checkboxes below the cards control the **post-install Toolbox** (on by default) and the **open setup menu** in the installer (off by default).

| Edition | Idea | Changes |
| --- | --- | --- |
| **Barebones** | The most aggressive safe build: Superlite plus Hyper-V, Sandbox, legacy media, speech/OCR payloads, retired accessories, reserved storage, Fast Startup and WU driver updates. | 64 |
| **Superlite** | Ghost Spectre Superlite-style. Nearly every inbox app is removed, the Store too (you can reinstall it from the Toolbox), and the shell is tuned. | 56 |
| **Compact** | A daily-driver clean-up: promos, telemetry and rarely used apps are removed. The **Store, Notepad, Calculator, Photos, Snipping Tool, Terminal, Media Player, Camera, Paint, Xbox and Edge stay**. It is like GS Compact+DEF without the security-weakening tweaks. | 39 |

The editions are nested (Compact ⊂ Superlite ⊂ Barebones). None of them enables a security-weakening option (`gs-uac-never`, `gs-memory-integrity-off`, `gs-mrt-off`, `gs-biometrics-off`). All of them prefer a local account and update Defender signatures at first boot. Full contents, generated from `src/Tiny11Builder.Core/Editions.cs`:

<details><summary>Edition contents table</summary>

| Change | Barebones | Compact | Superlite |
| --- | :---: | :---: | :---: |
| Remove Copilot apps (`copilot-app`) | yes | yes | yes |
| Remove New Outlook and Mail (`outlook`) | yes | yes | yes |
| Remove Teams (`teams`) | yes | yes | yes |
| Remove Xbox apps and gaming overlays (`xbox`) | yes |  | yes |
| Remove News, weather and Bing apps (`news-weather`) | yes | yes | yes |
| Remove Microsoft 365 promotions (`office-promos`) | yes | yes | yes |
| Remove Clipchamp (`clipchamp`) | yes | yes | yes |
| Remove Solitaire (`solitaire`) | yes | yes | yes |
| Remove Phone Link and cross-device apps (`phone`) | yes |  | yes |
| Remove Feedback, tips and help (`feedback`) | yes | yes | yes |
| Remove Dev Home and Power Automate (`devhome`) | yes | yes | yes |
| Remove People, To Do, Family and Skype (`social`) | yes | yes | yes |
| Remove Maps and Mixed Reality (`maps`) | yes | yes | yes |
| Remove Media Player and Movies (`media`) | yes |  | yes |
| Remove Clock, Recorder and Sticky Notes (`utilities`) | yes |  | yes |
| Remove Quick Assist (`quickassist`) | yes |  | yes |
| Remove Paint, 3D Viewer and OneNote (`paint`) | yes |  | yes |
| Remove Camera (`camera`) | yes |  | yes |
| Remove Windows Terminal (`terminal`) | yes |  | yes |
| Remove OEM promotional apps (`oem`) | yes | yes | yes |
| Remove Edge browser files (WebView2 kept) (`edge-files`) | yes |  | yes |
| Remove OneDrive setup binaries (`onedrive-files`) | yes | yes | yes |
| Remove Speech, OCR and handwriting payloads (`language-extras`) | yes |  |  |
| Remove Retired accessories and wallpaper payloads (`legacy-capabilities`) | yes |  |  |
| Remove XPS printing (`xps`) | yes | yes | yes |
| Remove Work Folders (`workfolders`) | yes | yes | yes |
| Remove Legacy Internet Explorer (`legacy`) | yes | yes | yes |
| Remove Recall optional feature (`recall-feature`) | yes | yes | yes |
| Turn off Ads, recommendations and sponsored apps (`ads`) | yes | yes | yes |
| Turn off Optional diagnostics and personalization (`privacy`) | yes | yes | yes |
| Turn off Copilot and Recall (`copilot`) | yes | yes | yes |
| Turn off Widgets and taskbar feeds (`widgets`) | yes | yes | yes |
| Turn off Web search and search highlights (`search`) | yes | yes | yes |
| Turn off OneDrive sync and backup prompts (`onedrive`) | yes | yes | yes |
| Turn off Edge first-run and promotional UI (`edge`) | yes | yes | yes |
| Turn off Setup privacy and finish-setting-up nags (`oobe`) | yes | yes | yes |
| Turn off superseded component versions (component cleanup) (`cleanup`) | yes | yes | yes |
| Turn off reserved storage (`reserved-storage`) | yes |  |  |
| Remove Microsoft Store (`gs-store`) | yes |  | yes |
| Remove Calculator, Notepad, Photos and Snipping Tool (`gs-inbox-tools`) | yes |  | yes |
| Remove Widgets board app (`gs-widgets-app`) | yes |  | yes |
| Remove Cross Device Experience Host (`gs-crossdevice`) | yes |  | yes |
| Remove Web Media Extensions (`gs-web-media`) | yes |  | yes |
| Remove Xbox identity provider (`t11-gaming-identity`) | yes |  | yes |
| Remove Hyper-V (`t11-hyperv`) | yes |  |  |
| Remove Windows Sandbox (`t11-sandbox`) | yes |  |  |
| Remove Legacy Windows Media Player feature (`t11-media-features`) | yes |  |  |
| Remove SMB 1.0 and legacy components (`t11-smb1-and-legacy`) | yes | yes | yes |
| Turn off Telemetry services and feedback prompts (`t11-telemetry`) | yes | yes | yes |
| Turn off Telemetry scheduled tasks (`t11-telemetry-tasks`) | yes | yes | yes |
| Turn off silent reinstall of Outlook, Dev Home and Chat (`gs-consumer-reinstall`) | yes | yes | yes |
| Turn off Explorer extras (show file extensions, open This PC, hide recent items) (`gs-explorer`) | yes | yes | yes |
| Use Classic right-click menu (`gs-context-menu`) | yes | yes | yes |
| Use Clean taskbar (`gs-taskbar`) | yes | yes | yes |
| Turn off Bing results and suggestions in Start (`gs-start-web`) | yes | yes | yes |
| Turn off visual effects (best performance) (`gs-visual-performance`) | yes |  | yes |
| Turn off Game DVR background recording (`gs-gamedvr`) | yes | yes | yes |
| Turn off Windows Error Reporting uploads (`gs-error-reporting`) | yes | yes | yes |
| Turn off startup app delay (`gs-startup-delay`) | yes | yes | yes |
| Turn off Fast Startup (`gs-fast-startup-off`) | yes |  |  |
| Turn off driver updates through Windows Update (`gs-wu-drivers-off`) | yes |  |  |
| Turn off rarely used services (`gs-services-trim`) | yes |  | yes |
| Add DoomedOS Toolbox (Ghost Toolbox replacement) (`gs-toolbox`) | yes | yes | yes |
| Add Defender signature update at first boot (`sec-defender-signatures`) | yes | yes | yes |

</details>

## Using it

### GUI
Run `DoomedOS.exe`, pick an edition (or Custom), then choose a Windows ISO, and fine-tune on **Choose changes**, **Ghost Spectre features** and **Tiny11 Core features**. Every tick means "apply this change"; unticked keeps Windows as is. The fork's extra choices are in Custom under these categories: *Fork: Tiny11 extras*, *Fork: Ghost Spectre extras*, *Fork: post-install*, *Fork: installer* and *Fork: security-weakening (off by default)*. **About** in the sidebar shows the version and the upstream attribution.

### Command line / config file
```
DoomedOS.exe --list-editions
DoomedOS.exe --validate --edition compact
DoomedOS.exe --build --edition superlite --source D:\Win11.iso --output D:\doomed.iso --disable gs-store
DoomedOS.exe --list-features [--json]
DoomedOS.exe --list-locked
DoomedOS.exe --list-profiles
DoomedOS.exe --export-profile barebones-defender my.json   # then edit my.json
DoomedOS.exe --build my.json --source D:\Win11.iso --index 6 --output D:\doomed.iso
```
You need `--accept-risk` when you enable a security-weakening option or an advanced payload group. Exit codes: `0` ok, `1` usage, `2` refused (invalid or locked), `3` build failed. The launcher passes these through unchanged. `DoomedOS.exe` is a GUI-subsystem exe, so cmd doesn't wait for it. Use `start /wait DoomedOS.exe ...` in cmd, or pipe it in PowerShell (`.\DoomedOS.exe --list-features | Out-Host`).

### Profiles (`recipes/profiles/`)
| Profile | What it does |
| --- | --- |
| `barebones-defender` | Tiny11 app and Edge removal, Tiny11 telemetry trims, Sandbox/SMB1/legacy WMP off, Explorer and Start clean-up, no WU driver updates, services trim, Toolbox, and Defender signatures updated at first boot. |
| `tiny11-safe` | The original Tiny11 preset plus the extra Tiny11 (NTLite) trims. |
| `ghost-style-safe` | A Ghost Spectre-like result (no Store or inbox tools, tuned shell, Toolbox, hardware bypass) without Ghost's security-weakening defaults. |

## The name lives in one place

`Branding.props` (`<ProductName>DoomedOS</ProductName>`) is the only place the name is set. MSBuild uses it for the assembly and exe names (`lib\DoomedOS.App.exe`), and `scripts/package.ps1` uses it for the launcher (`DoomedOS.exe`), the zip name and the CI layout check. C# reads it through `Tiny11Builder.Core.Branding` (assembly metadata), which covers the window title, AppUserModelID, the `DoomedOS Toolbox` folder, the `DoomedOS Setup Menu` (`DoomedOSSetupMenu.cmd`), `%LOCALAPPDATA%\DoomedOS`, `%WINDIR%\Setup\Scripts\DoomedOS` and `%ProgramData%\DoomedOS\Toolbox` logs, the ISO file prefix and the CLI help. Language files use the `{Product}` token, and the embedded scripts use `@@PRODUCT@@` / `@@TOOLBOX@@` / `@@SETUPMENU@@`. To rename the app, change `Branding.props`.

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
- GS `gs-toolbox`: **DoomedOS Toolbox** in Start (runs as admin), with a grouped menu or `-Action <name>`. It covers the useful Ghost Toolbox items: winget and Microsoft Store installs (browsers, media, games and launchers, tools, Store inbox apps, VC++ 2005-2022 and DirectX bundles), Store reinstall and inbox-app re-registration, Miracast, .NET 3.5, Defender status and signature update, WinRE, local users, update scan, resume updates, update-cache cleanup, temp/component cleanup (no ResetBase), DISM/sfc repair, event-log clearing, CompactOS, time-zone sync, the classic menu, Take Ownership, notifications, Copilot, Spotlight, dark mode, clipboard history, visual effects, gaming tweaks, hibernation, Fast Startup, SysMain, page file, telemetry tasks and the spooler. UAC and Memory Integrity toggles warn and ask you to type YES first. The full coverage table is in [docs/ghost-spectre-reference.md](docs/ghost-spectre-reference.md). Start menu and desktop shortcuts run `cmd.exe /C "%ProgramFiles%\DoomedOS Toolbox\Toolbox.cmd"`, which relaunches itself elevated with `am_admin`, the same design as Ghost's `run.ghost.cmd am_admin` but in a visible folder. Source: `%ProgramFiles%\DoomedOS Toolbox\Toolbox.ps1`, log: `%ProgramData%\Tiny11Toolbox\toolbox.log`.
- Fork `sec-defender-signatures`: `Update-MpSignature` during setup
- GS `gs-print-spooler-off` (warning): no printing or Print to PDF until re-enabled

**Security-weakening (off by default, need the advanced-risk acknowledgement / `--accept-risk`)**
- GS `gs-uac-never`: no UAC prompt for admins (EnableLUA stays on)
- GS `gs-memory-integrity-off`: HVCI off
- GS `gs-mrt-off`: no monthly MSRT
- GS `gs-biometrics-off`: Windows Hello biometrics off

First-boot actions are written to `%WINDIR%\Setup\Scripts\DoomedOS\PostInstall.ps1` and run once from `SetupComplete.cmd`, with a log next to the script. An existing OEM `SetupComplete.cmd` is kept and extended.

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
pwsh scripts\package.ps1 -Architecture x64     # artifacts\release\DoomedOS-<ver>-win-x64.zip (+ .sha256)
```
`package.ps1` needs the .NET 8 SDK, the Windows SDK (`mt.exe`) and the Visual Studio C++ tools (x64, plus ARM64 for arm64), which builds the launcher from `src/Launcher`. It publishes the app self-contained with ReadyToRun into `lib\`. The script fails if anything other than `DoomedOS.exe`, `lib\` and `extras\` ends up at the top level, or if either exe doesn't require administrator rights or has the wrong architecture.

CI (`.github/workflows/build.yml`, windows-latest) runs these steps:
- the PowerShell syntax check, PSScriptAnalyzer and the unit tests (guard, editions, branding, language files, packaging layout, CLI);
- builds and zips x64 and ARM64, then checks that the zip root holds only `DoomedOS.exe` + `lib` + `extras`;
- smoke-tests the x64 launcher: editions and profiles validate, Core and locked options are refused, and exit codes pass through;
- measures launch time (cold and warm, time to the main window) against the previous single-file build and saves a main-window screenshot (`DoomedOS-launch-perf` artifact).

Upstream tests that check Tiny11 Core behaviour are skipped with a reason (`ForkSkips.Core`), because DoomedOS refuses Core. The upstream PowerShell scripts `tiny11maker.ps1` and `tiny11Coremaker.ps1` were removed because they delete WebView2 and Defender. They are still in upstream history.

## Credits

DoomedOS is based on Tiny11 Builder by [ntdevlabs](https://github.com/ntdevlabs/tiny11builder). The upstream history is kept in this repository.
Ghost Spectre and Tiny11 images were used only as references, by comparing their registry, files and setup scripts against stock Windows. No code or binaries from them are included.
[Attribution and distribution notices](NOTICE.md) · [Translation guide](docs/translation.md) · [Ghost Spectre reference notes](docs/ghost-spectre-reference.md)
