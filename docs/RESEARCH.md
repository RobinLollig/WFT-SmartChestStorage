# Compatibility investigation

Inspected on 2026-12-02 before implementation. See `dependencies.lock.json` for exact SHA256 pins. No dependency or game source is redistributed.

## Evidence

The installed profile contains Grantapher's Valheim Plus package 10.4.0, assembly 10.4.0.0, plugin GUID `org.bepinex.plugins.valheim_plus`, Harmony owner `mod.valheim_plus`. Corresponding official [source tag 10.4.0.0](https://github.com/Grantapher/ValheimPlus/tree/10.4.0.0) resolves to commit `1c3a7cf7391c71a10e0d3d3e7ee95d65db5c971d`. Installed binary contracts were checked independently of source. Game assemblies and existing logs identify Valheim 1.0.32. BepInEx pack is 5.4.2360.

ChestItemFilter was absent from the profile, game installation and inspected caches. The official [package API](https://thunderstore.io/api/experimental/package/Dellarion/ChestItemFilter/) identified 1.1.2 as latest at inspection; a cached package page initially showed 1.0.0. We downloaded the official 1.1.2 archive externally, checked its contents and inspected that assembly. The manifest's website was empty; package documentation linked only the author's [asset repository](https://github.com/dellarion/ValheimModsAssets). No public implementation source repository was identified in the package documentation or author's public repositories. We do not invent one. Findings below come from the actual official DLL, including its informational commit `627c93de35fe4ea8fc7db780adf6d890daf2a24a`.

The package includes `ChestItemFilter.dll` and `VanillaChestItemCategory.dll` (type-forwarding compatibility facade). Its plugin/Harmony identifier remains `dellarion.valheim.vanillachestitemcategory`; namespace remains `VanillaChestItemCategory`.

## Existing button and sweep

V+'s `Inventory_StackAll_Patch.Prefix` wraps `Inventory.StackAll(Inventory,bool)`. Its `SweepStart` state records the initial open-chest transfer; the postfix invokes `AutoStackSweep.Start(Player,Container,int)`. There is no separate closed-inventory button implemented here.

`ValheimPlus.InventoryAssistant.GetNearbyChests(GameObject,float,bool,bool)` supplies nearby loaded chests with existing radius/access/ward checks. `AutoStackSweep.Start` clamps range to 1–50 and excludes the open chest, ships and carts. Its candidate matching calls V+'s `ContainsItemByName(Inventory,string)`, which normally only recognizes existing contents and applies exclusions. Empty assigned chests are lost at this point. Merely patching native StackAll eligibility is insufficient.

The sweep requests `Container.StackAll` / `RPC_RequestStack`, collects grants and waits for ownership. `Finish(int)` invokes `StackInto(Container,Player)`, which loads, calls the game's StackAll and checks save revision. We preserve that entire transfer path. A full destination is not excluded by an all-or-nothing capacity precheck: native AddItem can partially consume the incoming stack even if its return value is false. Reimplementing that logic risks loss or duplication.

The initial 0.1.0 design deferred the open chest to enforce globally assigned-first priority. During actual testing the user requested open-chest-first behavior instead. Version 0.1.1 retains V+'s initial native open-chest transfer, then stable-partitions assignments only in the nearby sweep. A checked postfix on V+'s prefix now suppresses that initial transfer only when the ownership/access/busy guard fails; it retains SweepStart so safe nearby destinations can still be tried. The open chest is never reinserted into discovery.

## Filter API and persistence

Public APIs verified in 1.1.2:

- `StorageFilterCompatibility.TryGetFilter(Container,out StorageFilter)` and `CanAcceptItem(Container,ItemDrop.ItemData)`.
- `StorageFilterRouting.IsExplicitDestination(Container,ItemDrop.ItemData)`; `OrderDestinations` and `Priority` also exist.
- `StorageFilterCore.PrefabId(ItemData)`, `IsSupported`, `RegisterContainerPrefab`.
- `StorageFilterPersistence.Read(ZDO)` and filter `Enabled`, `PrefabIds`, `Accepts`.

Assignments are persisted by CIF in ZDO keys `StorageFilter.Enabled`, `StorageFilter.Version`, `StorageFilter.Items` (newline-delimited prefab IDs), with legacy `StorageFilter.ItemA` / `StorageFilter.ItemB` migration. Its owner-authorized `VCIC_SetFilterV2` RPC handles edits. This project never writes those keys or accesses its internal container registry. It uses public admission APIs and caches one verified internal `ContainsItemOrFilter(Inventory,string)` delegate for untouched non-V+ StackAll behavior.

CIF also patches native inventory admission/moves, container load/open/stack and UI behavior. Filtered transfers require local ownership. Manual inventory behavior remains subject to CIF itself. Supported prefab defaults are `piece_chest_wood`, `piece_chest`, `piece_chest_blackmetal`, `piece_chest_private`, `piece_chest_barrel`; other chest mods require API registration. Increased dimensions need no fixed-size handling in this layer.

## Patch conflict

Both V+ and CIF transpile the native `Inventory.ContainsItemByName` call in StackAll. CIF requires exactly one match and throws on mismatch. Their steady-state order cannot be solved solely with a final postfix. Adapters normalize the earlier helper back to the native call before each existing transpiler; our final checked bridge receives the actual ItemData instead of only its shared display name. This protects aliases from modded items and preserves source-item exclusions.

The startup gate requires both original transpilers already active and rejects unknown additional StackAll transpilers. If a dependency already failed its own startup, this layer stays inactive rather than claiming to fix it. Byte signatures, field/member contracts and exact call counts are checked; changed IL is refused.

## Multiplayer boundary

The hook is client-side. It adds no RPC, ownership change or item mutation. The dedicated server continues the existing game's/dependencies' networking and persistence. Headless loading returns without these compatibility patches. Clients sharing Gale profiles should all receive the same tested package/config; Gale synchronization is distinct from runtime config synchronization.

Installed MultiUserChest 0.6.2 (`com.maxsch.valheim.MultiUserChest`) alters `RPC_RequestStack` and can grant a busy chest without transferring ownership. Its behavior makes an extra owner/access/busy check necessary immediately before the V+ transfer. We skip unsafe transfers; we do not patch MultiUserChest. Manual/concurrent operations across these dependencies are not certified. Real dedicated and locally hosted tests remain required.

## Scope decision

A compatibility layer is sufficient for the inspected contracts, with tightly checked IL adapters needed because both dependencies own the same eligibility call. Open-chest-first ordering is retained in 0.1.1 at the user's request. Replacing filter persistence/UI or building a second storage system would duplicate CIF. An upstream shared integration point would be preferable for broader version support. This build intentionally supports only reviewed binaries.
