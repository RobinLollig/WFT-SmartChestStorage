using System;
using System.Collections.Generic;

namespace SmartChestStorage.Core;

internal readonly struct ItemFlags
{
    public readonly bool Equipped;
    public readonly bool Equipment;
    public readonly bool Ammo;
    public readonly bool Food;
    public readonly bool Mead;

    public ItemFlags(bool equipped, bool equipment, bool ammo, bool food, bool mead)
    {
        Equipped = equipped;
        Equipment = equipment;
        Ammo = ammo;
        Food = food;
        Mead = mead;
    }
}

internal readonly struct Exclusions
{
    public readonly bool Equipment;
    public readonly bool Ammo;
    public readonly bool Food;
    public readonly bool Mead;

    public Exclusions(bool equipment, bool ammo, bool food, bool mead)
    {
        Equipment = equipment;
        Ammo = ammo;
        Food = food;
        Mead = mead;
    }

    public bool Rejects(ItemFlags item, bool allowFoodIngredient = false) => item.Equipped ||
        (Equipment && item.Equipment) || (Ammo && item.Ammo) ||
        (Food && item.Food && !allowFoodIngredient) || (Mead && item.Mead);
}

internal enum DestinationKind
{
    AssignedMatch,
    AssignedMismatch,
    Unfiltered
}

internal static class DestinationPolicy
{
    // Admission is authoritative: legacy contents never override a filter rejection.
    public static bool Accepts(DestinationKind kind, bool originalMatch, bool preserveUnfiltered) =>
        kind == DestinationKind.AssignedMatch ||
        (kind == DestinationKind.Unfiltered && preserveUnfiltered && originalMatch);

    // Stable within each rank; assignment priority remains stronger than stack priority.
    public static List<T> Prioritize<T>(IReadOnlyList<T> candidates, Func<T, bool> assigned,
        Func<T, bool>? partial = null)
    {
        var groups = new[] { new List<T>(), new List<T>(), new List<T>(), new List<T>() };
        for (int i = 0; i < candidates.Count; i++)
        {
            T item = candidates[i];
            int rank = (assigned(item) ? 0 : 2) + (partial?.Invoke(item) == true ? 0 : 1);
            groups[rank].Add(item);
        }
        var result = new List<T>(candidates.Count);
        foreach (var group in groups) result.AddRange(group);
        return result;
    }

    // Matches Inventory.FindFreeStackItem; variant is not part of native stacking.
    public static bool CanMerge(string incomingName, int incomingQuality, int incomingWorldLevel,
        int incomingMaxStack, string storedName, int storedQuality, int storedWorldLevel,
        int storedStack, int storedMaxStack) =>
        incomingMaxStack > 1 && incomingName == storedName && incomingQuality == storedQuality &&
        incomingWorldLevel == storedWorldLevel && storedStack > 0 && storedStack < storedMaxStack;
}
