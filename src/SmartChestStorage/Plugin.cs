using System;
using System.Runtime.CompilerServices;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.Rendering;

namespace SmartChestStorage;

[BepInPlugin(Guid, Name, Version)]
[BepInDependency(VPlusGuid, BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency(FilterGuid, BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("com.maxsch.valheim.MultiUserChest", BepInDependency.DependencyFlags.SoftDependency)]
public sealed class Plugin : BaseUnityPlugin
{
    public const string Guid = "wft.SmartChestStorage";
    public const string Name = "SmartChestStorage";
    public const string Version = "0.1.2";
    internal const string VPlusGuid = "org.bepinex.plugins.valheim_plus";
    internal const string FilterGuid = "dellarion.valheim.vanillachestitemcategory";
    internal ConfigEntry<bool> Enabled = null!;
    internal ConfigEntry<bool> PrioritizeFilteredChests = null!;
    internal ConfigEntry<bool> RespectUnfilteredChestBehavior = null!;
    internal ConfigEntry<bool> DebugLogging = null!;
    private IDisposable? integration;

    private void Awake()
    {
        Enabled = Config.Bind("General", "Enabled", true, "Enable compatibility for the existing V+ Stack All button. Restart after changing this setting.");
        PrioritizeFilteredChests = Config.Bind("General", "PrioritizeFilteredChests", true, "After trying the open chest, process nearby assigned chests before nearby unfiltered chests.");
        RespectUnfilteredChestBehavior = Config.Bind("General", "RespectUnfilteredChestBehavior", true, "Preserve V+'s existing-item rule for unfiltered chests. False restricts automatic deposits to assigned chests.");
        DebugLogging = Config.Bind("Diagnostics", "DebugLogging", false, "Log bounded, deduplicated destination decisions (at most 40 per sweep).");

        if (!Enabled.Value) { Logger.LogInfo("Disabled; original mods remain in control."); return; }
        if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
        {
            Logger.LogInfo("Dedicated/headless server: no client deposit patches are needed. ChestItemFilter is still required on the server.");
            return;
        }
        if (!Chainloader.PluginInfos.TryGetValue(VPlusGuid, out var vplus) ||
            !Chainloader.PluginInfos.TryGetValue(FilterGuid, out var filter))
        {
            Logger.LogWarning("Compatibility inactive: Valheim Plus and ChestItemFilter must both be installed. Original V+ behavior is unchanged.");
            return;
        }
        if (vplus.Metadata.Version != new System.Version(10, 4, 0, 0) ||
            filter.Metadata.Version != new System.Version(1, 1, 2))
        {
            Logger.LogWarning($"Compatibility inactive: supported V+ 10.4.0.0 / ChestItemFilter 1.1.2; found {vplus.Metadata.Version} / {filter.Metadata.Version}.");
            return;
        }
        try { integration = StartVerifiedIntegration(); }
        catch (Exception exception)
        {
            Logger.LogError("Compatibility was not activated; original mod behavior retained. " + exception);
        }
    }

    // Keep dependency-bound JIT work behind the presence/version guards above.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private IDisposable StartVerifiedIntegration() => Integration.Runtime.Install(this, Logger);

    private void OnDestroy() { integration?.Dispose(); integration = null; }
}
