using BepInEx.Logging;
using SmartChestStorage.Core;
using VanillaChestItemCategory;

namespace SmartChestStorage.Integration;

// Registration by prefab ID runs on every peer before world containers spawn.
// CIF continues to own the UI, persistence, RPC validation and inventory hooks.
internal static class ContainerRegistration
{
    internal static void Apply(string configured, ManualLogSource log)
    {
        DependencyIdentity.RequireHash(typeof(StorageFilterCore).Assembly, DependencyIdentity.FilterSha256);
        int count = ContainerPrefabPolicy.Register(configured, StorageFilterCore.RegisterContainerPrefab,
            (prefab, exception) => log.LogWarning("Skipped invalid container prefab '" + prefab + "': " + exception.Message));
        log.LogInfo("Registered " + count + " additional container prefabs with ChestItemFilter.");
    }
}
