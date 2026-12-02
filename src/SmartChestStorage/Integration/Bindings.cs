using System;
using System.Linq;
using System.Reflection;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using ValheimPlus.GameClasses;
using VanillaChestItemCategory;

namespace SmartChestStorage.Integration;

internal sealed class Bindings
{
    internal const string VPlusOwner = "mod.valheim_plus";

    internal readonly MethodInfo StackAll;
    internal readonly MethodInfo NativeContains;
    internal readonly MethodInfo VPlusContains;
    internal readonly MethodInfo FilterContains;
    internal readonly MethodInfo VPlusTranspiler;
    internal readonly MethodInfo FilterTranspiler;
    internal readonly MethodInfo VPlusPrefix;
    internal readonly MethodInfo Start;
    internal readonly MethodInfo Finish;
    internal readonly MethodInfo StackInto;
    internal readonly MethodInfo Discover;
    internal readonly MethodInfo Shutdown;
    internal readonly Func<Inventory, string, bool> OriginalFilterContains;
    internal readonly Func<Container, long, bool> CheckAccess;
    internal readonly AccessTools.FieldRef<Container, ZNetView> NetView;
    internal readonly AccessTools.FieldRef<InventoryGui, Container> CurrentContainer;
    internal readonly ConfigEntry<bool> FiltersEnabled;
    internal readonly ConfigEntry<bool> RadiusIntegrationEnabled;

    internal Bindings()
    {
        Assembly vplus = typeof(AutoStackSweep).Assembly;
        Assembly filter = typeof(StorageFilterCore).Assembly;
        DependencyIdentity.RequireHash(vplus, DependencyIdentity.VPlusSha256);
        DependencyIdentity.RequireHash(filter, DependencyIdentity.FilterSha256);
        Type stackPatch = typeof(Inventory_StackAll_Patch);
        Type filterPatch = filter.GetType("VanillaChestItemCategory.StackAllDestinationPatch", true)!;
        Type discovery = vplus.GetType("ValheimPlus.InventoryAssistant", true)!;
        StackAll = Require(typeof(Inventory), "StackAll", typeof(Inventory), typeof(bool));
        NativeContains = Require(typeof(Inventory), "ContainsItemByName", typeof(string));
        VPlusContains = Require(stackPatch, "ContainsItemByName", typeof(Inventory), typeof(string));
        FilterContains = Require(typeof(StorageFilterCompatibility), "ContainsItemOrFilter", typeof(Inventory), typeof(string));
        VPlusTranspiler = Require(stackPatch, "Transpiler", typeof(System.Collections.Generic.IEnumerable<CodeInstruction>));
        FilterTranspiler = Require(filterPatch, "Transpiler", typeof(System.Collections.Generic.IEnumerable<CodeInstruction>));
        VPlusPrefix = Require(stackPatch, "Prefix", typeof(Inventory), typeof(Inventory), typeof(bool).MakeByRefType(), typeof(Inventory_StackAll_Patch.SweepStart).MakeByRefType());
        Start = Require(typeof(AutoStackSweep), "Start", typeof(Player), typeof(Container), typeof(int));
        Finish = Require(typeof(AutoStackSweep), "Finish", typeof(int));
        StackInto = Require(typeof(AutoStackSweep), "StackInto", typeof(Container), typeof(Player));
        Discover = Require(discovery, "GetNearbyChests", typeof(GameObject), typeof(float), typeof(bool), typeof(bool));
        Shutdown = Require(typeof(ZNet), "Shutdown", typeof(bool));
        OriginalFilterContains = (Func<Inventory, string, bool>)FilterContains.CreateDelegate(typeof(Func<Inventory, string, bool>));
        CheckAccess = (Func<Container, long, bool>)Require(typeof(Container), "CheckAccess", typeof(long)).CreateDelegate(typeof(Func<Container, long, bool>));
        NetView = AccessTools.FieldRefAccess<Container, ZNetView>("m_nview");
        CurrentContainer = AccessTools.FieldRefAccess<InventoryGui, Container>("m_currentContainer");
        var config = Chainloader.PluginInfos[Plugin.FilterGuid].Instance.Config;
        if (!config.TryGetEntry("General", "Enabled", out ConfigEntry<bool> enabled) ||
            !config.TryGetEntry("Compatibility", "FilterRadiusIntegrationEnabled", out ConfigEntry<bool> radius))
            throw new InvalidOperationException("ChestItemFilter configuration contract is unavailable.");
        FiltersEnabled = enabled;
        RadiusIntegrationEnabled = radius;

        var patchInfo = Harmony.GetPatchInfo(StackAll);
        if (patchInfo == null || !patchInfo.Transpilers.Any(p => p.owner == Plugin.FilterGuid && p.PatchMethod == FilterTranspiler))
            throw new InvalidOperationException("ChestItemFilter's StackAll patch is not active. Resolve its startup error before enabling SmartChestStorage.");
        if (!patchInfo.Transpilers.Any(p => p.owner == VPlusOwner && p.PatchMethod == VPlusTranspiler))
            throw new InvalidOperationException("V+'s expected StackAll patch is not active.");
        var otherTranspilers = patchInfo.Transpilers.Where(p => p.owner != Plugin.FilterGuid && p.owner != VPlusOwner).ToArray();
        if (otherTranspilers.Length != 0)
            throw new InvalidOperationException("Unverified Inventory.StackAll transpiler(s): " + string.Join(", ", otherTranspilers.Select(p => p.owner)));
        if (StackAll.ReturnType != typeof(int) || NativeContains.ReturnType != typeof(bool))
            throw new InvalidOperationException("The game StackAll contract has changed.");
    }

    private static MethodInfo Require(Type type, string name, params Type[] args) =>
        AccessTools.DeclaredMethod(type, name, args) ?? throw new MissingMethodException(type.FullName, name);

}
