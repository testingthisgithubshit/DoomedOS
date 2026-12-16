[CmdletBinding()]
param(
    [ValidateSet('x64', 'arm64')]
    [string]$Architecture = 'x64',
    [string]$RestoreSource = ''
)

# Builds the release layout:
#   Tiny11Builder.exe        <- the only file at the top level (single-file, self-contained, compressed)
#   extras\                  <- README, NOTICE, third-party licenses, docs and ready-made recipes/profiles
# and also publishes the bare exe next to the zip so it can be downloaded on its own.

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$project = Join-Path $root 'src\Tiny11Builder.App\Tiny11Builder.App.csproj'
[xml]$projectXml = Get-Content -LiteralPath $project -Raw
$version = [string]($projectXml.Project.PropertyGroup | Where-Object { $_.Version } | Select-Object -First 1).Version
$name = "Tiny11Builder-fork-$version-win-$Architecture"
$releases = Join-Path $root 'artifacts\release'
$archive = Join-Path $releases "$name.zip"
$bareExe = Join-Path $releases "$name.exe"
foreach ($existing in @($archive, "$archive.sha256", $bareExe, "$bareExe.sha256")) {
    if (Test-Path -LiteralPath $existing) { throw "Release already exists: $existing. Move it elsewhere before packaging this version again." }
}
$stage = Join-Path $root ('artifacts\package-' + [guid]::NewGuid().ToString('N'))
$publish = Join-Path $stage 'publish'
$layout = Join-Path $stage $name
$extras = Join-Path $layout 'extras'
New-Item -ItemType Directory -Path $publish, $extras -Force | Out-Null
try {
    $arguments = @('publish', $project, '-c', 'Release', '-r', "win-$Architecture", "-p:Platform=$Architecture",
        '-p:DebugType=None', '-p:DebugSymbols=false', '-p:PublishSingleFile=true', '-o', $publish, '--nologo')
    if ($RestoreSource) { $arguments += @("-p:RestoreSources=$RestoreSource", '-p:NuGetAudit=false') }
    & dotnet @arguments
    if ($LASTEXITCODE -ne 0) { throw "Publishing win-$Architecture failed." }

    # The whole point of this fork's packaging: nothing but the exe may come out of publish.
    $published = @(Get-ChildItem -LiteralPath $publish -Recurse -File)
    $strays = @($published | Where-Object { $_.Name -ne 'Tiny11Builder.exe' })
    if ($strays.Count -gt 0) { throw ('Single-file publish left loose files: ' + (($strays | ForEach-Object Name) -join ', ')) }
    $exe = Join-Path $publish 'Tiny11Builder.exe'
    if (!(Test-Path -LiteralPath $exe)) { throw 'Tiny11Builder.exe was not produced.' }
    $size = (Get-Item -LiteralPath $exe).Length
    if ($size -lt 20MB) { throw "Tiny11Builder.exe is only $size bytes; the runtime was not bundled." }

    $sdkBin = Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Windows Kits\10\bin'
    $mt = Get-ChildItem -LiteralPath $sdkBin -Directory |
        Where-Object { $_.Name -match '^\d+\.\d+\.\d+\.\d+$' } |
        Sort-Object { [version]$_.Name } -Descending |
        ForEach-Object { Join-Path $_.FullName 'x64\mt.exe' } |
        Where-Object { Test-Path $_ } | Select-Object -First 1
    if (!$mt) { throw 'Windows SDK mt.exe is required to verify the packaged administrator manifest.' }
    $manifest = Join-Path $stage 'embedded.manifest'
    & $mt -nologo "-inputresource:$exe;#1" "-out:$manifest"
    if ($LASTEXITCODE -ne 0) { throw 'Cannot extract the executable manifest.' }
    [xml]$embedded = Get-Content -LiteralPath $manifest -Raw
    $level = $embedded.SelectSingleNode("//*[local-name()='requestedExecutionLevel']")
    if (!$level -or $level.level -ne 'requireAdministrator' -or $level.uiAccess -ne 'false') {
        throw 'The executable does not require administrator approval.'
    }
    $bytes = [IO.File]::ReadAllBytes($exe)
    $pe = [BitConverter]::ToInt32($bytes, 60)
    $expected = if ($Architecture -eq 'x64') { 0x8664 } else { 0xAA64 }
    if ([BitConverter]::ToUInt16($bytes, $pe + 4) -ne $expected) { throw 'Incorrect executable architecture.' }

    Copy-Item -LiteralPath $exe -Destination $layout
    Copy-Item -LiteralPath (Join-Path $root 'README.md'), (Join-Path $root 'NOTICE.md') -Destination $extras
    Copy-Item -LiteralPath (Join-Path $root 'docs') -Destination (Join-Path $extras 'docs') -Recurse
    Copy-Item -LiteralPath (Join-Path $root 'recipes') -Destination (Join-Path $extras 'recipes') -Recurse

    # Third-party notices, read from the build's dependency graph (the publish deps.json is inside the bundle).
    $deps = Get-ChildItem -LiteralPath (Join-Path $root 'src\Tiny11Builder.App\bin') -Recurse -Filter 'Tiny11Builder.deps.json' |
        Where-Object { $_.FullName -match "\\win-$Architecture\\" } | Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if (!$deps) { throw 'Build dependency graph (Tiny11Builder.deps.json) not found.' }
    $cache = if ($env:NUGET_PACKAGES) { $env:NUGET_PACKAGES } else { Join-Path $env:USERPROFILE '.nuget\packages' }
    $licenses = Join-Path $extras 'licenses'
    $graph = Get-Content -LiteralPath $deps.FullName -Raw | ConvertFrom-Json
    $target = $graph.targets.PSObject.Properties[$graph.runtimeTarget.name].Value
    foreach ($library in $graph.libraries.PSObject.Properties) {
        if ($library.Value.type -ne 'package' -and $library.Name -notlike 'runtimepack.*') { continue }
        $assets = $target.PSObject.Properties[$library.Name].Value
        if ((!$assets -or !($assets.runtime -or $assets.native -or $assets.runtimeTargets -or $assets.resources)) -and
            $library.Name -notlike 'Microsoft.WindowsAppSDK*') { continue }
        $parts = $library.Name -split '/', 2
        $id = $parts[0] -replace '^runtimepack\.', ''
        $package = Join-Path $cache ($id.ToLowerInvariant() + '\' + $parts[1])
        if (!(Test-Path -LiteralPath $package)) { Write-Warning "Package folder not found for notices: $($library.Name)"; continue }
        $notices = Get-ChildItem -LiteralPath $package -File |
            Where-Object { $_.Name -match '(?i)license|third.?party.?notices|notice' }
        if (!$notices) { $notices = Get-ChildItem -LiteralPath $package -Filter '*.nuspec' -File }
        if (!$notices) { throw "Dependency license metadata not found: $($library.Name)" }
        $destination = Join-Path $licenses "$id-$($parts[1])"
        New-Item -ItemType Directory -Path $destination -Force | Out-Null
        $notices | Copy-Item -Destination $destination
    }

    $top = (@(Get-ChildItem -LiteralPath $layout | ForEach-Object Name) | Sort-Object) -join ','
    if ($top -ne 'extras,Tiny11Builder.exe') { throw "Unexpected top-level layout: $top" }

    New-Item -ItemType Directory -Path $releases -Force | Out-Null
    [IO.Compression.ZipFile]::CreateFromDirectory($layout, $archive, [IO.Compression.CompressionLevel]::Optimal, $true)
    Copy-Item -LiteralPath $exe -Destination $bareExe
    foreach ($file in @($archive, $bareExe)) {
        $hash = (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash
        [IO.File]::WriteAllText("$file.sha256", "$hash  $(Split-Path $file -Leaf)`n", [Text.Encoding]::ASCII)
        Write-Output "Release: $file"
        Write-Output "SHA-256: $hash"
    }
    Write-Output ("Tiny11Builder.exe size: {0:N1} MB" -f ($size / 1MB))
}
finally {
    Remove-Item -LiteralPath $stage -Recurse -Force -ErrorAction SilentlyContinue
}
