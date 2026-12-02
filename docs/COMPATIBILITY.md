# Supported contracts and limitations

**Test release: 0.1.1 ordering awaits a fresh game test.** The 0.1.0 dedicated-server startup/Enforcer join were verified; the user reported empty assigned Stone deposits, wrong-item rejection and overflow worked. Exact item counts and the full multiplayer matrix are unverified. Build success and model tests do not establish multiplayer safety.

Exact supported versions and hashes are in `dependencies.lock.json` in the source distribution. V+ assembly 10.4.0.0 and ChestItemFilter 1.1.2 are mandatory for activation. The game reference is Valheim 1.0.32. Other game versions are unverified even if the required signatures remain available.

## Patch map

| Target | Hook | Purpose |
|---|---|---|
| CIF / V+ StackAll transpilers | Prefix on each transpiler | Normalize the other mod's helper to the native input it expects. |
| Inventory.StackAll | Final transpiler, scope prefix/finalizer | Route the actual incoming ItemData through assignment admission; restore context. |
| V+ Inventory_StackAll_Patch.ContainsItemByName | Postfix | Recognize empty assigned destinations; reject mismatches including legacy contents. |
| V+ Inventory_StackAll_Patch.Prefix | Postfix on the prefix method | Allow open chest first; skip it only on failed ownership/access guard while retaining the sweep state. |
| AutoStackSweep.Start | Prefix/finalizer | Capture operation-local settings and player. |
| InventoryAssistant.GetNearbyChests | Postfix | Stable-partition nearby assigned destinations after the open-chest attempt. |
| AutoStackSweep.StackInto | Prefix/finalizer | Require owner/access/ward/busy checks immediately before transfer. |
| AutoStackSweep.Finish | Finalizer | Clear completed sweep context. |
| ZNet.Shutdown | Finalizer | Clear contexts across disconnects/world changes. |

There is no Update loop, global container registry scan or inventory transfer replacement. Context stores only the current V+ discovery result. Public filter APIs determine assignments; private game fields/methods and dependency patch targets are cached once after contract validation. The internal CIF matching helper is used only to preserve baseline StackAll behavior outside the V+ automatic-deposit scope.

## Admission and ordering

| Destination | Incoming item | Automatic result |
|---|---|---|
| Empty or populated, assigned Stone | Stone | Eligible; native inventory capacity still governs transfer. |
| Assigned Stone, even with legacy Wood | Wood | Rejected. |
| Assigned Stone and Wood | Either assigned prefab | Eligible. |
| Full assigned chest | Assigned item | Native transfer makes no progress; sweep continues. |
| Unfiltered with Stone | Stone | Existing V+ behavior by default. |
| Empty unfiltered | Stone | Existing V+ behavior: no new general dump destination. |

Equipped items and configured V+ exclusions remain excluded. Item checks use actual source ItemData even when two prefabs share a display name. No fixed chest size or stack size is assumed. Per-item and per-destination eligibility do not imply sufficient capacity for the entire stack.

The open chest is tried first through the original native/V+ path, subject to the same authoritative assignment checks and final ownership/access guard. V+ then excludes it from the nearby sweep. Nearby assigned destinations precede nearby unfiltered destinations with stable order inside each group. This prioritizes chests with any relevant assignment, not a new distance sorter. Radius discovery is still V+'s; the initial open chest retains its existing exception to nearby radius. Existing V+ ward-ignore configuration is honored using the same ward-check flags.

## Activation and failure behavior

Missing soft dependencies, wrong versions/hashes, inactive expected transpilers, unknown additional StackAll transpilers or changed member/IL contracts produce a warning and no compatibility activation. Any partially installed SmartChestStorage patches are removed on installation failure. Third-party patches are never removed. Original V+/CIF behavior may itself be incompatible; inactive compatibility does not promise to repair those mods.

General.Enabled and Compatibility.FilterRadiusIntegrationEnabled from CIF must be true. SmartChestStorage.Enabled false bypasses this layer. RespectUnfilteredChestBehavior false is assigned-only mode. PrioritizeFilteredChests false retains original discovery/open-chest order while retaining assignment admission. Debug decisions are deduplicated and capped at 40 per operation.

The fixed binary gates intentionally trade broad compatibility for reviewable behavior. Recheck source, IL, both transpiler orders and real-game tests before changing a version/hash pin. DLLs are never edited on disk.

## Container and multiplayer limits

CIF 1.1.2's default assignment support covers wood, standard/reinforced, blackmetal, private and barrel chest prefabs. Other modded containers require registration by CIF or an integration mod. Ships/carts/graves are not newly supported. Existing unfiltered V+ behavior is retained where V+ already discovers containers. CIF handles modded item prefab assignment and persistence.

SmartChestStorage must be present on every depositing client; it is unnecessary on a headless dedicated server. It does not enforce client versions. Keep V+/CIF deployment requirements separately. Use the same tested Gale Synced profile; these four config values are local defaults, not server-synced by this plugin.

MultiUserChest 0.6.2 is inspected but **not certified**. It can grant stack requests without actual owner transfer. Such destinations are skipped by the compatibility guard, potentially leaving items in the player inventory. No assumption of safe concurrent access follows from that guard. Test manual moves, two-player deposits, remote owners and reconnects before production use.

Manual deposits, withdrawals and crafting-from-chests are not replaced. Their baseline behavior remains controlled by Valheim, V+, CIF and other installed mods; regression checks are still required. Filter assignments persist through CIF's existing ZDO fields/RPC, with no second save format.

## Verification boundary

Automated checks cover pure policy/capacity models (including open-chest-first overflow and rejection), bounded logging, checked IL rewriting, both transpiler orders, actual installed assembly contracts, lack of direct item mutation calls, and a real installed-Harmony nested-prefix probe for the unsafe-open skip in a .NET Framework fixture. They do not execute Unity container transfers or real network synchronization. Use [the manual checklist](MULTIPLAYER-TESTS.md) for all in-game assertions. Research provenance is in the source distribution's `docs/RESEARCH.md`.
