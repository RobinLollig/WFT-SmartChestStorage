[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidatePattern('^https://')]
    [string]$SourceUrl,
    [ValidateSet('Thunderstore', 'Hexium')]
    [string]$Platform = 'Thunderstore',
    [switch]$SkipPackage
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$projectRoot = Split-Path $PSScriptRoot -Parent
if (!$SkipPackage) { & (Join-Path $projectRoot 'package.ps1') -SkipBuild }
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$manifest = Get-Content -LiteralPath (Join-Path $projectRoot 'manifest.json') -Raw | ConvertFrom-Json
$artifacts = Join-Path $projectRoot 'artifacts'
$name = "SmartChestStorage-$($manifest.version_number)"
if ($SourceUrl -match '[\r\n\s<>]') { throw 'Supply the real public source URL without whitespace.' }
$readme = (Get-Content -LiteralPath (Join-Path $projectRoot 'docs/PUBLIC-README.md') -Raw).Replace('{{SOURCE_URL}}', $SourceUrl)
$entries = @{}
foreach ($file in @('manifest.json','CHANGELOG.md','LICENSE','THIRD-PARTY-NOTICES.md','icon.png')) {
    $entries[$file] = [IO.File]::ReadAllBytes((Join-Path $projectRoot $file))
}
$entries['README.md'] = [Text.Encoding]::UTF8.GetBytes($readme)
$entries['BepInEx/plugins/SmartChestStorage/SmartChestStorage.dll'] = [IO.File]::ReadAllBytes((Join-Path $artifacts 'SmartChestStorage.dll'))
if ($Platform -eq 'Hexium') {
    # Hexium supplies BepInExPack_Valheim; keep the two actual mod dependencies.
    $manifest.dependencies = @($manifest.dependencies | Where-Object { $_ -notmatch '^denikson-BepInExPack_Valheim-' })
    $entries['manifest.json'] = [Text.Encoding]::UTF8.GetBytes(($manifest | ConvertTo-Json -Depth 5))
    $output = Join-Path $artifacts "$name-Hexium.zip"
} else {
    $output = Join-Path $artifacts "$name.zip"
}
$stream = [IO.File]::Open($output, [IO.FileMode]::Create, [IO.FileAccess]::Write, [IO.FileShare]::None)
$archive = [IO.Compression.ZipArchive]::new($stream, [IO.Compression.ZipArchiveMode]::Create, $false)
try {
    foreach ($entryName in ($entries.Keys | Sort-Object)) {
        $entry = $archive.CreateEntry($entryName, [IO.Compression.CompressionLevel]::Optimal)
        $entry.LastWriteTime = [DateTimeOffset]::Parse('2026-01-01T00:00:00+00:00')
        $destination = $entry.Open()
        try {
            $bytes = $entries[$entryName]
            $destination.Write($bytes, 0, $bytes.Length)
        } finally { $destination.Dispose() }
    }
} finally { $archive.Dispose() }
((Get-FileHash -LiteralPath $output -Algorithm SHA256).Hash.ToLowerInvariant() + '  ' + [IO.Path]::GetFileName($output)) |
    Set-Content -LiteralPath (Join-Path $artifacts "PUBLISH-$Platform-SHA256.txt") -Encoding ASCII
Write-Output "Runtime package: $output"
