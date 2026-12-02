[CmdletBinding()]
param(
    [switch]$SkipBuild,
    [string]$ProfilePath = (Split-Path $PSScriptRoot -Parent),
    [string]$GameManagedPath,
    [string]$ValheimPlusPath,
    [string]$ChestItemFilterPath,
    [string]$DotnetPath,
    [switch]$DownloadDependencies,
    [switch]$BootstrapSdk
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
if (!$SkipBuild) {
    $forward = @{}
    foreach ($key in $PSBoundParameters.Keys) { if ($key -ne 'SkipBuild') { $forward[$key] = $PSBoundParameters[$key] } }
    & (Join-Path $PSScriptRoot 'build.ps1') @forward
}
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$manifest = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'manifest.json') -Raw | ConvertFrom-Json
$artifacts = Join-Path $PSScriptRoot 'artifacts'
$dll = Join-Path $artifacts 'SmartChestStorage.dll'
if (!(Test-Path -LiteralPath $dll)) { throw 'Build the DLL first.' }
if (!(Test-Path -LiteralPath (Join-Path $PSScriptRoot 'icon.png'))) { & (Join-Path $PSScriptRoot 'tools/New-Icon.ps1') }

function New-DeterministicZip($Output, $Entries) {
    $stream = [IO.File]::Open($Output, [IO.FileMode]::Create, [IO.FileAccess]::Write, [IO.FileShare]::None)
    $zip = [IO.Compression.ZipArchive]::new($stream, [IO.Compression.ZipArchiveMode]::Create, $false)
    try {
        foreach ($entryName in ($Entries.Keys | Sort-Object)) {
            $entry = $zip.CreateEntry($entryName, [IO.Compression.CompressionLevel]::Optimal)
            $entry.LastWriteTime = [DateTimeOffset]::Parse('2026-01-01T00:00:00+00:00')
            $destination = $entry.Open()
            try { $bytes = [IO.File]::ReadAllBytes($Entries[$entryName]); $destination.Write($bytes, 0, $bytes.Length) }
            finally { $destination.Dispose() }
        }
    } finally { $zip.Dispose() }
}

$entries = @{}
foreach ($name in @('manifest.json','README.md','CHANGELOG.md','LICENSE','THIRD-PARTY-NOTICES.md','dependencies.lock.json','icon.png','docs/PLAYER-INSTALL.md','docs/BUILD.md','docs/RESEARCH.md','docs/COMPATIBILITY.md','docs/MULTIPLAYER-TESTS.md')) { $entries[$name] = Join-Path $PSScriptRoot $name }
$entries['BepInEx/plugins/SmartChestStorage/SmartChestStorage.dll'] = $dll
$runtimeZip = Join-Path $artifacts "SmartChestStorage-$($manifest.version_number).zip"
New-DeterministicZip $runtimeZip $entries

$sourceEntries = @{}
Get-ChildItem -LiteralPath $PSScriptRoot -Recurse -File -Force | ForEach-Object {
    $relative = $_.FullName.Substring($PSScriptRoot.Length + 1).Replace('\','/')
    if ($relative -notmatch '(^|/)(bin|obj|artifacts|\.local|\.vs|\.git)(/|$)' -and $_.Extension -notin @('.dll','.pdb','.zip','.exe')) {
        $sourceEntries['SmartChestStorage/' + $relative] = $_.FullName
    }
}
$sourceZip = Join-Path $artifacts "SmartChestStorage-$($manifest.version_number)-source.zip"
New-DeterministicZip $sourceZip $sourceEntries
@($dll, $runtimeZip, $sourceZip) | ForEach-Object {
    ((Get-FileHash -LiteralPath $_ -Algorithm SHA256).Hash.ToLowerInvariant() + '  ' + [IO.Path]::GetFileName($_))
} | Set-Content -LiteralPath (Join-Path $artifacts 'SHA256SUMS.txt') -Encoding ASCII
Write-Output "Runtime: $runtimeZip"
Write-Output "Source: $sourceZip"
