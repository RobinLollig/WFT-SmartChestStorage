# Building and packaging

Windows PowerShell 5.1 or later, .NET SDK 8.0.428, Steam Valheim 1.0.32 managed assemblies, the inspected BepInEx core and dependency DLLs are required. The Windows .NET Framework 4.x runtime is needed for the real Harmony probe. No NuGet feeds or packages are used.

From the project directory (default profile is its parent):

```powershell
.\build.ps1 -DownloadDependencies -BootstrapSdk
.\package.ps1 -SkipBuild
```

`-DownloadDependencies` downloads official CIF 1.1.2 for reference only if absent from the profile. `-BootstrapSdk` obtains a private pinned SDK if not installed. Archives and DLLs are checked against `dependencies.lock.json`; the external cache is `%LOCALAPPDATA%/SmartChestStorage/build-cache`. No downloaded dependency is installed into the profile.

For custom paths/offline use:

```powershell
.\build.ps1 `
  -ProfilePath 'D:\Gale\WFT' `
  -GameManagedPath 'D:\Steam\steamapps\common\Valheim\valheim_Data\Managed' `
  -ValheimPlusPath 'D:\References\ValheimPlus.dll' `
  -ChestItemFilterPath 'D:\References\ChestItemFilter.dll' `
  -DotnetPath 'D:\SDK\dotnet.exe'
.\package.ps1 -SkipBuild
```

References needed in the profile: `BepInEx/core/0Harmony.dll`, BepInEx assemblies and their dependencies. Game references are local, Private=false, and never copied into runtime artifacts. Set `SMARTCHEST_DOTNET` instead of `-DotnetPath` if convenient. Run scripts from a fresh PowerShell process when changing toolchains.

Build fails on warnings, changed dependency hashes or test failures. `-SkipTests` exists for constrained development environments, but does not constitute a verified build. Normal `package.ps1` runs build/tests first and accepts the same dependency/path switches. `-SkipBuild` packages the existing artifact explicitly; use it only after a successful matching build.

The plugin targets netstandard2.1 using portable PDB generation, deterministic compiler settings and a normalized source PathMap. Source archives exclude bin/obj/artifacts and binary references. Runtime archives contain one plugin DLL plus documentation, manifest, icon and license. ZIP order and timestamps are fixed; reproducibility assumes the same pinned SDK, reference binaries, source and Windows compression implementation. `artifacts/SHA256SUMS.txt` records the resulting plugin/runtime/source hashes.

Tests link the actual policy and IL helper source, inspect real assemblies with Cecil, and invoke a small .NET Framework Harmony fixture. The legacy Harmony build does not initialize reliably in a .NET 8 host, so only that runtime probe runs under Framework; remaining tests run under .NET 8. No game client or server is launched by these scripts.

The public source repository is https://github.com/RobinLollig/WFT-SmartChestStorage. The intended Thunderstore namespace is WFT. The earlier WFT-SmartChestStorage 0.1.1 listing is rejected; resolve that review rather than assuming an update makes it approved.

Do not upload the development ZIP as a production release. Keep source/build/tests in the source repository and generate the separate runtime-only archive with `tools/New-PublishPackage.ps1 -SourceUrl 'https://github.com/RobinLollig/WFT-SmartChestStorage'`. Complete the exact release's in-game check before publication. The runtime archive uses a short public README and includes only the plugin DLL, manifest, icon, changelog, license and notices.
