[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Exe,
    [Parameter(Mandatory)][string]$WindowProcess,
    [int]$WarmRuns = 3,
    [string]$Label = 'launch',
    [string]$Screenshot = '',
    [string]$ExtractCache = '',
    [int]$TimeoutSeconds = 180
)

# Measures time from process start to the first visible top-level window (Process.MainWindowHandle only reports
# visible, unowned windows). The first run is "cold" (fresh folder, and for the old single-file build an empty
# extraction cache); the following runs are "warm". Optionally saves a screenshot of the main window.

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -Namespace Launch -Name Native -MemberDefinition @'
[System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
public struct Rect { public int Left, Top, Right, Bottom; }
[System.Runtime.InteropServices.DllImport("user32.dll")] public static extern bool GetWindowRect(System.IntPtr window, out Rect rect);
[System.Runtime.InteropServices.DllImport("user32.dll")] public static extern bool SetForegroundWindow(System.IntPtr window);
'@

function Stop-Launched {
    Get-Process -Name $WindowProcess, ([IO.Path]::GetFileNameWithoutExtension($Exe)) -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 500
}

function Measure-Once([bool]$Capture) {
    Stop-Launched
    $clock = [Diagnostics.Stopwatch]::StartNew()
    $launched = Start-Process -FilePath $Exe -PassThru
    $window = $null
    while (!$window -and $clock.Elapsed.TotalSeconds -lt $TimeoutSeconds) {
        $window = Get-Process -Name $WindowProcess -ErrorAction SilentlyContinue | Where-Object { $_.MainWindowHandle -ne 0 } | Select-Object -First 1
        if (!$window) { Start-Sleep -Milliseconds 20 }
    }
    $elapsed = [math]::Round($clock.Elapsed.TotalMilliseconds)
    if (!$window) {
        $state = if ($launched.HasExited) { "exited with code $($launched.ExitCode)" } else { 'still running' }
        $windowless = @(Get-Process -Name $WindowProcess -ErrorAction SilentlyContinue | ForEach-Object { "$($_.ProcessName) pid $($_.Id) title '$($_.MainWindowTitle)'" }) -join '; '
        Stop-Launched
        throw "$Label : no main window after $TimeoutSeconds s (launched process $state; matching processes: $windowless)"
    }
    if ($Capture -and $Screenshot) {
        Start-Sleep -Seconds 4
        $handle = (Get-Process -Id $window.Id).MainWindowHandle
        [void][Launch.Native]::SetForegroundWindow($handle)
        Start-Sleep -Milliseconds 800
        $rect = New-Object Launch.Native+Rect
        [void][Launch.Native]::GetWindowRect($handle, [ref]$rect)
        $width = [math]::Max(200, $rect.Right - $rect.Left); $height = [math]::Max(200, $rect.Bottom - $rect.Top)
        $bitmap = New-Object System.Drawing.Bitmap $width, $height
        $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
        $graphics.CopyFromScreen($rect.Left, $rect.Top, 0, 0, $bitmap.Size)
        $bitmap.Save($Screenshot, [System.Drawing.Imaging.ImageFormat]::Png)
        $graphics.Dispose(); $bitmap.Dispose()
        Write-Host "Screenshot: $Screenshot ($width x $height)"
    }
    Stop-Launched
    return $elapsed
}

if ($ExtractCache -and (Test-Path -LiteralPath $ExtractCache)) { Remove-Item -LiteralPath $ExtractCache -Recurse -Force }
$cold = Measure-Once $true
$warm = @(1..$WarmRuns | ForEach-Object { Measure-Once $false })
$median = ($warm | Sort-Object)[[math]::Floor($warm.Count / 2)]
$result = [pscustomobject]@{ Label = $Label; ColdMs = $cold; WarmMs = ($warm -join ','); WarmMedianMs = $median }
$result | Format-List | Out-String | Write-Output
if ($env:GITHUB_STEP_SUMMARY) {
    "| $Label | $cold ms | $median ms (runs: $($warm -join ', ')) |" | Out-File -FilePath $env:GITHUB_STEP_SUMMARY -Append -Encoding utf8
}
