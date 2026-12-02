using System;
using System.Collections.Generic;

namespace SmartChestStorage.Core;

internal static class IngredientPolicy
{
    internal const string DefaultPrefabs = "Carrot,Turnip,Onion,Raspberry,Blueberries,Cloudberry,Mushroom,MushroomBlue,MushroomYellow,MushroomMagecap,MushroomJotunPuffs,MushroomSmokePuff,Vineberry,Fiddleheadfern,Lingonberry,Kale,Poteitr,Honey,RoyalJelly,RawMeat,DeerMeat,NeckTail,FishRaw,SerpentMeat,LoxMeat,WolfMeat,HareMeat,ChickenMeat,BugMeat,AsksvinMeat,VoltureMeat,BoneMawSerpentMeat,BjornMeat";

    internal static HashSet<string> Parse(string value)
    {
        var result = new HashSet<string>(StringComparer.Ordinal);
        foreach (var part in (value ?? "").Replace(';', ',').Split(','))
        {
            string id = part.Trim();
            if (id.Length > 0) result.Add(id);
        }
        return result;
    }

    internal static bool AllowsFoodException(bool enabled, bool foodIgnored, ItemFlags item,
        string prefab, ISet<string> ingredients, bool hotbar, bool protectedSlot) =>
        enabled && foodIgnored && item.Food && !item.Mead && !item.Equipped &&
        !hotbar && !protectedSlot && ingredients.Contains(prefab);
}
