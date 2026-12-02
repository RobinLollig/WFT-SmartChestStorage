# SmartChestStorage

Version 0.1.2 — runtime publication candidate with open-chest-first behavior. **Limited dedicated-server smoke test of 0.1.0:** startup and Enforcer join verified; user reported empty assigned Stone deposits, wrong-item rejection and overflow worked. The current 0.1.2 binary still needs its final game test. Exact before/after counts were not supplied. Concurrent-player safety and the full test matrix remain unverified.

A compatibility layer connecting Grantapher's Valheim Plus Stack All sweep to permanent ChestItemFilter assignments. Uses the existing button, containers, filter UI, persistence and transfer mechanisms. No extra keys, menus, recipes or world scans.

## Supported versions

| Component | Target |
|---|---|
| Game assemblies | Valheim 1.0.32 |
| BepInEx pack | denikson-BepInExPack_Valheim 5.4.2360 |
| Valheim Plus | Grantapher-ValheimPlus_Grantapher_Temporary 10.4.0; assembly 10.4.0.0 |
| ChestItemFilter | Dellarion-ChestItemFilter 1.1.2 |

The mod checks exact V+ and ChestItemFilter binary hashes, required members and existing StackAll patches before enabling compatibility. Upgrading either dependency requires review and a rebuild. Other versions remain inactive with a diagnostic; original dependency behavior remains responsible for deposits.

ChestItemFilter was **not installed during the initial WFT inspection**. Its official package was initially downloaded externally for compilation. After the user backed up the server and authorized testing, CIF was installed on the dedicated server and client, and SmartChestStorage on the client. The initial local test install is manual; the Gale synchronized mod list has not been updated.

## Behavior

- Assigned chests accept matching items even when empty. An assignment rejects other items, including legacy contents already in that chest.
- The open chest gets first chance, subject to its filter and access/ownership checks. The remainder goes to nearby assigned chests before nearby unfiltered chests by default.
- Several chests can share an assignment; each chest can accept several assigned prefabs. Full and partial inventories use the game's existing transfer behavior.
- Unfiltered destinations retain V+'s existing-item rule by default. Empty unfiltered chests do not become general dump chests.
- Existing V+ radius, exclusions, access and ward behavior remain in effect. The original open chest retains V+'s existing open-chest exception to nearby discovery range.
- ChestItemFilter stores assignments in its own existing ZDO fields. This mod never writes assignment data.

Open a supported chest, assign items through ChestItemFilter's existing UI, then use the existing Stack All button with a chest open. This build targets that inspected V+ button/sweep path; it does not add a closed-inventory deposit hotkey.

## Install for testing

1. Clone the Gale profile and use a disposable/copied world. Keep the main server unchanged until the [multiplayer checklist](docs/MULTIPLAYER-TESTS.md) passes.
2. Install the exact dependencies above through Gale. ChestItemFilter's package contains both `ChestItemFilter.dll` and its `VanillaChestItemCategory.dll` compatibility facade; keep both from the official package.
3. For local testing, import `SmartChestStorage-0.1.2.zip` as a local mod. Alternatively extract its `BepInEx` directory into the cloned profile so the DLL is at `BepInEx/plugins/SmartChestStorage/SmartChestStorage.dll`. This development ZIP is not the Thunderstore publication archive.
4. Enable V+ AutoStack and its existing Stack All behavior. Keep ChestItemFilter `General.Enabled` and `Compatibility.FilterRadiusIntegrationEnabled` enabled.
5. Launch and check BepInEx output for `Compatibility active`. An inactive diagnostic is not a successful installation.
6. Assign chests and run the test checklist. Restart the game after dependency changes.

SmartChestStorage executes on depositing **clients**. Its hooks do not run on a headless dedicated server; installing this DLL there does not add deposit behavior. All depositing clients should use the same tested package through your Gale Synced profile. This does not itself enforce client presence or sync its four local settings over the network. Keep the dependencies' own server installation/configuration requirements; this client-only conclusion applies to SmartChestStorage alone.

If your server uses a client-mod enforcer, its plugin GUID is `wft.SmartChestStorage`. Configure it using that enforcer's own documentation. No Thunderstore namespace/package has been published for this project.

## Configuration

Generated on first launch at `BepInEx/config/wft.SmartChestStorage.cfg`:

| Option | Default | Meaning |
|---|---|---|
| Enabled | true | Enable this compatibility layer. |
| PrioritizeFilteredChests | true | Nearby assigned destinations precede nearby unfiltered ones after the open chest is tried. |
| RespectUnfilteredChestBehavior | true | Retain V+ matching-item fallback. False means assigned destinations only. |
| DebugLogging | false | Deduplicated destination decisions, capped at 40 per operation. |

No duplicate radius or exclusion settings. Disabling compatibility restores the dependencies' own behavior; it does not remove either dependency's patches. Prefer a game restart when testing config combinations.

## Safety and limitations

The mod does not add/remove/copy items, save inventories, claim ownership or implement RPCs. V+ requests ownership and invokes native inventory transfers. A final guard skips destinations without actual local ownership/access or with an unsafe busy state.

This is not proof of multiplayer safety. MultiUserChest 0.6.2 is present in WFT and can grant stack requests without transferring ownership; those destinations are deliberately skipped. This can leave items in the player's inventory. Concurrent access, owner changes, disconnects and CIF's own manual inventory behavior need real-game verification. Do not treat automated capacity models as network tests.

Assignments support the chest prefabs ChestItemFilter recognizes: wood, standard/reinforced, blackmetal, private and barrel chests in 1.1.2. Additional modded chests require registration through that mod's API. Increased inventory dimensions are not hard-coded here. Modded items use their prefab identifiers rather than translated display names. Ships, carts and graves are not added as filter destinations.

Both dependencies transpile the same native eligibility call. Checked adapters normalize those calls before one final item-aware bridge. Missing, changed or conflicting patch contracts cause compatibility to remain inactive. If ChestItemFilter already failed its own startup patching before this plugin loads, this mod refuses activation; it cannot retroactively repair a failed dependency startup.

## Build and package

On Windows, with Steam Valheim and this profile available:

```powershell
.\build.ps1 -DownloadDependencies -BootstrapSdk
.\package.ps1 -SkipBuild
```

The optional downloads use checksum-pinned external build caches, never the live plugins folder. Already installed SDK/reference DLLs can be supplied explicitly. See [build instructions](docs/BUILD.md).

Outputs under `artifacts`:

- `SmartChestStorage.dll`: compiled plugin.
- `SmartChestStorage-0.1.2.zip`: local test/development package with only our DLL.
- `SmartChestStorage-0.1.2-source.zip`: source, scripts and tests; no third-party binaries.
- `SmartChestStorage-0.1.2-runtime-review.zip`: runtime-only publication candidate, generated separately with a real public source link.
- `test-results.txt`, `SHA256SUMS.txt`: automated test results and checksums.

See [research](docs/RESEARCH.md), [compatibility](docs/COMPATIBILITY.md) and [manual tests](docs/MULTIPLAYER-TESTS.md). Source is AGPL-3.0-or-later; referenced dependencies remain separately licensed and are not bundled.

## Publication and Gale Sync

The earlier 0.1.1 Valheim listing was rejected with the generic reason "Invalid submission". Its archive included source/build/test files. Thunderstore requires runtime-only uploads; source is now hosted separately at [the project repository](https://github.com/RobinLollig/WFT-SmartChestStorage). The exact moderator reason has not been provided.

After the final game verification, create the runtime-only candidate with:

```powershell
.\tools\New-PublishPackage.ps1 -SourceUrl 'https://github.com/RobinLollig/WFT-SmartChestStorage'
```

Resolve the rejection through Thunderstore's moderator review process before resubmitting. A version bump alone does not clear a rejected listing. Keep the AI Generated category.

After an approved package is available in Gale, replace the local test installation with the published WFT-SmartChestStorage package, retain Gale-managed ChestItemFilter 1.1.2, and push the WFT synced-profile update. Subscribers then install both through their normal Update action. Do not copy source, tests, build outputs or maintenance backups into the synced profile.
