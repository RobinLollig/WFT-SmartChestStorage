# Build

Windows, .NET SDK 8.0.428, .NET Framework 4.x, the supported game assemblies and the listed mod dependencies are required. No NuGet packages are downloaded.

From the project directory:

```powershell
.\build.ps1 -ProfilePath 'D:\Gale\WFT' -DownloadDependencies -BootstrapSdk
.\package.ps1 -SkipBuild
.\tools\New-PublishPackage.ps1 -SourceUrl 'https://github.com/RobinLollig/WFT-SmartChestStorage'
```

Optional build arguments: `-GameManagedPath`, `-ValheimPlusPath`, `-ChestItemFilterPath`, `-DotnetPath`. Downloads use an external cache and checksum pins from `dependencies.lock.json`.

`build.ps1` builds the plugin and runs the automated tests. Outputs and checksums are in `artifacts`.

The release ZIP contains the plugin and package metadata. The separate source ZIP contains code, build scripts and tests. Game and dependency DLLs are never bundled.

For Hexium, add `-Platform Hexium` to the publication command.
