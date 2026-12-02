using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;
using SmartChestStorage.Core;
using UnityEngine;
using ValheimPlus.Configurations;
using ValheimPlus.GameClasses;
using VanillaChestItemCategory;

namespace SmartChestStorage.Integration;

internal sealed class Runtime : IDisposable
{
    internal static Runtime? Current;
    internal readonly Bindings Bindings;
    internal readonly Plugin Settings;
    private readonly Harmony harmony = new Harmony(Plugin.Guid);
    private readonly ManualLogSource log;
    private readonly HashSet<string> warnings = new HashSet<string>();
    private readonly SlotProtection slots;
    private string? ingredientConfig;
    private HashSet<string> ingredientPrefabs = new HashSet<string>(StringComparer.Ordinal);
    internal bool Ready;
    internal SweepSession? Active;
    [ThreadStatic] internal static SweepSession? Discovering;
    [ThreadStatic] internal static Container? Transferring;
    [ThreadStatic] internal static StackCall? Call;

    private Runtime(Plugin settings, ManualLogSource log)
    {
        Settings = settings;
        this.log = log;
        Bindings = new Bindings();
        slots = new SlotProtection(message => Warn("food-slot-protection", message));
    }

    internal static IDisposable Install(Plugin settings, ManualLogSource log)
    {
        var runtime = new Runtime(settings, log);
        Current = runtime;
        try
        {
            runtime.ApplyPatches();
            runtime.Ready = true;
            log.LogInfo("Compatibility active: V+ 10.4.0.0 + ChestItemFilter 1.1.2. Existing ownership requests and game transfers retained. Multiplayer tests are still required.");
            return runtime;
        }
        catch { runtime.Dispose(); throw; }
    }

    private static HarmonyMethod Hook(string name, int priority = Priority.Normal, string[]? after = null)
    {
        var method = new HarmonyMethod(AccessTools.DeclaredMethod(typeof(Patches), name)) { priority = priority };
        if (after != null) method.after = after;
        return method;
    }

    private void ApplyPatches()
    {
        // Both existing transpilers expect the same native call. Normalize their input,
        // then install one final bridge after both. No third-party DLL is edited.
        harmony.Patch(Bindings.FilterTranspiler, prefix: Hook(nameof(Patches.BeforeFilterTranspiler)));
        harmony.Patch(Bindings.VPlusTranspiler, prefix: Hook(nameof(Patches.BeforeVPlusTranspiler)));
        harmony.Patch(Bindings.VPlusContains, postfix: Hook(nameof(Patches.AfterVPlusContains)));
        harmony.Patch(Bindings.VPlusPrefix, postfix: Hook(nameof(Patches.AfterVPlusPrefix)));
        harmony.Patch(Bindings.Start, prefix: Hook(nameof(Patches.BeforeStart)), finalizer: Hook(nameof(Patches.AfterStart)));
        harmony.Patch(Bindings.Discover, postfix: Hook(nameof(Patches.AfterDiscover), Priority.Last));
        harmony.Patch(Bindings.StackInto, prefix: Hook(nameof(Patches.BeforeStackInto)), finalizer: Hook(nameof(Patches.AfterStackInto)));
        harmony.Patch(Bindings.Finish, finalizer: Hook(nameof(Patches.AfterFinish)));
        harmony.Patch(Bindings.Shutdown, finalizer: Hook(nameof(Patches.AfterShutdown)));
        harmony.Patch(Bindings.StackAll,
            prefix: Hook(nameof(Patches.BeforeStackAll), Priority.First),
            finalizer: Hook(nameof(Patches.AfterStackAll)),
            transpiler: Hook(nameof(Patches.StackAllBridge), Priority.Last, new[] { Plugin.FilterGuid, Bindings.VPlusOwner }));
    }

    internal bool Available => Ready && Settings.Enabled.Value &&
        Bindings.FiltersEnabled.Value && Bindings.RadiusIntegrationEnabled.Value;

    internal Container? OpenChest => InventoryGui.instance ? Bindings.CurrentContainer(InventoryGui.instance) : null;

    internal static Exclusions ReadExclusions()
    {
        var c = Configuration.Current.AutoStack;
        return new Exclusions(c.autoStackAllIgnoreEquipment, c.ignoreAmmo, c.ignoreFood, c.ignoreMead);
    }

    internal static bool Eligible(Player player, ItemDrop.ItemData item)
    {
        if (item == null || item.m_shared == null || item.m_stack <= 0) return false;
        var exclusions = ReadExclusions();
        var flags = new ItemFlags(player.IsItemEquiped(item), item.IsEquipable(),
            ItemDataExtensions.IsAmmo(item), ItemDataExtensions.IsFood(item), ItemDataExtensions.IsMead(item));
        bool ingredient = Current?.AllowsIngredient(item, flags, exclusions.Food) == true;
        return !exclusions.Rejects(flags, ingredient);
    }

    private bool AllowsIngredient(ItemDrop.ItemData item, ItemFlags flags, bool foodIgnored)
    {
        if (!Settings.AllowFoodIngredients.Value || !foodIgnored || !flags.Food || flags.Mead || flags.Equipped) return false;
        // The game identifies bound hotbar items by row zero, regardless of width.
        if (item.m_gridPos.y == 0) return false;
        string configured = Settings.FoodIngredientPrefabs.Value;
        if (!string.Equals(configured, ingredientConfig, StringComparison.Ordinal))
        {
            ingredientPrefabs = IngredientPolicy.Parse(configured);
            ingredientConfig = configured;
        }
        string prefab = StorageFilterCore.PrefabId(item);
        if (!ingredientPrefabs.Contains(prefab)) return false;
        return IngredientPolicy.AllowsFoodException(true, foodIgnored, flags, prefab,
            ingredientPrefabs, false, slots.IsProtected(item));
    }

    private bool HasIngredientMatch(Inventory inventory, Player player, string sharedName)
    {
        foreach (var item in player.GetInventory().GetAllItems())
        {
            if (item.m_shared?.m_name != sharedName || !Eligible(player, item)) continue;
            var flags = new ItemFlags(player.IsItemEquiped(item), item.IsEquipable(),
                ItemDataExtensions.IsAmmo(item), ItemDataExtensions.IsFood(item), ItemDataExtensions.IsMead(item));
            if (!AllowsIngredient(item, flags, ReadExclusions().Food)) continue;
            string prefab = StorageFilterCore.PrefabId(item);
            // Bypass only the food exclusion, retaining an existing matching item
            // for unfiltered destinations. Never use a display-name alias alone.
            if (inventory.GetAllItems().Any(existing => StorageFilterCore.PrefabId(existing) == prefab)) return true;
        }
        return false;
    }

    internal Container? Resolve(Inventory inventory)
    {
        if (Transferring && ReferenceEquals(Transferring!.GetInventory(), inventory)) return Transferring;
        if (Discovering != null && Discovering.Containers.TryGetValue(inventory, out var chest)) return chest;
        if (Call?.AutoStack == true)
        {
            var open = OpenChest;
            if (open && ReferenceEquals(open!.GetInventory(), inventory)) return open;
        }
        return null;
    }

    internal void Match(Inventory inventory, string sharedName, ref bool result)
    {
        if (!Available) return;
        var player = Player.m_localPlayer;
        if (!player) return;
        var chest = Resolve(inventory);
        if (!chest) return;
        try
        {
            bool filtered = StorageFilterCompatibility.TryGetFilter(chest!, out _);
            DestinationKind kind = DestinationKind.Unfiltered;
            if (filtered)
            {
                kind = DestinationKind.AssignedMismatch;
                foreach (var item in player.GetInventory().GetAllItems())
                {
                    if (item.m_shared?.m_name == sharedName && Eligible(player, item) &&
                        StorageFilterCompatibility.CanAcceptItem(chest!, item))
                    {
                        kind = DestinationKind.AssignedMatch;
                        break;
                    }
                }
            }
            bool preserve = Active?.PreserveUnfiltered ?? Settings.RespectUnfilteredChestBehavior.Value;
            if (!filtered && preserve && !result) result = HasIngredientMatch(inventory, player, sharedName);
            result = DestinationPolicy.Accepts(kind, result, preserve);
            Trace(chest!, sharedName, result ? "accepted " + kind : "rejected " + kind);
        }
        catch (Exception exception)
        {
            // An unreadable assignment never becomes an implicit permission to deposit.
            result = false;
            Warn("filter-read", "Skipped an unreadable filter; no transfer was attempted: " + exception.Message);
        }
    }

    internal bool CanUse(Container chest, Player player, bool requireOwner)
    {
        if (!chest || !player) return false;
        var view = Bindings.NetView(chest);
        if (!view || !view.IsValid() || (requireOwner && !view.IsOwner())) return false;
        if (!Bindings.CheckAccess(chest, player.GetPlayerID())) return false;
        if (!Configuration.Current.AutoStack.autoStackAllIgnorePrivateAreaCheck &&
            !PrivateArea.CheckAccess(chest.transform.position, 0f, false, true)) return false;
        // MultiUserChest can grant without transferring ownership. Never write then,
        // and never use its shared-open behavior to write into someone else's busy chest.
        if (chest.IsInUse() && !(view.IsOwner() && chest == OpenChest)) return false;
        return true;
    }

    internal void Discovered(GameObject target, bool includeVehicles, ref List<Container> containers)
    {
        var session = Discovering;
        if (session == null || includeVehicles || !session.Player || target != session.Player.gameObject) return;
        // V+ already tried the open chest and excludes it from this nearby sweep.
        // Prioritize assignments only among the remaining nearby destinations.
        foreach (var chest in containers)
            if (chest && chest.GetInventory() != null) session.Containers[chest.GetInventory()] = chest;
        if (!session.Prioritize && !session.PreferPartial) return;
        var items = session.Player.GetInventory().GetAllItems().Where(i => Eligible(session.Player, i)).ToArray();
        containers = DestinationPolicy.Prioritize(containers, chest =>
        {
            if (!chest || !session.Prioritize) return false;
            try { return items.Any(item => StorageFilterRouting.IsExplicitDestination(chest, item)); }
            catch (Exception exception)
            {
                Warn("priority", "Could not rank a chest; keeping it in the fallback group: " + exception.Message);
                return false;
            }
        }, chest =>
        {
            if (!session.PreferPartial || !chest) return false;
            try
            {
                var inventory = chest.GetInventory();
                if (inventory == null) return false;
                bool filtered = StorageFilterCompatibility.TryGetFilter(chest, out _);
                if (!filtered && !session.PreserveUnfiltered) return false;
                foreach (var item in items)
                {
                    if (!StorageFilterCompatibility.CanAcceptItem(chest, item)) continue;
                    foreach (var stored in inventory.GetAllItems())
                        if (stored.m_shared != null && DestinationPolicy.CanMerge(
                            item.m_shared.m_name, item.m_quality, item.m_worldLevel, item.m_shared.m_maxStackSize,
                            stored.m_shared.m_name, stored.m_quality, stored.m_worldLevel,
                            stored.m_stack, stored.m_shared.m_maxStackSize)) return true;
                }
            }
            catch (Exception exception)
            {
                Warn("partial-priority", "Could not inspect partial stacks; retaining normal priority: " + exception.Message);
            }
            return false;
        });
    }

    internal void Trace(Container chest, string item, string reason)
    {
        if (!Settings.DebugLogging.Value) return;
        var budget = Active?.Budget ?? Call?.Budget;
        if (budget == null) return;
        string key = chest.GetInstanceID() + ":" + item + ":" + reason;
        if (budget.Allow(key)) log.LogInfo("Deposit " + Utils.GetPrefabName(chest.gameObject) + " / " + item + ": " + reason);
    }

    internal void Warn(string key, string message) { if (warnings.Add(key)) log.LogWarning(message); }

    internal void Finish()
    {
        if (Active != null && Settings.DebugLogging.Value && Active.Budget.Suppressed > 0)
            log.LogInfo("Suppressed " + Active.Budget.Suppressed + " additional unique destination decisions.");
        Active = null;
    }

    public void Dispose()
    {
        Ready = false;
        try { harmony.UnpatchSelf(); }
        finally
        {
            Active = null; Discovering = null; Transferring = null; Call = null;
            if (Current == this) Current = null;
        }
    }
}

internal sealed class SweepSession
{
    internal readonly Player Player;
    internal readonly bool Prioritize;
    internal readonly bool PreferPartial;
    internal readonly bool PreserveUnfiltered;
    internal readonly Dictionary<Inventory, Container> Containers = new Dictionary<Inventory, Container>();
    internal readonly DecisionBudget Budget = new DecisionBudget();

    internal SweepSession(Player player, Plugin settings)
    {
        Player = player;
        Prioritize = settings.PrioritizeFilteredChests.Value;
        PreferPartial = settings.PreferPartialStacks.Value;
        PreserveUnfiltered = settings.RespectUnfilteredChestBehavior.Value;
    }
}

internal sealed class StackCall
{
    internal readonly StackCall? Previous;
    internal readonly bool AutoStack;
    internal readonly DecisionBudget Budget = new DecisionBudget();
    internal StackCall(StackCall? previous, bool autoStack) { Previous = previous; AutoStack = autoStack; }
}
