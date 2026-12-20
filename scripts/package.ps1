[CmdletBinding()]
param(
    [ValidateSet('x64', 'arm64')]
    [string]$Architecture = 'x64',
    [string]$RestoreSource = ''
)

# Builds the release folder and zips it as <Product>-<version>-win-<arch>.zip:
#   <Product>.exe      <- the only file at the top level: a tiny native launcher (src\Launcher, static CRT)
#   lib\               <- <Product>.App.exe plus every .NET runtime / Windows App SDK / WinUI file (ReadyToRun)
#   extras\            <- README, NOTICE, docs, recipes and third-party licenses
# The product name is read from Branding.props, the version from the app project.

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
[xml]$branding = Get-Content -LiteralPath (Join-Path $root 'Branding.props') -Raw
$product = [string]($branding.Project.PropertyGroup | Where-Object { $_.ProductName } | Select-Object -First 1).ProductName
if ($product -notmatch '^[A-Za-z][A-Za-z0-9]{1,40}$') { throw "ProductName in Branding.props must be letters and digits: '$product'" }
$project = Join-Path $root 'src\Tiny11Builder.App\Tiny11Builder.App.csproj'
[xml]$projectXml = Get-Content -LiteralPath $project -Raw
$version = [string]($projectXml.Project.PropertyGroup | Where-Object { $_.Version } | Select-Object -First 1).Version
if ($version -notmatch '^\d+\.\d+\.\d+$') { throw "Unexpected version '$version'." }
$name = "$product-$version-win-$Architecture"
$launcherName = "$product.exe"
$appName = "$product.App.exe"
$releases = Join-Path $root 'artifacts\release'
$archive = Join-Path $releases "$name.zip"
foreach ($existing in @($archive, "$archive.sha256")) {
    if (Test-Path -LiteralPath $existing) { throw "Release already exists: $existing. Move it elsewhere before packaging this version again." }
}
$stage = Join-Path $root ('artifacts\package-' + [guid]::NewGuid().ToString('N'))
$layout = Join-Path $stage $name
$lib = Join-Path $layout 'lib'
$extras = Join-Path $layout 'extras'
$native = Join-Path $stage 'launcher'
New-Item -ItemType Directory -Path $lib, $extras, $native -Force | Out-Null

function Assert-Executable([string]$Path, [string]$Label) {
    $bytes = [IO.File]::ReadAllBytes($Path)
    $pe = [BitConverter]::ToInt32($bytes, 60)
    $expected = if ($Architecture -eq 'x64') { 0x8664 } else { 0xAA64 }
    if ([BitConverter]::ToUInt16($bytes, $pe + 4) -ne $expected) { throw "$Label has the wrong architecture." }
    & $script:mt -nologo "-inputresource:$Path;#1" "-out:$stage\check.manifest"
    if ($LASTEXITCODE -ne 0) { throw "Cannot extract the manifest of $Label." }
    [xml]$embedded = Get-Content -LiteralPath "$stage\check.manifest" -Raw
    $level = $embedded.SelectSingleNode("//*[local-name()='requestedExecutionLevel']")
    if (!$level -or $level.level -ne 'requireAdministrator' -or $level.uiAccess -ne 'false') { throw "$Label does not require administrator approval." }
}

try {
    $sdkBin = Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Windows Kits\10\bin'
    $script:mt = Get-ChildItem -LiteralPath $sdkBin -Directory |
        Where-Object { $_.Name -match '^\d+\.\d+\.\d+\.\d+$' } |
        Sort-Object { [version]$_.Name } -Descending |
        ForEach-Object { Join-Path $_.FullName 'x64\mt.exe' } |
        Where-Object { Test-Path $_ } | Select-Object -First 1
    if (!$script:mt) { throw 'Windows SDK mt.exe is required to verify the administrator manifests.' }

    # 1. The app: a normal (not single-file) self-contained ReadyToRun publish straight into lib\.
    $arguments = @('publish', $project, '-c', 'Release', '-r', "win-$Architecture", "-p:Platform=$Architecture",
        '-p:DebugType=None', '-p:DebugSymbols=false', '-p:PublishSingleFile=false', '-p:PublishReadyToRun=true', '-o', $lib, '--nologo')
    if ($RestoreSource) { $arguments += @("-p:RestoreSources=$RestoreSource", '-p:NuGetAudit=false') }
    & dotnet @arguments
    if ($LASTEXITCODE -ne 0) { throw "Publishing win-$Architecture failed." }
    $app = Join-Path $lib $appName
    if (!(Test-Path -LiteralPath $app)) { throw "$appName was not produced." }
    foreach ($required in @('hostfxr.dll', 'coreclr.dll', "$product.App.dll")) {
        if (!(Test-Path -LiteralPath (Join-Path $lib $required))) { throw "Expected runtime file not found in lib: $required" }
    }
    Assert-Executable $app $appName

    # 2. The launcher: plain C, static CRT, built with MSVC for the target architecture.
    $vswhere = Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio\Installer\vswhere.exe'
    $component = if ($Architecture -eq 'x64') { 'Microsoft.VisualStudio.Component.VC.Tools.x86.x64' } else { 'Microsoft.VisualStudio.Component.VC.Tools.ARM64' }
    $vs = & $vswhere -latest -products * -requires $component -property installationPath
    if (!$vs) { throw "Visual Studio C++ tools ($component) are required to build the launcher." }
    $vcvars = Join-Path $vs 'VC\Auxiliary\Build\vcvarsall.bat'
    $hostArch = if ($env:PROCESSOR_ARCHITECTURE -eq 'ARM64') { 'arm64' } else { 'x64' }
    $vcTarget = if ($hostArch -eq $Architecture) { $Architecture } else { $hostArch + '_' + $Architecture }
    $parts = $version.Split('.')
    $header = @(
        ('#define PRODUCT_NAME L"' + $product + '"'),
        ('#define PRODUCT_EXE L"' + $launcherName + '"'),
        ('#define PRODUCT_VERSION_STR L"' + $version + '"'),
        ('#define PRODUCT_VERSION_BIN ' + $parts[0] + ',' + $parts[1] + ',' + $parts[2] + ',0')
    ) -join [Environment]::NewLine
    [IO.File]::WriteAllText((Join-Path $native 'branding.h'), $header + [Environment]::NewLine, [Text.Encoding]::ASCII)
    $manifestText = (Get-Content -LiteralPath (Join-Path $root 'src\Launcher\launcher.manifest') -Raw).Replace('@@PRODUCT@@', $product)
    [IO.File]::WriteAllText((Join-Path $native 'launcher.manifest'), $manifestText, [Text.UTF8Encoding]::new($false))
    Copy-Item -LiteralPath (Join-Path $root 'src\Launcher\launcher.c'), (Join-Path $root 'src\Launcher\launcher.rc') -Destination $native
    $launcherOut = Join-Path $layout $launcherName
    $quote = [char]34
    $build = 'call ' + $quote + $vcvars + $quote + ' ' + $vcTarget + ' >nul && cd /d ' + $quote + $native + $quote + ' && ' +
        'rc /nologo /fo launcher.res launcher.rc && ' +
        'cl /nologo /O1 /W4 /WX /GS /guard:cf /MT /DUNICODE /D_UNICODE launcher.c launcher.res /Fe:' + $quote + $launcherOut + $quote + ' ' +
        '/link /SUBSYSTEM:WINDOWS /MANIFEST:EMBED /MANIFESTUAC:NO /MANIFESTINPUT:launcher.manifest /GUARD:CF /DYNAMICBASE /NXCOMPAT user32.lib shell32.lib'
    & cmd.exe /d /c $build
    if ($LASTEXITCODE -ne 0) { throw "Building the $Architecture launcher failed." }
    Get-ChildItem -LiteralPath $layout -Filter '*.obj' -File | Remove-Item
    Assert-Executable $launcherOut $launcherName

    # 2b. The native Win32 GUI Setup Boot Menu (injected into boot.wim when gs-setup-menu is selected).
    $setupMenuDir = Join-Path $stage 'setupmenu'
    New-Item -ItemType Directory -Path $setupMenuDir -Force | Out-Null
    Copy-Item -LiteralPath (Join-Path $native 'branding.h') -Destination $setupMenuDir
    Copy-Item -LiteralPath (Join-Path $root 'src\SetupMenu\setupmenu.c') -Destination $setupMenuDir
    $smManifest = (Get-Content -LiteralPath (Join-Path $root 'src\SetupMenu\setupmenu.manifest') -Raw).Replace('@@PRODUCT@@', $product)
    [IO.File]::WriteAllText((Join-Path $setupMenuDir 'setupmenu.manifest'), $smManifest, [Text.UTF8Encoding]::new($false))
    $setupMenuOut = Join-Path $lib "$product.SetupMenu.exe"
    $smBuild = 'call ' + $quote + $vcvars + $quote + ' ' + $vcTarget + ' >nul && cd /d ' + $quote + $setupMenuDir + $quote + ' && ' +
        'cl /nologo /O1 /W4 /WX /GS /guard:cf /MT /DUNICODE /D_UNICODE setupmenu.c /Fe:' + $quote + $setupMenuOut + $quote + ' ' +
        '/link /SUBSYSTEM:WINDOWS /MANIFEST:EMBED /MANIFESTUAC:NO /MANIFESTINPUT:setupmenu.manifest /GUARD:CF /DYNAMICBASE /NXCOMPAT user32.lib gdi32.lib shell32.lib advapi32.lib'
    & cmd.exe /d /c $smBuild
    if ($LASTEXITCODE -ne 0) { throw "Building the $Architecture SetupMenu GUI failed." }
    $smBytes = [IO.File]::ReadAllBytes($setupMenuOut)
    $smPe = [BitConverter]::ToInt32($smBytes, 60)
    $smExpected = if ($Architecture -eq 'x64') { 0x8664 } else { 0xAA64 }
    if ([BitConverter]::ToUInt16($smBytes, $smPe + 4) -ne $smExpected) { throw "$product.SetupMenu.exe has the wrong architecture." }

    # 3. Docs, recipes and third-party notices.
    Copy-Item -LiteralPath (Join-Path $root 'README.md'), (Join-Path $root 'NOTICE.md') -Destination $extras
    Copy-Item -LiteralPath (Join-Path $root 'docs') -Destination (Join-Path $extras 'docs') -Recurse
    Copy-Item -LiteralPath (Join-Path $root 'recipes') -Destination (Join-Path $extras 'recipes') -Recurse
    $deps = Join-Path $lib "$product.App.deps.json"
    if (!(Test-Path -LiteralPath $deps)) { throw "Dependency graph ($product.App.deps.json) not found." }
    $cache = if ($env:NUGET_PACKAGES) { $env:NUGET_PACKAGES } else { Join-Path $env:USERPROFILE '.nuget\packages' }
    $licenses = Join-Path $extras 'licenses'
    $graph = Get-Content -LiteralPath $deps -Raw | ConvertFrom-Json
    $target = $graph.targets.PSObject.Properties[$graph.runtimeTarget.name].Value
    foreach ($library in $graph.libraries.PSObject.Properties) {
        if ($library.Value.type -ne 'package' -and $library.Name -notlike 'runtimepack.*') { continue }
        $assets = $target.PSObject.Properties[$library.Name].Value
        if ((!$assets -or !($assets.runtime -or $assets.native -or $assets.runtimeTargets -or $assets.resources)) -and
            $library.Name -notlike 'Microsoft.WindowsAppSDK*') { continue }
        $idParts = $library.Name -split '/', 2
        $id = $idParts[0] -replace '^runtimepack\.', ''
        $package = Join-Path $cache ($id.ToLowerInvariant() + '\' + $idParts[1])
        if (!(Test-Path -LiteralPath $package)) { Write-Warning "Package folder not found for notices: $($library.Name)"; continue }
        $notices = Get-ChildItem -LiteralPath $package -File |
            Where-Object { $_.Name -match '(?i)license|third.?party.?notices|notice' }
        if (!$notices) { $notices = Get-ChildItem -LiteralPath $package -Filter '*.nuspec' -File }
        if (!$notices) { throw "Dependency license metadata not found: $($library.Name)" }
        $destination = Join-Path $licenses "$id-$($idParts[1])"
        New-Item -ItemType Directory -Path $destination -Force | Out-Null
        $notices | Copy-Item -Destination $destination
    }

    # 4. The layout rule: only the launcher and the folders at the top level.
    $top = (@(Get-ChildItem -LiteralPath $layout -Force | ForEach-Object Name) | Sort-Object) -join ','
    $expectedTop = (@($launcherName, 'extras', 'lib') | Sort-Object) -join ','
    if ($top -ne $expectedTop) { throw "Unexpected top-level layout: $top (expected $expectedTop)" }

    New-Item -ItemType Directory -Path $releases -Force | Out-Null
    # Zip the folder contents without a wrapping folder: the zip root is exactly <Product>.exe, lib\ and extras\.
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [IO.Compression.ZipFile]::CreateFromDirectory($layout, $archive, [IO.Compression.CompressionLevel]::Optimal, $false)
    $hash = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash
    [IO.File]::WriteAllText("$archive.sha256", "$hash  $(Split-Path $archive -Leaf)" + [char]10, [Text.Encoding]::ASCII)
    $libFiles = @(Get-ChildItem -LiteralPath $lib -Recurse -File)
    $libSize = ($libFiles | Measure-Object Length -Sum).Sum
    Write-Output "Release: $archive"
    Write-Output "SHA-256: $hash"
    Write-Output ("{0}: {1:N0} KB; lib: {2:N1} MB in {3} files; zip: {4:N1} MB" -f $launcherName, ((Get-Item $launcherOut).Length / 1KB),
        ($libSize / 1MB), $libFiles.Count, ((Get-Item $archive).Length / 1MB))
}
finally {
    Remove-Item -LiteralPath $stage -Recurse -Force -ErrorAction SilentlyContinue
}
