# WFT player installation — SmartChestStorage 0.1.1

Share the runtime archive `SmartChestStorage-0.1.1.zip`. Do not send the source archive, server backup or entire WFT folder.

1. Close Valheim, open Gale and select/update the WFT synced profile.
2. In the synced profile controls, enable **Keep additional mods and config**. This permits local mod installs and keeps them when pulling later updates. Config files managed by the profile owner still overwrite local changes.
3. Use **Import → ...local mod**, then select `SmartChestStorage-0.1.1.zip` without unpacking it. Use the local-mod import, not profile import.
4. Wait for Gale to finish importing. Its local ZIP importer installs missing dependencies listed in the manifest, including Dellarion's ChestItemFilter 1.1.2. The WFT profile must retain V+ 10.4.0 and BepInEx pack 5.4.2360. Existing packages are not necessarily downgraded by local import, so check exact versions.
5. Launch WFT. Look for `Loading [SmartChestStorage 0.1.1]` and `Compatibility active` in BepInEx output before joining.

If the profile's controls do not expose the additional-mod option, update Gale to a version supporting local mods in synced profiles. Do not copy a second DLL over an existing manually installed version.

ChestItemFilter must be on the server and each client; it is already on WFT's server. SmartChestStorage runs on depositing clients and does not need a dedicated-server install. The server requires CIF and currently permits the exact SmartChestStorage 0.1.1 binary as an optional client mod.

Behavior: open chest first (respecting its filter), then nearby assigned chests, then normal V+ unfiltered fallback. Defaults are enabled, nearby filter priority on, unfiltered fallback on, diagnostic logging off. Do not copy the host's whole config directory.

The host's two mods were initially installed manually and are not registered in Gale's mod list. These instructions are for players with a normal WFT synced profile; registering/importing on the host requires moving the manual copies out first to avoid duplicate plugins. No published profile update or Thunderstore publication has been performed.

For automatic distribution through only Gale Synced, publish the custom package to a supported mod source, add that real package to WFT and update the synced profile. Local mods are excluded from Gale's normal package export list. Until then, each player needs this one-time local ZIP import and must preserve additional mods when syncing.

Validation: 13 automated groups pass. Version 0.1.0 had a successful user-reported dedicated-server smoke test. Version 0.1.1's open-chest-first order still awaits a fresh game session; concurrency and full item-count conservation are not certified.

Verified against official Gale sources:

- [Local ZIP import and dependency installation](https://github.com/Kesomannen/gale/blob/master/src-tauri/src/profile/import/local.rs)
- [Import menu](https://github.com/Kesomannen/gale/blob/master/src/lib/components/menubar/Menubar.svelte)
- [English menu and additional-mod option labels](https://github.com/Kesomannen/gale/blob/master/messages/en.json)
- [Profile export uses published package list](https://github.com/Kesomannen/gale/blob/master/src-tauri/src/profile/export/mod.rs)
