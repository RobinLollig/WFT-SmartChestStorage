using System;

namespace SmartChestStorage.Core;

internal static class ContainerPrefabPolicy
{
    internal const string DefaultPrefabs = "rae_bronze_storage_small,rae_bronze_storage_big,rae_iron_storage_small,rae_iron_storage_big,IG_Barrels_Closed_Up,IG_Barrels_Closed_Down,IG_Wood_Crates";

    internal static int Register(string configured, Action<string> register, Action<string, Exception> rejected)
    {
        int count = 0;
        foreach (string prefab in PrefabList.Parse(configured))
        {
            try { register(prefab); count++; }
            catch (ArgumentException exception) { rejected(prefab, exception); }
        }
        return count;
    }
}
