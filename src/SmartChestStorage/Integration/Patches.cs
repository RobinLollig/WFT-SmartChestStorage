using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using ValheimPlus.Configurations;
using ValheimPlus.GameClasses;

namespace SmartChestStorage.Integration;

internal static class Patches
{
    internal static void BeforeFilterTranspiler(ref IEnumerable<CodeInstruction> instructions)
    {
        var b = Runtime.Current!.Bindings;
        instructions = CallBridge.Replace(instructions, new[] { b.VPlusContains }, b.NativeContains, true, false);
    }

    internal static void BeforeVPlusTranspiler(ref IEnumerable<CodeInstruction> instructions)
    {
        var b = Runtime.Current!.Bindings;
        instructions = CallBridge.Replace(instructions, new[] { b.FilterContains }, b.NativeContains, true, false);
    }

    internal static IEnumerable<CodeInstruction> StackAllBridge(IEnumerable<CodeInstruction> instructions)
    {
        var b = Runtime.Current!.Bindings;
        var bridge = AccessTools.DeclaredMethod(typeof(Patches), nameof(Contains));
        return CallBridge.ReplaceItemEligibility(instructions,
            new[] { b.NativeContains, b.FilterContains, b.VPlusContains }, bridge,
            AccessTools.Field(typeof(ItemDrop.ItemData), nameof(ItemDrop.ItemData.m_shared)),
            AccessTools.Field(typeof(ItemDrop.ItemData.SharedData), nameof(ItemDrop.ItemData.SharedData.m_name)));
    }

    internal static bool Contains(Inventory inventory, ItemDrop.ItemData item)
    {
        var runtime = Runtime.Current!;
        if (runtime.Available && Runtime.Call?.AutoStack == true)
        {
            try
            {
                var player = Player.m_localPlayer;
                if (!player || !Runtime.Eligible(player, item)) return false;
                var chest = runtime.Resolve(inventory);
                if (chest && !VanillaChestItemCategory.StorageFilterCompatibility.CanAcceptItem(chest!, item))
                    return false;
                return Inventory_StackAll_Patch.ContainsItemByName(inventory, item.m_shared.m_name);
            }
            catch (Exception exception)
            {
                runtime.Warn("item-admission", "Skipped an unreadable destination/item before transfer: " + exception.Message);
                return false;
            }
        }
        // Preserve CIF's vanilla Stack All check outside the V+ player-deposit scope.
        return runtime.Bindings.OriginalFilterContains(inventory, item.m_shared.m_name);
    }

    internal static void AfterVPlusContains(Inventory __0, string __1, ref bool __result) =>
        Runtime.Current?.Match(__0, __1, ref __result);

    internal static void BeforeStackAll(Inventory __instance, Inventory __0, out StackCall __state)
    {
        var player = Player.m_localPlayer;
        bool auto = player && ReferenceEquals(player.GetInventory(), __0) && Configuration.Current.AutoStack.IsEnabled;
        __state = new StackCall(Runtime.Call, auto);
        Runtime.Call = __state;
    }

    internal static Exception? AfterStackAll(Exception? __exception, StackCall? __state)
    {
        if (__state != null) Runtime.Call = __state.Previous;
        return __exception;
    }

    // This is a postfix on V+'s prefix method, not a second replacement deposit.
    // Let the open chest transfer first. Skip it only if the final access/ownership
    // guard fails; keep SweepStart so V+ can still try safe nearby destinations.
    internal static void AfterVPlusPrefix(Inventory __0, Inventory __1,
        ref Inventory_StackAll_Patch.SweepStart __3, ref bool __result)
    {
        var runtime = Runtime.Current;
        if (runtime?.Available != true || !__result || !__3.Starts) return;
        var open = runtime.OpenChest;
        if (!open || !ReferenceEquals(open!.GetInventory(), __0)) return;
        try
        {
            if (runtime.CanUse(open, Player.m_localPlayer, true)) return;
            runtime.Trace(open, "*", "skipped open chest: unavailable, busy, unowned or access denied");
        }
        catch (Exception exception)
        {
            runtime.Warn("open-chest", "Skipped an unavailable open chest before transfer: " + exception.Message);
        }
        __result = false;
    }

    internal static void BeforeStart(Player __0, out SweepSession? __state)
    {
        __state = Runtime.Discovering;
        var runtime = Runtime.Current;
        if (runtime?.Available != true) return;
        var session = new SweepSession(__0, runtime.Settings);
        runtime.Active = session;
        Runtime.Discovering = session;
    }

    internal static Exception? AfterStart(Exception? __exception, SweepSession? __state)
    {
        Runtime.Discovering = __state;
        if (__exception != null) Runtime.Current?.Finish();
        return __exception;
    }

    internal static void AfterDiscover(GameObject __0, bool __3, ref List<Container> __result) =>
        Runtime.Current?.Discovered(__0, __3, ref __result);

    internal static bool BeforeStackInto(Container __0, Player __1, out Container? __state)
    {
        __state = Runtime.Transferring;
        var runtime = Runtime.Current;
        if (runtime?.Available != true || runtime.Active == null) return true;
        try
        {
            if (runtime.CanUse(__0, __1, true))
            {
                Runtime.Transferring = __0;
                return true;
            }
            if (__0) runtime.Trace(__0, "*", "skipped: unavailable, busy, unowned or access denied");
        }
        catch (Exception exception)
        {
            runtime.Warn("transfer-guard", "Skipped an unavailable destination before transferring anything: " + exception.Message);
        }
        return false;
    }

    internal static Exception? AfterStackInto(Exception? __exception, Container? __state)
    {
        Runtime.Transferring = __state;
        return __exception;
    }

    internal static Exception? AfterFinish(Exception? __exception)
    {
        if (!AutoStackSweep.IsRunning && !AutoStackSweep.IsStacking) Runtime.Current?.Finish();
        return __exception;
    }

    internal static Exception? AfterShutdown(Exception? __exception)
    {
        Runtime.Current?.Finish();
        Runtime.Discovering = null;
        Runtime.Transferring = null;
        Runtime.Call = null;
        return __exception;
    }
}
