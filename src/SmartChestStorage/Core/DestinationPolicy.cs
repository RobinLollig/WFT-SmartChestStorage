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

    // Stable partition: retain the original V+ distance order within each group.
    public static List<T> Prioritize<T>(IReadOnlyList<T> candidates, Func<T, bool> assigned)
    {
        var result = new List<T>(candidates.Count);
        var remainder = new List<T>();
        for (int i = 0; i < candidates.Count; i++)
        {
            T item = candidates[i];
            if (assigned(item)) result.Add(item);
            else remainder.Add(item);
        }
        result.AddRange(remainder);
        return result;
    }
}
