# Repeatable game and multiplayer validation

Status: **all cases below remain NOT RUN unless noted here**. On 2026-12-02, the dedicated server and client loaded CIF 1.1.2, SmartChestStorage activated on the client, and Enforcer accepted the join. The user reported the empty assigned Stone / open unfiltered chest priority smoke test worked; logs confirm Stone accepted AssignedMatch. Exact before/after counts were not supplied, so conservation is unverified. This does not mark the six-chest, persistence or concurrency cases as passed.

Run the remaining matrix in a copied world and cloned Gale profile. Record versions, DLL hashes, configs, date, tester, hosting mode, client/server logs and result for each case. Run with DebugLogging enabled during diagnostics, then repeat representative cases with it disabled.

## Baseline without SmartChestStorage — 2026-12-02

SmartChestStorage was removed from the client loading path. Gale-managed ChestItemFilter 1.1.2 remained installed, with V+ 10.4.0.0, EquipmentAndQuickSlots 3.2.2 and ValheimCommunityPatch 0.49.0. Fresh client startup confirmed no SmartChestStorage plugin loaded; Enforcer accepted the join. V+ logged that its Inventory_StackAll_Patch could not be applied. The user then reported that the closed, empty assigned chest did not receive the items during the nearby Stack All test. This supports needing the compatibility layer for this configuration; it is a user-observed result, not an independently counted network-conservation test. Restoring/testing 0.1.1 was deferred at the user's request to proceed with publication.

## Conservation method

1. Use known starting counts in two player inventories and every involved chest. Disable unrelated resource production/consumption during the measurement.
2. Count by prefab and quality (and relevant item custom-data identity), not localized display name. Record player A + player B + all destinations before each action.
3. Perform exactly one described action. Wait for the sweep and synchronization to settle, then recount from both clients.
4. Require the total per identity to be unchanged, excluded items unchanged, and each movement to respect assignments and permissions. Log expected remainder when capacity is insufficient.
5. Reopen chests and reconnect before final recount. Restart the server for persistence cases. A temporary client display match is insufficient evidence of conservation.

Use the native Stack All button with a chest open. In 0.1.1 the open chest takes priority, subject to its filter; nearby assigned chests receive the remainder. The original 0.1.0 assigned-before-open result is historical and does not verify this new order. The user also reported wrong-item rejection and partial overflow working in 0.1.0; exact counts were not supplied.

## Storage matrix

| Case | Setup/action | Required observation |
|---|---|---|
| Six stone chests | Assign all six Stone, fill four, completely empty two; carry Stone. | Empty assigned chests fill; full ones do not stop the sweep. |
| All six empty | Empty all six while retaining assignments. | Stone still distributes with conservation. |
| Multiple resources | Carry Stone/Wood/Resin with separate assigned chests. | Each goes only to matching assignments. |
| Multiple assignments | One chest accepts Stone and Wood, another only Stone. | Both resources accepted where assigned; unrelated resource rejected. |
| Legacy mismatch | Assign Stone to a chest already containing Wood. | Automatic Wood rejected even when it could stack. |
| Mixed fallback | Open a chest that cannot take Stone; nearby assigned empty Stone plus unfiltered populated Stone and empty unfiltered chest. | Nearby assigned first, populated fallback next, empty unfiltered untouched. |
| Open chest priority | Open unfiltered Stone chest with capacity before depositing near assigned empty Stone chest. | Open chest takes fitting Stone first; assigned chest receives only the remainder. |
| Open partial overflow | Leave room for 5 Stone in the open chest, carry 20; nearby empty assigned Stone chest. | 5 go into open chest, 15 into assigned chest; combined count unchanged. |
| Open filter mismatch | Open a Wood-assigned chest with legacy Stone; carry Stone, nearby empty Stone-assigned chest. | Open chest rejects Stone despite legacy contents; nearby assigned chest receives it. |
| Partial stack | One partial Stone stack and only a few units of free space. | Fit units move; exact remainder continues to another destination or stays carried. |
| Increased dimensions | Repeat with V+ expanded chest rows/columns. | All actual available slots work; no fixed vanilla limit. |
| Full room | All eligible destinations completely full. | No loss/duplication; carried remainder stays intact. |
| Modded aliases | Two modded prefabs with same shared display name, different assignments. | Prefab-specific routing, no cross-admission. |
| Chest types | Repeat on each CIF-supported type, plus a registered modded chest. | Native capacity and assignment rules preserved. Unsupported types do not gain fabricated filters. |
| Manual regression | Drag allowed/disallowed items, withdraw, split, move partial stacks. | No regression beyond documented CIF baseline; conserve totals. |
| Crafting regression | Use V+ crafting-from-chests before and after deposits. | Same eligible material access; count consumed recipe ingredients separately. |

## Access and network matrix

Run all cases first on a dedicated server with two clients, then in locally hosted multiplayer with a remote client. Repeat with the actual WFT mod list, including MultiUserChest 0.6.2; also isolate without it when diagnosing.

| Case | Setup/action | Required observation |
|---|---|---|
| Protected chest | Private chest owned by another player; unauthorized ward; allowed ward. | Access denied stays denied; allowed transfers work according to V+ settings. |
| Radius boundary | Nearby chests just inside/outside V+ radius, with an open chest held constant. | Nearby discovery follows existing radius; record original-open exception separately. |
| Exclusions | Toggle V+ ignoreEquipment/Ammo/Food/Mead and carry equipped items. | Every excluded source remains carried. Include aliased modded items. |
| Concurrent deposits | Two clients click at once into the same nearly full assigned chest, repeat 20 times. | Exact combined conservation after reconnect; no invalid assignment or unsafe write. Skipped transfers may remain carried. |
| Busy shared chest | One client keeps chest open while another deposits with MultiUserChest. | Non-owner/busy unsafe destination skipped; no duplication from remote inventory synchronization. |
| Ownership change | Remote owner then local owner, move out/in of zone, repeat deposit. | No write without actual local ownership/access; subsequent safe attempt works. |
| Disconnect/despawn | Disconnect depositing client during grant/wait/transfer; unload/destroy a destination. | No stale sweep across reconnect/world changes; counts conserved after stabilization. |
| Restart | Assign, empty, save and restart server, then deposit. | Assignments persist through CIF and empty chests still qualify. |
| Reconnect | Reconnect both clients after assignment and transfers. | Same filters and counts observed by both clients. |

## Dependency and configuration matrix

- [ ] Correct versions: log shows compatibility active with no dependency patch errors.
- [ ] Remove each dependency separately in a cloned profile: warning/inactive, no SmartChestStorage patch exception, baseline available where dependency allows it.
- [ ] Substitute a changed dependency binary: fail closed with inactive diagnostic.
- [ ] Verify CIF's own StackAll transpiler was active before activation. A failed CIF startup is a dependency failure, not a passing SmartChestStorage test.
- [ ] Add a conflicting StackAll transpiler in an isolated test profile: refuse activation rather than guess.
- [ ] Enabled false, CIF General.Enabled false, and CIF FilterRadiusIntegrationEnabled false: compatibility bypassed; document actual dependency baseline.
- [ ] PrioritizeFilteredChests false: assignment admission retained, original open/discovery order retained.
- [ ] RespectUnfilteredChestBehavior false: assigned-only; no unfiltered fallback.
- [ ] DebugLogging true: decisions capped/deduplicated; no per-frame output.
- [ ] One client missing SmartChestStorage: demonstrate lack of enforcement, then ensure all depositing clients receive it through Gale Synced.
- [ ] Verify headless server has no SmartChestStorage deposit hooks; do not infer V+/CIF server requirements from this.

## Automated coverage (separate evidence)

The console suite exercises destination policy, stable nearby ordering, open-chest-first/overflow/rejection models, six-chest/partial-capacity abstract models, 500 seeded conservation models, exclusion flags, bounded logging, both IL transpiler orders, instruction metadata preservation, ambiguous-IL rejection and exact assembly contracts. A separate .NET Framework process probes skipping an unsafe open transfer while preserving the original sweep postfix with the installed Harmony build. These checks are recorded in `artifacts/test-results.txt`; none replaces the cases above.
