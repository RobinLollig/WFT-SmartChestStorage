using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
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
    internal const string VPlusSha256 = "9f6070177a0c58a2edb598b78a7e444dab533d87855c5ecc476e2be244aaae6b";
    internal const string FilterSha256 = "4c8daf21d204fea3a743bf8c98ead59238a1ee7ee1eae709df3691f23fc0ecbe";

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
        RequireHash(vplus, VPlusSha256);
        RequireHash(filter, FilterSha256);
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

    private static void RequireHash(Assembly assembly, string expected)
    {
        using var sha = SHA256.Create();
        using var stream = File.OpenRead(assembly.Location);
        string actual = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
        if (!string.Equals(actual, expected, StringComparison.Ordinal))
            throw new InvalidOperationException("Unverified binary for " + assembly.GetName().Name + ". This build supports the recorded official package only.");
    }
}
