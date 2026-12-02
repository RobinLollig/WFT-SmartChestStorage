using System;
using System.Collections.Generic;

namespace SmartChestStorage.Core;

internal static class IngredientPolicy
{
    internal const string DefaultPrefabs = "Carrot,Turnip,Onion,Raspberry,Blueberries,Cloudberry,Mushroom,MushroomBlue,MushroomYellow,MushroomMagecap,MushroomJotunPuffs,MushroomSmokePuff,Vineberry,Fiddleheadfern,Lingonberry,Kale,Poteitr,Honey,RoyalJelly,RawMeat,DeerMeat,NeckTail,FishRaw,SerpentMeat,LoxMeat,WolfMeat,HareMeat,ChickenMeat,BugMeat,AsksvinMeat,VoltureMeat,BoneMawSerpentMeat,BjornMeat";

    internal static HashSet<string> Parse(string value) => PrefabList.Parse(value);

    internal static bool AllowsFoodException(bool enabled, bool foodIgnored, ItemFlags item,
        string prefab, ISet<string> ingredients, bool hotbar, bool protectedSlot) =>
        enabled && foodIgnored && item.Food && !item.Mead && !item.Equipped &&
        !hotbar && !protectedSlot && ingredients.Contains(prefab);
}
