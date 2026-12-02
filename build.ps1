[CmdletBinding()]
param(
    [string]$ProfilePath = (Split-Path $PSScriptRoot -Parent),
    [string]$GameManagedPath,
    [string]$ValheimPlusPath,
    [string]$ChestItemFilterPath,
    [string]$DotnetPath,
    [switch]$DownloadDependencies,
    [switch]$BootstrapSdk,
    [switch]$SkipTests
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$lock = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'dependencies.lock.json') -Raw | ConvertFrom-Json
$ProfilePath = (Resolve-Path -LiteralPath $ProfilePath).Path
$cacheRoot = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'SmartChestStorage/build-cache'
New-Item -ItemType Directory -Force -Path $cacheRoot | Out-Null

function Get-VerifiedArchive($Url, $Path, $Hash, $Algorithm) {
    if (!(Test-Path -LiteralPath $Path) -or (Get-FileHash -LiteralPath $Path -Algorithm $Algorithm).Hash -ne $Hash) {
        [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
        Invoke-WebRequest -UseBasicParsing -Uri $Url -OutFile $Path
    }
    if ((Get-FileHash -LiteralPath $Path -Algorithm $Algorithm).Hash -ne $Hash) { throw "Checksum mismatch: $Path" }
}

if (!$GameManagedPath) {
    $GameManagedPath = Join-Path ([Environment]::GetEnvironmentVariable('ProgramFiles(x86)')) 'Steam/steamapps/common/Valheim/valheim_Data/Managed'
}
$GameManagedPath = (Resolve-Path -LiteralPath $GameManagedPath).Path
if (!$ValheimPlusPath) {
    $candidates = @(Get-ChildItem -LiteralPath (Join-Path $ProfilePath 'BepInEx/plugins') -Recurse -Filter ValheimPlus.dll)
    if ($candidates.Count -ne 1) { throw 'Specify -ValheimPlusPath; expected exactly one installed V+ DLL.' }
    $ValheimPlusPath = $candidates[0].FullName
}
if (!$ChestItemFilterPath) {
    $candidates = @(Get-ChildItem -LiteralPath (Join-Path $ProfilePath 'BepInEx/plugins') -Recurse -Filter ChestItemFilter.dll)
    if ($candidates.Count -eq 1) { $ChestItemFilterPath = $candidates[0].FullName }
    elseif ($DownloadDependencies) {
        $archive = Join-Path $cacheRoot 'ChestItemFilter-1.1.2.zip'
        Get-VerifiedArchive $lock.chestItemFilter.download $archive $lock.chestItemFilter.packageSha256 'SHA256'
        $dependencyRoot = Join-Path $cacheRoot 'ChestItemFilter-1.1.2'
        if (!(Test-Path -LiteralPath (Join-Path $dependencyRoot 'BepInEx/plugins/ChestItemFilter/ChestItemFilter.dll'))) {
            Expand-Archive -LiteralPath $archive -DestinationPath $dependencyRoot -Force
        }
        $ChestItemFilterPath = Join-Path $dependencyRoot 'BepInEx/plugins/ChestItemFilter/ChestItemFilter.dll'
    } else { throw 'ChestItemFilter 1.1.2 is missing. Supply -ChestItemFilterPath or -DownloadDependencies. Downloads are build references only, not profile installs.' }
}
foreach ($dependency in @(@($ValheimPlusPath, $lock.valheimPlus.dllSha256), @($ChestItemFilterPath, $lock.chestItemFilter.dllSha256))) {
    if ((Get-FileHash -LiteralPath $dependency[0] -Algorithm SHA256).Hash -ne $dependency[1]) { throw "Unsupported binary: $($dependency[0])" }
}

if (!$DotnetPath -and $env:SMARTCHEST_DOTNET) { $DotnetPath = $env:SMARTCHEST_DOTNET }
if (!$DotnetPath) {
    $command = Get-Command dotnet -ErrorAction SilentlyContinue
    if ($command) { $DotnetPath = $command.Source }
}
$sdkFound = $false
if ($DotnetPath) { $sdkFound = @(& $DotnetPath --list-sdks) -match ('^' + [regex]::Escape($lock.sdk.version) + ' ') }
if (!$sdkFound) {
    if (!$BootstrapSdk) { throw "Install .NET SDK $($lock.sdk.version), supply -DotnetPath, or pass -BootstrapSdk for a checksum-verified private SDK." }
    $archive = Join-Path $cacheRoot "dotnet-sdk-$($lock.sdk.version).zip"
    Get-VerifiedArchive $lock.sdk.download $archive $lock.sdk.sha512 'SHA512'
    $sdkRoot = Join-Path $cacheRoot "dotnet-$($lock.sdk.version)"
    if (!(Test-Path -LiteralPath (Join-Path $sdkRoot 'dotnet.exe'))) { Expand-Archive -LiteralPath $archive -DestinationPath $sdkRoot -Force }
    $DotnetPath = Join-Path $sdkRoot 'dotnet.exe'
}
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = '1'
$properties = @(
    "-p:SmartChestProfilePath=$ProfilePath",
    "-p:SmartChestGameManagedPath=$GameManagedPath",
    "-p:SmartChestVPlusPath=$ValheimPlusPath",
    "-p:SmartChestFilterPath=$ChestItemFilterPath"
)
$artifacts = Join-Path $PSScriptRoot 'artifacts'
New-Item -ItemType Directory -Force -Path $artifacts | Out-Null
Push-Location $PSScriptRoot
try {
    & $DotnetPath build 'src/SmartChestStorage/SmartChestStorage.csproj' -c Release --nologo -v minimal @properties
    if ($LASTEXITCODE -ne 0) { throw 'Mod build failed.' }
    $dll = Join-Path $PSScriptRoot 'src/SmartChestStorage/bin/Release/netstandard2.1/SmartChestStorage.dll'
    Copy-Item -LiteralPath $dll -Destination (Join-Path $artifacts 'SmartChestStorage.dll') -Force
    if (!$SkipTests) {
        $framework = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319'
        if (!(Test-Path -LiteralPath (Join-Path $framework 'mscorlib.dll'))) { throw 'The Windows .NET Framework runtime is required for the installed Harmony probe. Use -SkipTests only when explicitly accepting unverified probe behavior.' }
        $sdkLine = @(& $DotnetPath --list-sdks) | Where-Object { $_ -match ('^' + [regex]::Escape($lock.sdk.version) + ' ') } | Select-Object -First 1
        if ($sdkLine -notmatch '\[(.+)\]') { throw 'Could not locate the pinned Roslyn compiler.' }
        $compiler = Join-Path $Matches[1] "$($lock.sdk.version)/Roslyn/bincore/csc.dll"
        $probeRoot = Join-Path $artifacts 'harmony-probe'
        New-Item -ItemType Directory -Force -Path $probeRoot | Out-Null
        Get-ChildItem -LiteralPath (Join-Path $ProfilePath 'BepInEx/core') -Filter *.dll | Copy-Item -Destination $probeRoot -Force
        $probe = Join-Path $probeRoot 'HarmonyProbe.exe'
        & $DotnetPath $compiler /nologo /noconfig /nostdlib /target:exe "/out:$probe" "/r:$framework/mscorlib.dll" "/r:$framework/System.dll" "/r:$framework/System.Core.dll" "/r:$ProfilePath/BepInEx/core/0Harmony.dll" 'tests/SmartChestStorage.HarmonyProbe/Program.cs'
        if ($LASTEXITCODE -ne 0) { throw 'Harmony probe build failed.' }
        $env:SMARTCHEST_HARMONY_PROBE = $probe
        $testArguments = @($GameManagedPath, $ValheimPlusPath, $ChestItemFilterPath, $dll)
        $slotDlls = @(Get-ChildItem -LiteralPath (Join-Path $ProfilePath 'BepInEx/plugins') -Recurse -Filter EquipmentAndQuickSlots.dll)
        if ($slotDlls.Count -gt 1) { throw 'Remove duplicate EquipmentAndQuickSlots DLLs before testing.' }
        if ($slotDlls.Count -eq 1) { $testArguments += $slotDlls[0].FullName }
        $odinDlls = @(Get-ChildItem -LiteralPath (Join-Path $ProfilePath 'BepInEx/plugins') -Recurse -Filter OdinArchitect.dll)
        if ($odinDlls.Count -gt 1) { throw 'Remove duplicate OdinArchitect DLLs before testing.' }
        if ($odinDlls.Count -eq 1) {
            if ($slotDlls.Count -eq 0) { $testArguments += '-' }
            $testArguments += $odinDlls[0].FullName
        }
        $output = & $DotnetPath run --project 'tests/SmartChestStorage.Tests/SmartChestStorage.Tests.csproj' -c Release "-p:SmartChestProfilePath=$ProfilePath" -- @testArguments 2>&1
        $testExit = $LASTEXITCODE
        $output | Write-Output
        $output | Set-Content -LiteralPath (Join-Path $artifacts 'test-results.txt') -Encoding UTF8
        if ($testExit -ne 0) { throw 'Automated tests failed.' }
    }
    Write-Output "Built: $dll"
} finally { Pop-Location }
