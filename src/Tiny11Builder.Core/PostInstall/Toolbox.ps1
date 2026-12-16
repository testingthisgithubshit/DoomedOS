<#
.SYNOPSIS
    Tiny11 Toolbox - opt-in post-install tools for images built with tiny11builder-fork.

.DESCRIPTION
    A clean, readable reimplementation of the useful parts of Ghost Spectre's "Ghost Toolbox".
    Nothing here runs by itself: every action is chosen from the menu (or passed with -Action) and logged to
    %ProgramData%\Tiny11Toolbox\toolbox.log. No binaries are bundled; apps are installed with winget from their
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

Set-StrictMode -Version 2.0
$ErrorActionPreference = 'Stop'
$LogDirectory = Join-Path $env:ProgramData 'Tiny11Toolbox'
$LogFile = Join-Path $LogDirectory 'toolbox.log'

function Write-Log([string]$Message) {
    if (-not (Test-Path -LiteralPath $LogDirectory)) { New-Item -ItemType Directory -Path $LogDirectory -Force | Out-Null }
    $line = (Get-Date -Format s) + ' ' + $Message
    Add-Content -LiteralPath $LogFile -Value $line
    Write-Host $Message
}

function Test-Administrator {
    $identity = [Security.Principal.WindowsIdentity]::GetCurrent()
    return (New-Object Security.Principal.WindowsPrincipal $identity).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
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
$Catalog = [ordered]@{
    '7zip.7zip'                     = '7-Zip'
    'CPUID.CPU-Z'                   = 'CPU-Z'
    'TechPowerUp.GPU-Z'             = 'GPU-Z'
    'Notepad++.Notepad++'           = 'Notepad++'
    'VideoLAN.VLC'                  = 'VLC media player'
    'Mozilla.Firefox'               = 'Firefox'
    'Google.Chrome'                 = 'Google Chrome'
    'Microsoft.Edge'                = 'Microsoft Edge'
    'Microsoft.PowerShell'          = 'PowerShell 7'
    'Microsoft.WindowsTerminal'     = 'Windows Terminal'
    'Microsoft.VCRedist.2015+.x64'  = 'Visual C++ 2015-2022 (x64)'
    'Microsoft.VCRedist.2015+.x86'  = 'Visual C++ 2015-2022 (x86)'
    'Microsoft.DirectX'             = 'DirectX End-User Runtime'
    'Microsoft.DotNet.DesktopRuntime.8' = '.NET Desktop Runtime 8'
    'Valve.Steam'                   = 'Steam'
    'OBSProject.OBSStudio'          = 'OBS Studio'
    'Discord.Discord'               = 'Discord'
}

function Invoke-InstallApps([string[]]$Ids) {
    $winget = Get-Winget
    if (-not $winget) { return }
    if ($Ids.Count -eq 0) {
        $keys = @($Catalog.Keys)
        for ($i = 0; $i -lt $keys.Count; $i++) { Write-Host ('{0,2}) {1}  [{2}]' -f ($i + 1), $Catalog[$keys[$i]], $keys[$i]) }
        $picked = Read-Host 'Numbers separated by commas (or a winget id)'
        $Ids = @()
        foreach ($part in $picked.Split(',')) {
            $part = $part.Trim()
            $n = 0
            if ([int]::TryParse($part, [ref]$n) -and $n -ge 1 -and $n -le $keys.Count) { $Ids += $keys[$n - 1] }
            elseif ($part -match '^[A-Za-z0-9][A-Za-z0-9.+_-]*$') { $Ids += $part }
        }
    }
    foreach ($id in $Ids) {
        Write-Log "winget install $id"
        & $winget install --id $id --exact --source winget --accept-package-agreements --accept-source-agreements --silent
        Write-Log "winget exit code for ${id}: $LASTEXITCODE"
    }
}

function Invoke-StoreReinstall {
    Write-Log 'Reinstalling Microsoft Store (wsreset -i). This needs an internet connection.'
    Start-Process -FilePath 'wsreset.exe' -ArgumentList '-i' -Wait
    Write-Log 'Store reinstall requested; it finishes in the background. Check Start in a few minutes.'
}

function Show-DefenderStatus {
    $status = Get-MpComputerStatus
    $status | Select-Object AMServiceEnabled, AntivirusEnabled, RealTimeProtectionEnabled, IsTamperProtected,
        AntivirusSignatureVersion, AntivirusSignatureLastUpdated, AMProductVersion | Format-List | Out-Host
    $hvci = Get-CimInstance -Namespace root\Microsoft\Windows\DeviceGuard -ClassName Win32_DeviceGuard -ErrorAction SilentlyContinue
    if ($hvci) { Write-Host ('Memory Integrity (HVCI) running: ' + ($hvci.SecurityServicesRunning -contains 2)) }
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

$Actions = [ordered]@{
    'install-apps'           = @{ Title = 'Install apps with winget (7-Zip, CPU-Z, browsers, runtimes...)'; Run = { Invoke-InstallApps $Apps } }
    'store-reinstall'        = @{ Title = 'Reinstall Microsoft Store'; Run = { Invoke-StoreReinstall } }
    'defender-status'        = @{ Title = 'Show Microsoft Defender and Memory Integrity status'; Run = { Show-DefenderStatus } }
    'defender-update'        = @{ Title = 'Update Microsoft Defender signatures now'; Run = { Update-Defender } }
    'cleanup'                = @{ Title = 'Clean temp files and superseded components (safe, keeps servicing)'; Run = { Invoke-Cleanup } }
    'repair'                 = @{ Title = 'Repair Windows (DISM RestoreHealth + sfc)'; Run = { Invoke-Repair } }
    'netfx3'                 = @{ Title = 'Enable .NET Framework 3.5'; Run = { Enable-NetFx3 } }
    'context-menu-classic'   = @{ Title = 'Classic right-click menu: on'; Run = { Set-ClassicContextMenu $true } }
    'context-menu-default'   = @{ Title = 'Classic right-click menu: off (Windows default)'; Run = { Set-ClassicContextMenu $false } }
    'visual-performance'     = @{ Title = 'Visual effects: best performance'; Run = { Set-VisualEffects 'performance' } }
    'visual-default'         = @{ Title = 'Visual effects: let Windows choose (default)'; Run = { Set-VisualEffects 'default' } }
    'hibernation-off'        = @{ Title = 'Hibernation and Fast Startup: off'; Run = { Set-Hibernation $false } }
    'hibernation-on'         = @{ Title = 'Hibernation and Fast Startup: on (default)'; Run = { Set-Hibernation $true } }
    'telemetry-tasks-off'    = @{ Title = 'Telemetry/CEIP scheduled tasks: off'; Run = { Set-TelemetryTasks $false } }
    'telemetry-tasks-on'     = @{ Title = 'Telemetry/CEIP scheduled tasks: on (default)'; Run = { Set-TelemetryTasks $true } }
    'spooler-off'            = @{ Title = 'Print Spooler: off (breaks printing and Print to PDF)'; Run = { Set-Spooler $false } }
    'spooler-on'             = @{ Title = 'Print Spooler: on (default)'; Run = { Set-Spooler $true } }
    'uac-never'              = @{ Title = '[RISK] UAC: never prompt administrators'; Run = { Set-UacLevel 'never' } }
    'uac-default'            = @{ Title = 'UAC: Windows default'; Run = { Set-UacLevel 'default' } }
    'memory-integrity-off'   = @{ Title = '[RISK] Memory Integrity: off'; Run = { Set-MemoryIntegrity $false } }
    'memory-integrity-on'    = @{ Title = 'Memory Integrity: on (default on supported PCs)'; Run = { Set-MemoryIntegrity $true } }
}

function Invoke-ToolboxAction([string]$Name) {
    if (-not $Actions.Contains($Name)) { throw "Unknown action '$Name'. Run without -Action to see the menu." }
    Write-Log ("Action: $Name")
    try { & $Actions[$Name].Run } catch { Write-Log ("Action $Name failed: " + $_.Exception.Message) }
}

if (-not (Test-Administrator)) {
    Write-Host 'Run the Tiny11 Toolbox as administrator.' -ForegroundColor Red
    exit 1
}

if ($Action) { Invoke-ToolboxAction $Action; exit 0 }

$names = @($Actions.Keys)
while ($true) {
    Write-Host ''
    Write-Host 'Tiny11 Toolbox  (Defender, WebView2 and Windows Update are locked and never changed here)' -ForegroundColor Cyan
    for ($i = 0; $i -lt $names.Count; $i++) { Write-Host ('{0,2}) {1}' -f ($i + 1), $Actions[$names[$i]].Title) }
    Write-Host ' 0) Exit'
    $choice = Read-Host 'Choose'
    $number = 0
    if (-not [int]::TryParse($choice, [ref]$number)) { continue }
    if ($number -eq 0) { break }
    if ($number -ge 1 -and $number -le $names.Count) { Invoke-ToolboxAction $names[$number - 1] }
}
