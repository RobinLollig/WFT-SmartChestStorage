# SmartChestStorage

Makes the existing Valheim Plus Stack All sweep recognize permanent ChestItemFilter assignments, including empty assigned chests. No extra buttons, hotkeys, containers, recipes or save format.

## Requirements

- BepInExPack Valheim 5.4.2360.
- Grantapher-ValheimPlus_Grantapher_Temporary 10.4.0 (assembly 10.4.0.0).
- Dellarion-ChestItemFilter 1.1.2, including both DLLs from its official package.
- Built against Valheim 1.0.32. Exact V+ and CIF binaries are checked; changed dependencies disable this layer with a diagnostic.

## Installation

Install through your mod manager with the listed dependencies. SmartChestStorage runs on depositing clients and does not need installation on a headless dedicated server. ChestItemFilter must be on clients and server according to its own requirements. This plugin does not enforce client presence or synchronize its config itself.

After startup, check BepInEx output for `Compatibility active`. An inactive diagnostic means this layer is not running. Assign supported chests through ChestItemFilter's existing interface, open a chest, then use the existing Stack All button.

## Deposit behavior

1. The open chest gets first chance, respecting its filter and access/ownership checks.
2. The remainder goes to nearby assigned chests before nearby unfiltered chests by default.
3. Full and partial inventories use V+'s existing ownership sweep and native transfers.

Assignments reject mismatched automatic deposits, including items already present as legacy contents. Unfiltered chests retain V+'s existing-item rule. Existing radius, exclusions and ward behavior remain in effect. CIF provides persistence and supported chest registration; ships, carts, graves and unregistered modded containers do not gain assignment support from this mod.

## Configuration

File: `BepInEx/config/wft.SmartChestStorage.cfg`.

| Setting | Default | Effect |
|---|---|---|
| Enabled | true | Enable this compatibility layer. |
| PrioritizeFilteredChests | true | Prioritize nearby assigned chests after the open chest. |
| RespectUnfilteredChestBehavior | true | Preserve normal V+ unfiltered fallback; false means assigned-only. |
| DebugLogging | false | Bounded destination decision logging. |

## Verification and limitations

13 automated groups pass, covering policy/capacity models, exclusions, both eligibility transpiler orders, compiled method lookups and a real-Harmony fixture. These do not simulate Valheim networking. A dedicated-server test of 0.1.0 reported working empty assigned destinations, rejection and overflow; a baseline without the plugin failed nearby empty-chest stacking. The current 0.1.2 release still awaits its final in-game check. Full count conservation and concurrent-player safety are not certified.

MultiUserChest 0.6.2 can grant a stack request without transferring ownership. Unsafe destinations are skipped and may leave items carried; concurrent access with that mod needs real-player verification.

## Source and license

[Corresponding source, build instructions and tests]({{SOURCE_URL}}). Licensed under AGPL-3.0-or-later; see LICENSE. Dependencies and game assemblies are not bundled.

This project was developed with AI assistance.
