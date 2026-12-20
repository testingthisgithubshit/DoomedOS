<#
.SYNOPSIS
    @@TOOLBOX@@ - opt-in post-install tools for images built with @@PRODUCT@@.

.DESCRIPTION
    A clean, readable reimplementation of the useful parts of Ghost Spectre's "Ghost Toolbox".
    Nothing here runs by itself: every action is chosen from the menu (or passed with -Action) and logged to
    %ProgramData%\@@PRODUCT@@\Toolbox\toolbox.log. No binaries are bundled; apps are installed with winget from their
    publishers' official packages.

    Locked components are never touched: Microsoft Defender (and Windows Security, SmartScreen, Security Center),
    WebView2 and its updater, and the servicing stack / Windows Update. Actions that reduce security ask for
    confirmation and say what they change; each has an action that restores the Windows default.

.EXAMPLE
    Toolbox.ps1                       # interactive menu
    Toolbox.ps1 -Action defender-status
    Toolbox.ps1 -Action install-apps -Apps 7zip.7zip,VideoLAN.VLC
#>
[CmdletBinding()]
param(
    [string]$Action = '',
    [string[]]$Apps = @(),
    [switch]$Yes
)

# Keep strict mode off and avoid global ErrorActionPreference='Stop': stripped Windows images can omit optional
# modules/CIM properties, and a non-critical check must never crash or close the Toolbox window.
$ErrorActionPreference = 'Continue'
$LogDirectory = Join-Path $env:ProgramData '@@PRODUCT@@\Toolbox'
$LogFile = Join-Path $LogDirectory 'toolbox.log'

function Write-Log([string]$Message) {
    try {
        if (-not (Test-Path -LiteralPath $LogDirectory)) { New-Item -ItemType Directory -Path $LogDirectory -Force -ErrorAction SilentlyContinue | Out-Null }
        $line = (Get-Date -Format s) + ' ' + $Message
        Add-Content -LiteralPath $LogFile -Value $line -ErrorAction SilentlyContinue
    } catch { }
    Write-Host $Message
}

function Test-Administrator {
    try {
        $identity = [Security.Principal.WindowsIdentity]::GetCurrent()
        return (New-Object Security.Principal.WindowsPrincipal $identity).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
    } catch {
        return $false
    }
}

function Confirm-Risk([string]$What) {
    if ($Yes) { return $true }
    Write-Host ''
    Write-Host ('WARNING: ' + $What) -ForegroundColor Yellow
    $answer = Read-Host 'Type YES to continue'
    return $answer -ceq 'YES'
}

function Set-Dword([string]$Path, [string]$Name, [int]$Value) {
    if (-not (Test-Path -LiteralPath $Path)) { New-Item -Path $Path -Force | Out-Null }
    New-ItemProperty -LiteralPath $Path -Name $Name -PropertyType DWord -Value $Value -Force | Out-Null
    Write-Log ("Set $Path\$Name = $Value")
}

function Get-Winget {
    $command = Get-Command winget.exe -ErrorAction SilentlyContinue
    if (-not $command) {
        Write-Log 'winget (App Installer) is not available. Install "App Installer" from the Microsoft Store, or run store-reinstall first.'
        return $null
    }
    return $command.Source
}

# ---------------------------------------------------------------- actions
# Ids without a prefix come from the winget community source; 'msstore:' ids are Microsoft Store listings.
$Catalog = [ordered]@{
    '7zip.7zip'                           = 'Archives: 7-Zip'
    'M2Team.NanaZip'                      = 'Archives: NanaZip'
    'RARLab.WinRAR'                       = 'Archives: WinRAR'
    'Mozilla.Firefox'                     = 'Browser: Firefox'
    'Google.Chrome'                       = 'Browser: Google Chrome'
    'Brave.Brave'                         = 'Browser: Brave'
    'Microsoft.Edge'                      = 'Browser: Microsoft Edge'
    'VideoLAN.VLC'                        = 'Media: VLC media player'
    'clsid2.mpc-hc'                       = 'Media: MPC-HC'
    'HandBrake.HandBrake'                 = 'Media: HandBrake (video converter)'
    'OBSProject.OBSStudio'                = 'Media: OBS Studio (recording / streaming)'
    'Meltytech.Shotcut'                   = 'Media: Shotcut (video editor)'
    'yt-dlp.yt-dlp'                       = 'Media: yt-dlp (video downloader, command line)'
    'DuongDieuPhap.ImageGlass'            = 'Photos: ImageGlass (viewer)'
    'IrfanSkiljan.IrfanView'              = 'Photos: IrfanView (viewer)'
    'GIMP.GIMP'                           = 'Photos: GIMP (editor)'
    'dotPDN.PaintDotNet'                  = 'Photos: Paint.NET (editor)'
    'Valve.Steam'                         = 'Games: Steam'
    'GOG.Galaxy'                          = 'Games: GOG Galaxy'
    'ElectronicArts.EADesktop'            = 'Games: EA app'
    'EpicGames.EpicGamesLauncher'         = 'Games: Epic Games Launcher'
    'Ubisoft.Connect'                     = 'Games: Ubisoft Connect'
    'Blizzard.BattleNet'                  = 'Games: Battle.net'
    'msstore:9MV0B5HZVK9Z'                = 'Games: Xbox app (Game Pass)'
    'msstore:9NZKPSTSNW4P'                = 'Games: Xbox Game Bar'
    'Discord.Discord'                     = 'Chat: Discord'
    'CPUID.CPU-Z'                         = 'Tools: CPU-Z'
    'TechPowerUp.GPU-Z'                   = 'Tools: GPU-Z'
    'CrystalDewWorld.CrystalDiskMark'     = 'Tools: CrystalDiskMark (disk benchmark)'
    'CrystalDewWorld.CrystalDiskInfo'     = 'Tools: CrystalDiskInfo'
    'Notepad++.Notepad++'                 = 'Tools: Notepad++'
    'Microsoft.PowerShell'                = 'Tools: PowerShell 7'
    'Microsoft.WindowsTerminal'           = 'Tools: Windows Terminal'
    'Microsoft.OneDrive'                  = 'Apps: OneDrive'
    'msstore:9NMPJ99VJBWV'                = 'Apps: Phone Link'
    'msstore:9WZDNCRFHVN5'                = 'Apps: Calculator'
    'msstore:9MSMLRH6LZF3'                = 'Apps: Notepad'
    'msstore:9WZDNCRFJBH4'                = 'Apps: Photos'
    'msstore:9MZ95KL8MR0L'                = 'Apps: Snipping Tool'
    'msstore:9WZDNCRFJ3PT'                = 'Apps: Media Player'
    'Microsoft.VCRedist.2015+.x64'        = 'Runtime: Visual C++ 2015-2022 (x64)'
    'Microsoft.VCRedist.2015+.x86'        = 'Runtime: Visual C++ 2015-2022 (x86)'
    'Microsoft.VCRedist.2013.x64'         = 'Runtime: Visual C++ 2013 (x64)'
    'Microsoft.VCRedist.2013.x86'         = 'Runtime: Visual C++ 2013 (x86)'
    'Microsoft.VCRedist.2012.x64'         = 'Runtime: Visual C++ 2012 (x64)'
    'Microsoft.VCRedist.2012.x86'         = 'Runtime: Visual C++ 2012 (x86)'
    'Microsoft.VCRedist.2010.x64'         = 'Runtime: Visual C++ 2010 (x64)'
    'Microsoft.VCRedist.2010.x86'         = 'Runtime: Visual C++ 2010 (x86)'
    'Microsoft.VCRedist.2008.x64'         = 'Runtime: Visual C++ 2008 (x64)'
    'Microsoft.VCRedist.2008.x86'         = 'Runtime: Visual C++ 2008 (x86)'
    'Microsoft.VCRedist.2005.x64'         = 'Runtime: Visual C++ 2005 (x64)'
    'Microsoft.VCRedist.2005.x86'         = 'Runtime: Visual C++ 2005 (x86)'
    'Microsoft.DirectX'                   = 'Runtime: DirectX End-User Runtime'
    'Microsoft.DotNet.DesktopRuntime.8'   = 'Runtime: .NET Desktop Runtime 8'
}
# One-pick bundles, like Ghost Toolbox's AIO entries.
$Bundles = [ordered]@{
    'vcredist-all'     = @('Microsoft.VCRedist.2005.x86', 'Microsoft.VCRedist.2005.x64', 'Microsoft.VCRedist.2008.x86', 'Microsoft.VCRedist.2008.x64', 'Microsoft.VCRedist.2010.x86', 'Microsoft.VCRedist.2010.x64', 'Microsoft.VCRedist.2012.x86', 'Microsoft.VCRedist.2012.x64', 'Microsoft.VCRedist.2013.x86', 'Microsoft.VCRedist.2013.x64', 'Microsoft.VCRedist.2015+.x86', 'Microsoft.VCRedist.2015+.x64')
    'gaming-runtimes'  = @('Microsoft.VCRedist.2015+.x86', 'Microsoft.VCRedist.2015+.x64', 'Microsoft.DirectX', 'Microsoft.DotNet.DesktopRuntime.8')
    'store-inbox-apps' = @('msstore:9WZDNCRFHVN5', 'msstore:9MSMLRH6LZF3', 'msstore:9WZDNCRFJBH4', 'msstore:9MZ95KL8MR0L', 'msstore:9WZDNCRFJ3PT')
}

function Invoke-InstallApps([string[]]$Ids) {
    $winget = Get-Winget
    if (-not $winget) { return }
    if ($Ids.Count -eq 0) {
        $keys = @($Catalog.Keys)
        for ($i = 0; $i -lt $keys.Count; $i++) { Write-Host ('{0,2}) {1}  [{2}]' -f ($i + 1), $Catalog[$keys[$i]], $keys[$i]) }
        Write-Host ('Bundles: ' + (@($Bundles.Keys) -join ', '))
        $picked = Read-Host 'Numbers separated by commas (or a winget id)'
        $Ids = @()
        foreach ($part in $picked.Split(',')) {
            $part = $part.Trim()
            $n = 0
            if ([int]::TryParse($part, [ref]$n) -and $n -ge 1 -and $n -le $keys.Count) { $Ids += $keys[$n - 1] }
            elseif ($part -match '^[A-Za-z0-9][A-Za-z0-9.+_:-]*$') { $Ids += $part }
        }
    }
    $expanded = @()
    foreach ($id in $Ids) { if ($Bundles.Contains($id)) { $expanded += $Bundles[$id] } else { $expanded += $id } }
    foreach ($entry in $expanded) {
        $source = 'winget'
        $id = $entry
        if ($entry.StartsWith('msstore:')) { $source = 'msstore'; $id = $entry.Substring(8) }
        Write-Log "winget install $id (source $source)"
        & $winget install --id $id --exact --source $source --accept-package-agreements --accept-source-agreements --silent
        Write-Log ("winget exit code for " + $id + ": " + $LASTEXITCODE)
    }
}

function Invoke-StoreReinstall {
    Write-Log 'Reinstalling Microsoft Store (wsreset -i). This needs an internet connection.'
    Start-Process -FilePath 'wsreset.exe' -ArgumentList '-i' -Wait
    Write-Log 'Store reinstall requested; it finishes in the background. Check Start in a few minutes.'
}

function Show-DefenderStatus {
    if (Get-Command Get-MpComputerStatus -ErrorAction SilentlyContinue) {
        $status = Get-MpComputerStatus -ErrorAction SilentlyContinue
        if ($status) {
            $status | Select-Object AMServiceEnabled, AntivirusEnabled, RealTimeProtectionEnabled, IsTamperProtected,
                AntivirusSignatureVersion, AntivirusSignatureLastUpdated, AMProductVersion | Format-List | Out-Host
        } else {
            Write-Log 'Defender status could not be queried (service may still be starting).'
        }
    } else {
        Write-Log 'Get-MpComputerStatus cmdlet is not available in this session.'
    }
    $hvci = Get-CimInstance -Namespace root\Microsoft\Windows\DeviceGuard -ClassName Win32_DeviceGuard -ErrorAction SilentlyContinue
    if ($hvci -and $hvci.PSObject.Properties['SecurityServicesRunning']) {
        Write-Host ('Memory Integrity (HVCI) running: ' + ($hvci.SecurityServicesRunning -contains 2))
    }
}

function Update-Defender {
    Write-Log 'Updating Microsoft Defender signatures.'
    Update-MpSignature
    Write-Log ('Signature version: ' + (Get-MpComputerStatus).AntivirusSignatureVersion)
}

function Set-UacLevel([string]$Level) {
    $key = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System'
    if ($Level -eq 'never') {
        if (-not (Confirm-Risk 'UAC will stop prompting administrators. Any program you run as admin can change the system silently. EnableLUA stays on, so apps still run unelevated by default.')) { return }
        Set-Dword $key 'ConsentPromptBehaviorAdmin' 0
        Set-Dword $key 'PromptOnSecureDesktop' 0
    } else {
        Set-Dword $key 'ConsentPromptBehaviorAdmin' 5
        Set-Dword $key 'PromptOnSecureDesktop' 1
        Set-Dword $key 'EnableLUA' 1
    }
}

function Set-MemoryIntegrity([bool]$Enabled) {
    $key = 'HKLM:\SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity'
    if (-not $Enabled) {
        if (-not (Confirm-Risk 'Turning off Memory Integrity lets unsigned or vulnerable kernel drivers load. Only do this for a specific incompatible driver.')) { return }
        Set-Dword $key 'Enabled' 0
    } else { Set-Dword $key 'Enabled' 1 }
    Write-Log 'Restart Windows to apply the Memory Integrity change.'
}

function Set-Spooler([bool]$Enabled) {
    if ($Enabled) { Set-Service Spooler -StartupType Automatic; Start-Service Spooler }
    else { Stop-Service Spooler -Force -ErrorAction SilentlyContinue; Set-Service Spooler -StartupType Disabled }
    Write-Log ("Print Spooler enabled: $Enabled")
}

function Set-Hibernation([bool]$Enabled) {
    if ($Enabled) { & powercfg.exe /hibernate on } else { & powercfg.exe /hibernate off }
    Write-Log ("Hibernation enabled: $Enabled (exit $LASTEXITCODE)")
}

function Set-ClassicContextMenu([bool]$Enabled) {
    $key = 'HKCU:\Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}'
    if ($Enabled) { New-Item -Path "$key\InprocServer32" -Force | Out-Null; Set-ItemProperty -Path "$key\InprocServer32" -Name '(default)' -Value '' }
    else { Remove-Item -Path $key -Recurse -Force -ErrorAction SilentlyContinue }
    Write-Log ("Classic context menu: $Enabled (sign out or restart Explorer to apply)")
}

function Set-VisualEffects([string]$Mode) {
    $value = if ($Mode -eq 'performance') { 2 } else { 0 }
    Set-Dword 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects' 'VisualFXSetting' $value
    Write-Log 'Sign out to apply visual effect changes.'
}

function Invoke-Cleanup {
    Write-Log 'Cleaning temporary files and superseded components (the update base is not reset, so installed updates stay removable).'
    Get-ChildItem -LiteralPath $env:TEMP -Force -ErrorAction SilentlyContinue | Remove-Item -Recurse -Force -ErrorAction SilentlyContinue
    Get-ChildItem -LiteralPath (Join-Path $env:WINDIR 'Temp') -Force -ErrorAction SilentlyContinue | Remove-Item -Recurse -Force -ErrorAction SilentlyContinue
    & dism.exe /Online /Cleanup-Image /StartComponentCleanup
    Write-Log "DISM component cleanup exit code: $LASTEXITCODE"
}

function Invoke-Repair {
    Write-Log 'Running DISM /RestoreHealth and sfc /scannow.'
    & dism.exe /Online /Cleanup-Image /RestoreHealth
    & sfc.exe /scannow
}

function Enable-NetFx3 {
    Write-Log 'Enabling .NET Framework 3.5 from Windows Update.'
    & dism.exe /Online /Enable-Feature /FeatureName:NetFx3 /All /NoRestart
    Write-Log "DISM exit code: $LASTEXITCODE"
}

function Set-TelemetryTasks([bool]$Enabled) {
    $tasks = @(
        '\Microsoft\Windows\Application Experience\', '\Microsoft\Windows\Customer Experience Improvement Program\',
        '\Microsoft\Windows\Feedback\Siuf\', '\Microsoft\Windows\Autochk\'
    )
    foreach ($path in $tasks) {
        Get-ScheduledTask -TaskPath $path -ErrorAction SilentlyContinue | ForEach-Object {
            if ($Enabled) { $_ | Enable-ScheduledTask | Out-Null } else { $_ | Disable-ScheduledTask | Out-Null }
            Write-Log ("Task {0}{1} enabled: {2}" -f $_.TaskPath, $_.TaskName, $Enabled)
        }
    }
}

function Remove-ValueSafely([string]$Path, [string]$Name) {
    if (Get-ItemProperty -LiteralPath $Path -Name $Name -ErrorAction SilentlyContinue) {
        Remove-ItemProperty -LiteralPath $Path -Name $Name -Force
        Write-Log ("Removed $Path\$Name")
    }
}

function Set-Notifications([bool]$Enabled) {
    $key = 'HKCU:\Software\Policies\Microsoft\Windows\Explorer'
    if ($Enabled) { Remove-ValueSafely $key 'DisableNotificationCenter'; Set-Dword 'HKCU:\Software\Microsoft\Windows\CurrentVersion\PushNotifications' 'ToastEnabled' 1 }
    else { Set-Dword $key 'DisableNotificationCenter' 1; Set-Dword 'HKCU:\Software\Microsoft\Windows\CurrentVersion\PushNotifications' 'ToastEnabled' 0 }
    Write-Log 'Sign out to apply the notification change.'
}

function Clear-EventLogs {
    if (-not (Confirm-Risk 'This clears every event log except Security. You lose troubleshooting history; Security auditing is kept.')) { return }
    $count = 0
    foreach ($log in (& wevtutil.exe el)) {
        if ($log -eq 'Security') { continue }
        & wevtutil.exe cl "$log" 2>$null
        if ($LASTEXITCODE -eq 0) { $count++ }
    }
    Write-Log "Cleared $count event logs."
}

function Clear-UpdateCache {
    Write-Log 'Clearing the Windows Update download cache and Delivery Optimization cache. Services are restarted, never disabled.'
    foreach ($name in 'wuauserv', 'bits', 'dosvc') { Stop-Service -Name $name -Force -ErrorAction SilentlyContinue }
    $download = Join-Path $env:WINDIR 'SoftwareDistribution\Download'
    if (Test-Path -LiteralPath $download) { Get-ChildItem -LiteralPath $download -Force | Remove-Item -Recurse -Force -ErrorAction SilentlyContinue }
    foreach ($name in 'bits', 'wuauserv', 'dosvc') { Start-Service -Name $name -ErrorAction SilentlyContinue }
    if (Get-Command Delete-DeliveryOptimizationCache -ErrorAction SilentlyContinue) { Delete-DeliveryOptimizationCache -Force }
    Write-Log 'Update caches cleared. Windows Update downloads what it needs again on the next scan.'
}

function Set-FastStartup([bool]$Enabled) {
    Set-Dword 'HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager\Power' 'HiberbootEnabled' ([int]$Enabled)
}

function Set-SysMain([bool]$Enabled) {
    if ($Enabled) { Set-Service SysMain -StartupType Automatic; Start-Service SysMain -ErrorAction SilentlyContinue }
    else { Stop-Service SysMain -Force -ErrorAction SilentlyContinue; Set-Service SysMain -StartupType Disabled }
    Write-Log ("SysMain (Superfetch) enabled: $Enabled")
}

function Set-Pagefile([string]$Mode) {
    $system = Get-CimInstance Win32_ComputerSystem
    if ($Mode -eq 'auto') {
        Set-CimInstance -InputObject $system -Property @{ AutomaticManagedPagefile = $true }
        Write-Log 'Page file: managed by Windows. Restart to apply.'
        return
    }
    $size = 0
    if (-not [int]::TryParse((Read-Host 'Fixed page file size in MB for C: (for example 8192)'), [ref]$size) -or $size -lt 1024) { Write-Log 'Cancelled: size must be at least 1024 MB.'; return }
    Set-CimInstance -InputObject $system -Property @{ AutomaticManagedPagefile = $false }
    $setting = Get-CimInstance Win32_PageFileSetting -ErrorAction SilentlyContinue | Where-Object { $_.Name -like 'C:*' }
    if (-not $setting) { $setting = New-CimInstance -ClassName Win32_PageFileSetting -Property @{ Name = 'C:\pagefile.sys' } }
    Set-CimInstance -InputObject $setting -Property @{ InitialSize = [uint32]$size; MaximumSize = [uint32]$size }
    Write-Log "Page file: fixed $size MB on C:. Restart to apply."
}

function Set-TakeOwnershipMenu([bool]$Enabled) {
    $roots = 'Registry::HKEY_CLASSES_ROOT\*\shell\TakeOwnership', 'Registry::HKEY_CLASSES_ROOT\Directory\shell\TakeOwnership'
    if (-not $Enabled) { foreach ($root in $roots) { Remove-Item -LiteralPath $root -Recurse -Force -ErrorAction SilentlyContinue }; Write-Log 'Take Ownership menu removed.'; return }
    Write-Host 'Do not use Take Ownership on Windows, Program Files or WindowsApps folders: it can break updates and apps.' -ForegroundColor Yellow
    $file = 'cmd.exe /c takeown /f "%1" && icacls "%1" /grant *S-1-5-32-544:F'
    $folder = 'cmd.exe /c takeown /f "%1" /r /d y && icacls "%1" /grant *S-1-5-32-544:F /t /c'
    foreach ($pair in @(@($roots[0], $file), @($roots[1], $folder))) {
        New-Item -Path ($pair[0] + '\command') -Force | Out-Null
        Set-ItemProperty -LiteralPath $pair[0] -Name '(default)' -Value 'Take Ownership'
        Set-ItemProperty -LiteralPath $pair[0] -Name 'HasLUAShield' -Value ''
        Set-ItemProperty -LiteralPath $pair[0] -Name 'NoWorkingDirectory' -Value ''
        Set-ItemProperty -LiteralPath ($pair[0] + '\command') -Name '(default)' -Value $pair[1]
        Set-ItemProperty -LiteralPath ($pair[0] + '\command') -Name 'IsolatedCommand' -Value $pair[1]
    }
    Write-Log 'Take Ownership added to the right-click menu (Show more options on Windows 11).'
}

function Set-CompactOS([string]$Mode) {
    & compact.exe ('/compactos:' + $Mode)
    Write-Log ("compact /compactos:$Mode exit code: $LASTEXITCODE")
}

function Add-Miracast {
    Write-Log 'Adding the Wireless Display (Miracast receiver / Connect) capability from Windows Update.'
    Add-WindowsCapability -Online -Name 'App.WirelessDisplay.Connect~~~~0.0.1.0' | Out-Null
    Write-Log 'Wireless Display added.'
}

function Set-ClipboardHistory([bool]$Enabled) { Set-Dword 'HKCU:\Software\Microsoft\Clipboard' 'EnableClipboardHistory' ([int]$Enabled) }

function Set-DarkMode([bool]$Enabled) {
    $key = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize'
    $light = [int](-not $Enabled)
    Set-Dword $key 'AppsUseLightTheme' $light
    Set-Dword $key 'SystemUsesLightTheme' $light
}

function Set-Copilot([bool]$Enabled) {
    $key = 'HKCU:\Software\Policies\Microsoft\Windows\WindowsCopilot'
    if ($Enabled) { Remove-ValueSafely $key 'TurnOffWindowsCopilot' } else { Set-Dword $key 'TurnOffWindowsCopilot' 1 }
}

function Set-Spotlight([bool]$Enabled) {
    $key = 'HKCU:\Software\Policies\Microsoft\Windows\CloudContent'
    if ($Enabled) { Remove-ValueSafely $key 'DisableWindowsSpotlightFeatures' } else { Set-Dword $key 'DisableWindowsSpotlightFeatures' 1 }
}

function Show-WinRE { & reagentc.exe /info }

function Enable-WinRE {
    & reagentc.exe /enable
    Write-Log "reagentc /enable exit code: $LASTEXITCODE"
}

function Add-LocalAccount {
    $name = Read-Host 'New local user name'
    if ([string]::IsNullOrWhiteSpace($name)) { return }
    $password = Read-Host 'Password (leave empty for none)' -AsSecureString
    if ($password.Length -gt 0) { New-LocalUser -Name $name -Password $password -PasswordNeverExpires | Out-Null }
    else { New-LocalUser -Name $name -NoPassword | Out-Null }
    Add-LocalGroupMember -SID 'S-1-5-32-545' -Member $name
    if ((Read-Host 'Make this user an administrator? (y/N)') -eq 'y') { Add-LocalGroupMember -SID 'S-1-5-32-544' -Member $name }
    Write-Log "Local user $name created. The built-in Administrator account is left disabled."
}

function Start-UpdateScan {
    Write-Log 'Starting a Windows Update scan and opening Windows Update settings.'
    Start-Process -FilePath 'UsoClient.exe' -ArgumentList 'StartInteractiveScan' -ErrorAction SilentlyContinue
    Start-Process 'ms-settings:windowsupdate'
}

function Resume-WindowsUpdate {
    $ux = 'HKLM:\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings'
    foreach ($name in 'PauseUpdatesExpiryTime', 'PauseFeatureUpdatesStartTime', 'PauseFeatureUpdatesEndTime', 'PauseQualityUpdatesStartTime', 'PauseQualityUpdatesEndTime', 'PauseUpdatesStartTime') { Remove-ValueSafely $ux $name }
    Remove-ValueSafely 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU' 'NoAutoUpdate'
    Remove-ValueSafely 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate' 'DisableWindowsUpdateAccess'
    Write-Log 'Windows Update pauses and "off" policies removed (undoes tools that pause updates for years).'
}

function Set-GamingTweaks([bool]$Enabled) {
    if ($Enabled) {
        Set-Dword 'HKCU:\Software\Microsoft\GameBar' 'AutoGameModeEnabled' 1
        Set-Dword 'HKLM:\SYSTEM\CurrentControlSet\Control\GraphicsDrivers' 'HwSchMode' 2
        & powercfg.exe /setactive 8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c
        Write-Log 'Game Mode on, hardware-accelerated GPU scheduling on, High performance power plan. Restart to apply GPU scheduling.'
    } else {
        Remove-ValueSafely 'HKLM:\SYSTEM\CurrentControlSet\Control\GraphicsDrivers' 'HwSchMode'
        & powercfg.exe /setactive 381b4222-f694-41f0-9685-ff5bb260df2e
        Write-Log 'GPU scheduling back to the driver default, Balanced power plan. Game Mode left on (Windows default).'
    }
}

function Register-InboxApps {
    Write-Log 'Re-registering installed and provisioned apps for this user (fixes missing or broken inbox apps).'
    Get-AppxPackage -AllUsers | Where-Object { $_.InstallLocation -and (Test-Path -LiteralPath (Join-Path $_.InstallLocation 'AppxManifest.xml')) } | ForEach-Object {
        try { Add-AppxPackage -DisableDevelopmentMode -Register (Join-Path $_.InstallLocation 'AppxManifest.xml') -ErrorAction Stop } catch { Write-Log ('Skipped ' + $_.Exception.Message) }
    }
    Write-Log 'Done.'
}

function Sync-TimeZone {
    Write-Host ('Current time zone: ' + (& tzutil.exe /g))
    $zone = Read-Host 'New time zone id (for example India Standard Time), or Enter to keep'
    if (-not [string]::IsNullOrWhiteSpace($zone)) { & tzutil.exe /s $zone; Write-Log "Time zone set to $zone (exit $LASTEXITCODE)" }
    Start-Service w32time -ErrorAction SilentlyContinue
    & w32tm.exe /resync /force
    Write-Log "Clock resync exit code: $LASTEXITCODE"
}

function Show-MemoryStatus {
    $os = Get-CimInstance Win32_OperatingSystem -ErrorAction SilentlyContinue
    if ($os) {
        $totalMB = [math]::Round($os.TotalVisibleMemorySize / 1024, 0)
        $freeMB = [math]::Round($os.FreePhysicalMemory / 1024, 0)
        $usedMB = $totalMB - $freeMB
        Write-Host ''
        Write-Host ('RAM: {0} MB used / {1} MB total ({2:N2} GB used, {3} MB free)' -f $usedMB, $totalMB, ($usedMB / 1024.0), $freeMB) -ForegroundColor Cyan
    } else {
        Write-Log 'Could not query Win32_OperatingSystem memory counters.'
    }
    if (Get-Command Get-MMAgent -ErrorAction SilentlyContinue) {
        $mm = Get-MMAgent -ErrorAction SilentlyContinue
        if ($mm) {
            Write-Host ('Memory Compression: {0}  |  Page Combining: {1}  |  Application PreLaunch: {2}' -f $mm.MemoryCompression, $mm.PageCombining, $mm.ApplicationPreLaunch)
        }
    }
    $sysmain = Get-Service -Name SysMain -ErrorAction SilentlyContinue
    if ($sysmain) { Write-Host ('SysMain (Superfetch): {0} (StartType: {1})' -f $sysmain.Status, $sysmain.StartType) }
    $svchost = Get-ItemProperty -LiteralPath 'HKLM:\SYSTEM\CurrentControlSet\Control' -Name 'SvcHostSplitThresholdInKB' -ErrorAction SilentlyContinue
    if ($svchost -and $svchost.PSObject.Properties['SvcHostSplitThresholdInKB']) {
        Write-Host ('SvcHost split threshold: {0} KB ({1:N0} GB)' -f $svchost.SvcHostSplitThresholdInKB, ($svchost.SvcHostSplitThresholdInKB / 1048576.0))
    }
    Write-Host ''
    Write-Host 'Top 15 processes by Working Set (RAM):' -ForegroundColor DarkCyan
    Get-Process -ErrorAction SilentlyContinue | Sort-Object WorkingSet64 -Descending | Select-Object -First 15 |
        ForEach-Object { '{0,-30} {1,7} MB  (PID {2})' -f $_.ProcessName, [math]::Round($_.WorkingSet64 / 1MB, 1), $_.Id } |
        Out-Host
}

function Set-MemoryCompression([bool]$Enabled) {
    if (-not (Get-Command Disable-MMAgent -ErrorAction SilentlyContinue)) {
        Write-Log 'MMAgent cmdlets are not available on this edition.'
        return
    }
    if ($Enabled) {
        Enable-MMAgent -MemoryCompression -ErrorAction Stop
        Write-Log 'Memory Compression: on (restart to take full effect).'
    } else {
        Disable-MMAgent -MemoryCompression -ErrorAction Stop
        Write-Log 'Memory Compression: off (restart to take full effect).'
    }
}

function Apply-LowRamTweaks {
    Write-Log 'Applying Low-RAM tweaks (Defender, WebView2 and Windows Update stay untouched).'
    Set-Dword 'HKLM:\SYSTEM\CurrentControlSet\Control' 'SvcHostSplitThresholdInKB' 67108864
    Set-Dword 'HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\PrefetchParameters' 'EnablePrefetcher' 0
    Set-Dword 'HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\PrefetchParameters' 'EnableSuperfetch' 0
    Set-Dword 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\AppPrivacy' 'LetAppsRunInBackground' 2
    Set-Dword 'HKCU:\Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications' 'GlobalUserDisabled' 1
    Set-Dword 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\DeliveryOptimization' 'DODownloadMode' 0
    Set-Dword 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize' 'EnableTransparency' 0
    if (Get-Command Disable-MMAgent -ErrorAction SilentlyContinue) {
        try {
            Disable-MMAgent -MemoryCompression -PageCombining -ApplicationPreLaunch -ErrorAction Stop
            Write-Log 'Disabled MMAgent MemoryCompression, PageCombining and ApplicationPreLaunch.'
        } catch {
            Write-Log ('MMAgent update skipped: ' + $_.Exception.Message)
        }
    }
    foreach ($svc in @('WerSvc', 'DusmSvc')) {
        $s = Get-Service -Name $svc -ErrorAction SilentlyContinue
        if ($s) {
            Stop-Service -Name $svc -Force -ErrorAction SilentlyContinue
            Set-Service -Name $svc -StartupType Disabled -ErrorAction SilentlyContinue
            Write-Log ("Disabled service: $svc")
        }
    }
    Write-Log 'Low-RAM tweaks applied. Restart Windows for SvcHost merging and MMAgent changes to take full effect.'
}

$Actions = [ordered]@{
    'install-apps'             = @{ Group = 'Apps'; Title = 'Install apps with winget (browsers, media, games, tools, runtimes, Store apps)'; Run = { Invoke-InstallApps $Apps } }
    'store-reinstall'          = @{ Group = 'Apps'; Title = 'Reinstall Microsoft Store'; Run = { Invoke-StoreReinstall } }
    'inbox-apps-register'      = @{ Group = 'Apps'; Title = 'Re-register inbox apps for this user (fix missing/broken apps)'; Run = { Register-InboxApps } }
    'miracast-add'             = @{ Group = 'Apps'; Title = 'Add Wireless Display (Miracast Connect)'; Run = { Add-Miracast } }
    'netfx3'                   = @{ Group = 'Apps'; Title = 'Enable .NET Framework 3.5'; Run = { Enable-NetFx3 } }
    'defender-status'          = @{ Group = 'Security'; Title = 'Show Microsoft Defender and Memory Integrity status'; Run = { Show-DefenderStatus } }
    'defender-update'          = @{ Group = 'Security'; Title = 'Update Microsoft Defender signatures now'; Run = { Update-Defender } }
    'winre-status'             = @{ Group = 'Security'; Title = 'Show Windows Recovery Environment status'; Run = { Show-WinRE } }
    'winre-enable'             = @{ Group = 'Security'; Title = 'Enable Windows Recovery Environment'; Run = { Enable-WinRE } }
    'add-user'                 = @{ Group = 'Security'; Title = 'Add a local user (optionally administrator)'; Run = { Add-LocalAccount } }
    'uac-never'                = @{ Group = 'Security'; Title = '[RISK] UAC: never prompt administrators'; Run = { Set-UacLevel 'never' } }
    'uac-default'              = @{ Group = 'Security'; Title = 'UAC: Windows default'; Run = { Set-UacLevel 'default' } }
    'memory-integrity-off'     = @{ Group = 'Security'; Title = '[RISK] Memory Integrity: off'; Run = { Set-MemoryIntegrity $false } }
    'memory-integrity-on'      = @{ Group = 'Security'; Title = 'Memory Integrity: on (default on supported PCs)'; Run = { Set-MemoryIntegrity $true } }
    'update-scan'              = @{ Group = 'Updates'; Title = 'Check for Windows updates now'; Run = { Start-UpdateScan } }
    'update-resume'            = @{ Group = 'Updates'; Title = 'Resume Windows Update (remove pauses and off policies)'; Run = { Resume-WindowsUpdate } }
    'update-cache-clear'       = @{ Group = 'Updates'; Title = 'Clear update download and Delivery Optimization caches'; Run = { Clear-UpdateCache } }
    'cleanup'                  = @{ Group = 'Maintenance'; Title = 'Clean temp files and superseded components (keeps servicing)'; Run = { Invoke-Cleanup } }
    'repair'                   = @{ Group = 'Maintenance'; Title = 'Repair Windows (DISM RestoreHealth + sfc)'; Run = { Invoke-Repair } }
    'event-logs-clear'         = @{ Group = 'Maintenance'; Title = 'Clear event logs (Security log kept)'; Run = { Clear-EventLogs } }
    'compactos-on'             = @{ Group = 'Maintenance'; Title = 'CompactOS: compress Windows files (saves space)'; Run = { Set-CompactOS 'always' } }
    'compactos-off'            = @{ Group = 'Maintenance'; Title = 'CompactOS: off'; Run = { Set-CompactOS 'never' } }
    'compactos-query'          = @{ Group = 'Maintenance'; Title = 'CompactOS: show state'; Run = { Set-CompactOS 'query' } }
    'timezone-sync'            = @{ Group = 'Maintenance'; Title = 'Set time zone and resync the clock'; Run = { Sync-TimeZone } }
    'context-menu-classic'     = @{ Group = 'Shell'; Title = 'Classic right-click menu: on'; Run = { Set-ClassicContextMenu $true } }
    'context-menu-default'     = @{ Group = 'Shell'; Title = 'Classic right-click menu: off (Windows default)'; Run = { Set-ClassicContextMenu $false } }
    'take-ownership-add'       = @{ Group = 'Shell'; Title = 'Take Ownership right-click entry: add'; Run = { Set-TakeOwnershipMenu $true } }
    'take-ownership-remove'    = @{ Group = 'Shell'; Title = 'Take Ownership right-click entry: remove'; Run = { Set-TakeOwnershipMenu $false } }
    'notifications-off'        = @{ Group = 'Shell'; Title = 'Notification center and toasts: off'; Run = { Set-Notifications $false } }
    'notifications-on'         = @{ Group = 'Shell'; Title = 'Notification center and toasts: on (default)'; Run = { Set-Notifications $true } }
    'copilot-off'              = @{ Group = 'Shell'; Title = 'Copilot: off for this user'; Run = { Set-Copilot $false } }
    'copilot-on'               = @{ Group = 'Shell'; Title = 'Copilot: allowed (default)'; Run = { Set-Copilot $true } }
    'spotlight-off'            = @{ Group = 'Shell'; Title = 'Windows Spotlight: off'; Run = { Set-Spotlight $false } }
    'spotlight-on'             = @{ Group = 'Shell'; Title = 'Windows Spotlight: allowed (default)'; Run = { Set-Spotlight $true } }
    'dark-mode'                = @{ Group = 'Shell'; Title = 'Dark mode'; Run = { Set-DarkMode $true } }
    'light-mode'               = @{ Group = 'Shell'; Title = 'Light mode (default)'; Run = { Set-DarkMode $false } }
    'clipboard-history-on'     = @{ Group = 'Shell'; Title = 'Clipboard history: on'; Run = { Set-ClipboardHistory $true } }
    'clipboard-history-off'    = @{ Group = 'Shell'; Title = 'Clipboard history: off (default)'; Run = { Set-ClipboardHistory $false } }
    'ram-status'               = @{ Group = 'Performance'; Title = 'Memory / RAM status and top 15 processes'; Run = { Show-MemoryStatus } }
    'low-ram-apply'            = @{ Group = 'Performance'; Title = 'Apply Low-RAM tweaks (SvcHost merge, MMAgent, background apps off)'; Run = { Apply-LowRamTweaks } }
    'memory-compression-off'   = @{ Group = 'Performance'; Title = 'Memory Compression: off'; Run = { Set-MemoryCompression $false } }
    'memory-compression-on'    = @{ Group = 'Performance'; Title = 'Memory Compression: on (default)'; Run = { Set-MemoryCompression $true } }
    'visual-performance'       = @{ Group = 'Performance'; Title = 'Visual effects: best performance'; Run = { Set-VisualEffects 'performance' } }
    'visual-default'           = @{ Group = 'Performance'; Title = 'Visual effects: let Windows choose (default)'; Run = { Set-VisualEffects 'default' } }
    'gaming-on'                = @{ Group = 'Performance'; Title = 'Gaming: Game Mode, GPU scheduling, High performance plan'; Run = { Set-GamingTweaks $true } }
    'gaming-off'               = @{ Group = 'Performance'; Title = 'Gaming tweaks: back to defaults'; Run = { Set-GamingTweaks $false } }
    'hibernation-off'          = @{ Group = 'Performance'; Title = 'Hibernation and Fast Startup: off'; Run = { Set-Hibernation $false } }
    'hibernation-on'           = @{ Group = 'Performance'; Title = 'Hibernation and Fast Startup: on (default)'; Run = { Set-Hibernation $true } }
    'fast-startup-off'         = @{ Group = 'Performance'; Title = 'Fast Startup only: off'; Run = { Set-FastStartup $false } }
    'fast-startup-on'          = @{ Group = 'Performance'; Title = 'Fast Startup only: on (default)'; Run = { Set-FastStartup $true } }
    'sysmain-off'              = @{ Group = 'Performance'; Title = 'SysMain (Superfetch): off'; Run = { Set-SysMain $false } }
    'sysmain-on'               = @{ Group = 'Performance'; Title = 'SysMain (Superfetch): on (default)'; Run = { Set-SysMain $true } }
    'pagefile-auto'            = @{ Group = 'Performance'; Title = 'Page file: managed by Windows (default)'; Run = { Set-Pagefile 'auto' } }
    'pagefile-fixed'           = @{ Group = 'Performance'; Title = 'Page file: fixed size on C:'; Run = { Set-Pagefile 'fixed' } }
    'telemetry-tasks-off'      = @{ Group = 'Privacy'; Title = 'Telemetry/CEIP scheduled tasks: off'; Run = { Set-TelemetryTasks $false } }
    'telemetry-tasks-on'       = @{ Group = 'Privacy'; Title = 'Telemetry/CEIP scheduled tasks: on (default)'; Run = { Set-TelemetryTasks $true } }
    'spooler-off'              = @{ Group = 'Privacy'; Title = 'Print Spooler: off (breaks printing and Print to PDF)'; Run = { Set-Spooler $false } }
    'spooler-on'               = @{ Group = 'Privacy'; Title = 'Print Spooler: on (default)'; Run = { Set-Spooler $true } }
}

function Invoke-ToolboxAction([string]$Name) {
    if (-not $Actions.Contains($Name)) { throw "Unknown action '$Name'. Run without -Action to see the menu." }
    Write-Log ("Action: $Name")
    try {
        & $Actions[$Name].Run
    } catch {
        Write-Log ("Action $Name failed: " + $_.Exception.Message)
    }
}

try {
    if (-not (Test-Administrator)) {
        Write-Host 'Run the @@TOOLBOX@@ as administrator (right-click Toolbox.cmd -> Run as administrator).' -ForegroundColor Red
        if (-not $Action) { Read-Host 'Press Enter to exit' | Out-Null }
        exit 1
    }

    if ($Action) {
        Invoke-ToolboxAction $Action
        exit 0
    }

    $names = @($Actions.Keys)
    while ($true) {
        try {
            Write-Host ''
            Write-Host '@@TOOLBOX@@  (Defender, WebView2 and Windows Update are locked and never changed here)' -ForegroundColor Cyan
            $group = ''
            for ($i = 0; $i -lt $names.Count; $i++) {
                if ($Actions[$names[$i]].Group -ne $group) { $group = $Actions[$names[$i]].Group; Write-Host ('-- ' + $group) -ForegroundColor DarkCyan }
                Write-Host ('{0,2}) {1}' -f ($i + 1), $Actions[$names[$i]].Title)
            }
            Write-Host ' 0) Exit'
            $choice = Read-Host 'Choose'
            if ($null -eq $choice) { break }
            $number = 0
            if (-not [int]::TryParse($choice.Trim(), [ref]$number)) { continue }
            if ($number -eq 0) { break }
            if ($number -ge 1 -and $number -le $names.Count) { Invoke-ToolboxAction $names[$number - 1] }
        } catch {
            Write-Log ('Menu error: ' + $_.Exception.Message)
            Read-Host 'Press Enter to continue' | Out-Null
        }
    }
} catch {
    Write-Host ('Fatal Toolbox error: ' + $_.Exception.Message) -ForegroundColor Red
    if (-not $Action) { Read-Host 'Press Enter to exit' | Out-Null }
    exit 1
}
