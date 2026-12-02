using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace SmartChestStorage.Integration;

// Match verified method identities, never instruction offsets. Preserve labels/exception blocks.
internal static class CallBridge
{
    internal static List<CodeInstruction> ReplaceItemEligibility(IEnumerable<CodeInstruction> input,
        IReadOnlyCollection<MethodInfo> from, MethodInfo to, FieldInfo sharedField, FieldInfo nameField)
    {
        var output = new List<CodeInstruction>();
        foreach (var instruction in input) output.Add(new CodeInstruction(instruction));
        int site = -1;
        for (int i = 0; i < output.Count; i++)
        {
            var instruction = output[i];
            if ((instruction.opcode != OpCodes.Call && instruction.opcode != OpCodes.Callvirt) ||
                !(instruction.operand is MethodInfo called) || !Contains(from, called)) continue;
            if (site != -1) throw new InvalidOperationException("Multiple StackAll eligibility calls; refusing an ambiguous patch.");
            site = i;
        }
        if (site < 2 || output[site - 2].opcode != OpCodes.Ldfld || output[site - 1].opcode != OpCodes.Ldfld ||
            !Equals(output[site - 2].operand, sharedField) || !Equals(output[site - 1].operand, nameField))
            throw new InvalidOperationException("StackAll no longer reads item.m_shared.m_name at its eligibility call; compatibility was not applied.");
        // Keep the actual incoming ItemData on the stack. Shared names are not unique
        // across mods and cannot safely enforce food/equipment exclusions on their own.
        output[site - 2].opcode = OpCodes.Nop;
        output[site - 2].operand = null;
        output[site - 1].opcode = OpCodes.Nop;
        output[site - 1].operand = null;
        output[site].opcode = OpCodes.Call;
        output[site].operand = to;
        return output;
    }

    internal static List<CodeInstruction> Replace(IEnumerable<CodeInstruction> input,
        IReadOnlyCollection<MethodInfo> from, MethodInfo to, bool instanceCall, bool requireExactlyOne)
    {
        var output = new List<CodeInstruction>();
        int found = 0;
        foreach (var original in input)
        {
            var instruction = new CodeInstruction(original);
            if ((instruction.opcode == OpCodes.Call || instruction.opcode == OpCodes.Callvirt) &&
                instruction.operand is MethodInfo called && Contains(from, called))
            {
                instruction.opcode = instanceCall ? OpCodes.Callvirt : OpCodes.Call;
                instruction.operand = to;
                found++;
            }
            output.Add(instruction);
        }
        if (requireExactlyOne && found != 1)
            throw new InvalidOperationException("StackAll eligibility call changed: expected exactly one, found " + found + ". No compatibility patch was committed.");
        return output;
    }

    private static bool Contains(IReadOnlyCollection<MethodInfo> methods, MethodInfo method)
    {
        foreach (var candidate in methods) if (candidate == method) return true;
        return false;
    }
}
