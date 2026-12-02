using System;
using System.Reflection;
using BepInEx.Bootstrap;

namespace SmartChestStorage.Integration;

// Optional public EAQS API; no dependency DLL or private inventory layout needed.
internal sealed class SlotProtection
{
    private delegate bool SlotCell(int x, int y, ref string slotId);
    private readonly SlotCell? isSlotCell;
    private readonly bool installed;
    private readonly Action<string> warn;

    internal SlotProtection(Action<string> warn)
    {
        this.warn = warn;
        installed = Chainloader.PluginInfos.TryGetValue(Plugin.EquipmentSlotsGuid, out var plugin);
        if (!installed) return;
        try
        {
            var api = plugin!.Instance.GetType().Assembly.GetType("EquipmentAndQuickSlots.API", true)!;
            var method = api.GetMethod("IsSlotCell", BindingFlags.Public | BindingFlags.Static, null,
                new[] { typeof(int), typeof(int), typeof(string).MakeByRefType() }, null);
            if (method == null || method.ReturnType != typeof(bool))
                throw new MissingMethodException("EquipmentAndQuickSlots.API.IsSlotCell(int,int,ref string)");
            isSlotCell = (SlotCell)method.CreateDelegate(typeof(SlotCell));
        }
        catch (Exception exception) { warn("Ingredient exception disabled: slot protection API unavailable. " + exception.Message); }
    }

    internal bool IsProtected(ItemDrop.ItemData item)
    {
        if (!installed) return false;
        if (isSlotCell == null) return true;
        try
        {
            string id = "";
            return isSlotCell(item.m_gridPos.x, item.m_gridPos.y, ref id);
        }
        catch (Exception exception)
        {
            warn("Ingredient exception skipped: could not check protected slots. " + exception.Message);
            return true;
        }
    }
}
