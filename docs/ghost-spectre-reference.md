# Ghost Spectre reference notes

The Ghost Spectre media were only examined for reference: file lists, plain-text scripts and the registry. No Ghost Spectre file, binary or archive is in this repository, and nothing from it was executed.

## Boot / installer menu (Win11 Pro 25H2 U14 x64 "WPE" ISO)

| Where | What is there |
| --- | --- |
| ISO root | `GHOST-SETUP.EXE`: a PowerShell script packaged with SAPIEN PowerShell Studio (encrypted host, "SAPIEN PowerShell V5 Host"). It is the in-Windows "Ghost Installer". `ghost.dll`: a rebranded copy of Microsoft's Setup autorun loader ("Ghost Installer / Autorun loader", manifest `Ghost.Setup`). `autorun.inf` opens Explorer on the media. |
| ISO `sources\` | Every file listed, hidden and system ones included (7-Zip listing and a read-only mount with `-Force`). There is no `.cmd`, `.bat` or `.ps1`, and no hidden or system files; only `compliance.ini`, `cversion.ini` and `lang.ini`, all read-only. The only additions over stock are `Ghost.ico` and the stock `asz` folder. |
| `boot.wim` index 2 `Windows\System32\winpeshl.ini` | Replaces Setup with a WinPE "desktop". It extracts password-protected archives `Programs` and `Pass` with 7-Zip, sets Explorer++ to dark theme, configures **LaunchBar** with the buttons *WINDOWS SETUP*, *Explorer++*, *Start Menu* and *Restart Computer*, then runs `LaunchBar_x64.exe`. |
| `boot.wim` index 2 `Windows\System32\startnet.cmd` | Same launcher as a batch file (`wpeinit` commented out). |
| `boot.wim` index 2 `restart.cmd` / `restart.vbs` | "are sure sure want to restart?" Yes/No box, then `shutdown -r -t 0`. |
| `install.wim` index 1 | No `Windows\Setup\Scripts` and no Panther unattend. It has `Users\Default\Desktop\Ghost Toolbox.lnk` pointing to `C:\Ghost Toolbox\toolbox.updater.x64.exe`, plus `System32\vive.cmd` (runs ViVeTool flags, then deletes itself), `pingpong.bat`, `hashsum.bat` and `oobe\BypassNRO.cmd`. |

In this ISO, `7z`, `LaunchBar_x64.exe`, `Explorer++` and the `Programs` / `Pass` archives are **missing from boot.wim**, and its `winpeshl.ini` is not valid winpeshl syntax. The launcher config is left over from Ghost's WinPE build. The menu it describes is: **Windows Setup, file manager, Start menu (PE tools), Restart**.

### What this fork does instead: `gs-setup-menu` (opt-in)
This option writes an open batch file, `X:\Windows\System32\Tiny11SetupMenu.cmd`, into the Setup index of boot.wim, with this `winpeshl.ini`:
```
[LaunchApps]
%SYSTEMROOT%\System32\wpeinit.exe
%SYSTEMROOT%\System32\cmd.exe, /c %SYSTEMROOT%\System32\Tiny11SetupMenu.cmd
```
Menu: 1 Install Windows (the default; with the legacy installer it runs `sources\setup.exe`), 2 Command Prompt, 3 Browse files (Notepad's Open dialog), 4 Load driver (`drvload`), 5 List disks and volumes (read-only DiskPart script), 6 DiskPart, 7 Registry Editor, 8 Restart (confirm), 9 Shut down (confirm). It needs no third-party binaries or network access and changes nothing in install.wim.

## How Ghost Toolbox is launched (and what this fork does)

| Ghost Spectre | Tiny11 Toolbox |
| --- | --- |
| On an installed system the shortcut runs `"C:\Windows\System32\cmd.exe" /C "C:\Windows\System32\migwiz\dlmanifests\run.ghost.cmd" am_admin`. The script hides among about 80 stock migration `*.man` manifests and component folders. | `%ProgramFiles%\Tiny11 Toolbox\Toolbox.cmd` (launcher) next to `Toolbox.ps1` (readable source), both visible. |
| `run.ghost.cmd` is **not in install.wim**: neither in `migwiz\dlmanifests` in any of the 6 indexes nor in the extracted copy (`D:\BINDOWS\compare\ghost\2\...\dlmanifests` holds only stock `.man` files and folders). The image ships only `Users\Default\Desktop\Ghost Toolbox.lnk` pointing to `C:\Ghost Toolbox\toolbox.updater.x64.exe`, and that folder is not in the image either. Both are put in place after setup (from the encrypted `update.dll` payload and updater downloads). | Written into the image at build time when `gs-toolbox` is selected. The first-boot script creates the shortcuts. Nothing is downloaded to install the toolbox. |
| Elevation: line 31 `if not "%1"=="am_admin" (powershell start -verb runas '%0' am_admin & exit /b)`. Without the marker it relaunches itself through UAC with `am_admin`. | Same pattern: `Toolbox.cmd` without `am_admin` relaunches itself through `Start-Process -Verb RunAs` with `am_admin`, then runs `Toolbox.ps1` (which checks again that it is admin). Extra arguments pass through, for example `Toolbox.cmd -Action defender-status`. |
| Shortcut: Desktop only (Default user profile). | Start menu (`ProgramData\...\Start Menu\Programs\Tiny11 Toolbox.lnk`) and Public Desktop, target `cmd.exe /C "...\Toolbox.cmd"`. |
| The reference copy `D:\Ghost\run.ghost.cmd` is 1,276,112 bytes, SHA-256 `7951AD3E...98055`, version 1.9.1.59. | n/a |

## Ghost Toolbox (run.ghost.cmd 1.9.1.59) coverage

The reference was `run.ghost.cmd` (26k lines of batch, read as text only). Ghost downloads most items with a bundled `aria2c` from bit.ly, Google Docs, Dropbox, catbox and archive.org links, unpacks password-protected 7z archives, and elevates with `NSudoLG`. The Tiny11 Toolbox uses winget (community and msstore sources) and built-in Windows tools only.

| Ghost Toolbox item | Tiny11 Toolbox |
| --- | --- |
| [1] Action Center / Notifications / Cortana / Printer | `notifications-off/on`, `spooler-off/on` (Cortana is gone in 24H2+) |
| [2] Clear Event Viewer logs | `event-logs-clear` (keeps the Security log, asks for confirmation) |
| [3] Clear update cache / Delivery Optimization | `update-cache-clear` (services restarted, never disabled) |
| [4] Ghost Online Activator | **Left out**: unlicensed activation |
| [5] Hibernation / Fastboot / Sleep / SysMain | `hibernation-*`, `fast-startup-*`, `sysmain-*` |
| [6] Pagefile | `pagefile-auto`, `pagefile-fixed` |
| [7] Take Ownership menu | `take-ownership-add/remove` (warns about system folders) |
| [8] Stop Windows Updates until 2077 | **Left out** (update lock). `update-resume` undoes such pauses; the build option `gs-defer-feature-updates` defers feature updates safely |
| [9] Compact / LZX | `compactos-on/off/query` |
| [10] Store & Xbox Console Companion / UWP | `store-reinstall`, `inbox-apps-register`, Store apps through winget msstore |
| [11] Xbox Game Bar, [23] Game Pass | winget `msstore:9NZKPSTSNW4P`, `msstore:9MV0B5HZVK9Z` |
| [16] Visual C++ AIO, [17] DirectX | `vcredist-all` (2005-2022), `gaming-runtimes`, `Microsoft.DirectX` |
| [19] Microsoft Connect (Miracast) | `miracast-add` |
| [20] Clipboard & touch keyboard | `clipboard-history-on/off` |
| [22] Disk benchmark | CrystalDiskMark / CrystalDiskInfo through winget |
| [24] Ghost Personalize (themes, icons) | `dark-mode` / `light-mode` only. Ghost theme assets are not redistributed |
| [26] OneDrive, [28] Groove / Zune, [29] Phone Link | winget `Microsoft.OneDrive`, Media Player and Phone Link from msstore |
| [30] .NET Framework | `netfx3` and the .NET Desktop Runtime through winget |
| [31] Windows Recovery (WinRE) | `winre-status`, `winre-enable` |
| [32] Change Windows edition | **Left out**: edition switching relies on activation keys and tools |
| [33] Add users / Administrator | `add-user` (optional admin). The built-in Administrator stays disabled |
| [34] CMD color schemes | Left out (cosmetic) |
| [35] Standalone Windows Update / check updates | `update-scan` |
| [38] Sound mod | **Left out**: third-party audio driver mod binaries |
| [39] Gaming tweaks | `gaming-on/off` (Game Mode, GPU scheduling, power plan), `visual-performance` |
| [40] Game clients | Steam, GOG Galaxy, EA app, Epic, Ubisoft Connect, Battle.net through winget |
| [41] YouTube downloader | `yt-dlp.yt-dlp` through winget |
| [42] Options for Windows 11 | `context-menu-classic/default`, `copilot-*`, `spotlight-*` |
| [43] Windows Package Manager | Required. `store-reinstall` restores App Installer if it is missing |
| [51]-[59] Browsers, media players, archivers, converters, recording, editors, photo viewers and editors | Catalogue entries in `install-apps` |
| [52] Driver updater | **Left out**: driver-updater tools. Use Windows Update or vendor apps |
| hidden: `removedge` (Edge + WebView2) | **Left out** (WebView2 lock). Edge alone can be removed at build time with `edge-files` |
| hidden: `adminfilter`, `ghostmode`, ViVeTool flags, StartAllBack | **Left out**: weakens UAC, or third-party / undocumented feature flags |
| hidden: `reinstallapps`, `uwp` | `inbox-apps-register`, `store-reinstall` |
| hidden: `copilot`, `spotlight`, `timezone`, `unpause`, `winget`, `terminal` | `copilot-*`, `spotlight-*`, `timezone-sync`, `update-resume`, `install-apps` |
| Defender-related scripts | Toolbox only reads status (`defender-status`) and updates signatures (`defender-update`) |
