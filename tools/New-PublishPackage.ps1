[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidatePattern('^https://')]
    [string]$SourceUrl,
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
$output = Join-Path $artifacts "$name-runtime-review.zip"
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
    Set-Content -LiteralPath (Join-Path $artifacts 'PUBLISH-SHA256.txt') -Encoding ASCII
Write-Output "Runtime-only review candidate: $output"
Write-Output 'Complete the game verification and resolve the rejected listing with moderators before resubmitting.'
