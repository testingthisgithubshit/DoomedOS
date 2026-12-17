[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Exe,
    [Parameter(Mandatory)][string]$WindowProcess,
    [Parameter(Mandatory)][string]$OutputDirectory
)

# CI only: opens the GUI on the Choose changes, Ghost Spectre and Tiny11 Core steps with the Compact edition
# (/ui-test-step, honoured only when DOOMEDOS_UI_TEST=1) and saves a screenshot of each.

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -Namespace Capture -Name Native -MemberDefinition @'
[System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
public struct Rect { public int Left, Top, Right, Bottom; }
[System.Runtime.InteropServices.DllImport("user32.dll")] public static extern bool GetWindowRect(System.IntPtr window, out Rect rect);
[System.Runtime.InteropServices.DllImport("user32.dll")] public static extern bool SetForegroundWindow(System.IntPtr window);
[System.Runtime.InteropServices.DllImport("user32.dll")] public static extern bool ShowWindow(System.IntPtr window, int command);
'@

$env:DOOMEDOS_UI_TEST = '1'
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
foreach ($scale in '', '150') {
foreach ($step in 'welcome', 'image', 'choose', 'ghost', 'core', 'components', 'settings', 'review', 'build') {
    $arguments = @('/ui-test-step', $step)
    if ($scale) { $arguments += @('/ui-test-scale', $scale) }
    $suffix = if ($scale) { "-$scale" } else { '' }
    Get-Process -Name $WindowProcess -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 500
    $null = Start-Process -FilePath $Exe -ArgumentList $arguments -PassThru
    $clock = [Diagnostics.Stopwatch]::StartNew()
    $window = $null
    while (!$window -and $clock.Elapsed.TotalSeconds -lt 90) {
        $window = Get-Process -Name $WindowProcess -ErrorAction SilentlyContinue | Where-Object { $_.MainWindowHandle -ne 0 } | Select-Object -First 1
        if (!$window) { Start-Sleep -Milliseconds 50 }
    }
    if (!$window) { throw "ui-test-step $step : no main window" }
    Start-Sleep -Seconds 4
    $handle = (Get-Process -Id $window.Id).MainWindowHandle
    [void][Capture.Native]::ShowWindow($handle, 3)
    [void][Capture.Native]::SetForegroundWindow($handle)
    Start-Sleep -Seconds 2
    $rect = New-Object Capture.Native+Rect
    [void][Capture.Native]::GetWindowRect($handle, [ref]$rect)
    $width = [math]::Max(200, $rect.Right - $rect.Left); $height = [math]::Max(200, $rect.Bottom - $rect.Top)
    $bitmap = New-Object System.Drawing.Bitmap $width, $height
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.CopyFromScreen($rect.Left, $rect.Top, 0, 0, $bitmap.Size)
    $file = Join-Path $OutputDirectory "step-$step$suffix.png"
    $bitmap.Save($file, [System.Drawing.Imaging.ImageFormat]::Png)
    $graphics.Dispose(); $bitmap.Dispose()
    Write-Host "Screenshot: $file ($width x $height)"
    Get-Process -Name $WindowProcess -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
}
}
Remove-Item Env:\DOOMEDOS_UI_TEST
