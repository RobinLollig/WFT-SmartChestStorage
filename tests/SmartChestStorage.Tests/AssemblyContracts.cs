using System.Security.Cryptography;
using Mono.Cecil;
using Mono.Cecil.Cil;
using SmartChestStorage.Core;

namespace SmartChestStorage.Tests;

internal static class AssemblyContracts
{
    internal static void Check(string[] paths)
    {
        using var game = AssemblyDefinition.ReadAssembly(Path.Combine(paths[0], "assembly_valheim.dll"));
        using var vplus = AssemblyDefinition.ReadAssembly(paths[1]);
        using var cif = AssemblyDefinition.ReadAssembly(paths[2]);
        using var mod = AssemblyDefinition.ReadAssembly(paths[3]);
        if (paths.Length >= 5 && paths[4] != "-")
        {
            using var equipmentSlots = AssemblyDefinition.ReadAssembly(paths[4]);
            var api = equipmentSlots.MainModule.Types.Single(t => t.FullName == "EquipmentAndQuickSlots.API");
            var slot = api.Methods.Single(m => m.Name == "IsSlotCell");
            Program.Assert(api.IsPublic && slot.IsPublic && slot.IsStatic && slot.ReturnType.FullName == "System.Boolean");
            Program.Assert(slot.Parameters.Select(p => p.ParameterType.FullName).SequenceEqual(new[] { "System.Int32", "System.Int32", "System.String&" }));
            var consumer = mod.MainModule.Types.Single(t => t.FullName == "SmartChestStorage.Integration.SlotProtection");
            Program.Assert(consumer.Methods.Single(m => m.IsConstructor).Body.Instructions.Any(i => i.Operand as string == "IsSlotCell"));
        }
        if (paths.Length >= 6)
        {
            using var odin = AssemblyDefinition.ReadAssembly(paths[5]);
            var strings = Types(odin.MainModule.Types).SelectMany(t => t.Methods).Where(m => m.HasBody)
                .SelectMany(m => m.Body.Instructions).Where(i => i.OpCode.Code == Code.Ldstr)
                .Select(i => (string)i.Operand).ToHashSet(StringComparer.Ordinal);
            foreach (var id in PrefabList.Parse(ContainerPrefabPolicy.DefaultPrefabs))
                Program.Assert(strings.Contains(id), "Container prefab not found in installed OdinArchitect: " + id);
        }
        var filterCore = cif.MainModule.Types.Single(t => t.FullName == "VanillaChestItemCategory.StorageFilterCore");
        var register = filterCore.Methods.Single(m => m.Name == "RegisterContainerPrefab");
        Program.Assert(filterCore.IsPublic && register.IsPublic && register.IsStatic && register.ReturnType.FullName == "System.Void");
        Program.Assert(register.Parameters.Count == 1 && register.Parameters[0].ParameterType.FullName == "System.String");
        var plugin = mod.MainModule.Types.Single(t => t.FullName == "SmartChestStorage.Plugin");
        var awake = plugin.Methods.Single(m => m.Name == "Awake").Body.Instructions;
        int registration = awake.IndexOf(awake.Single(i => i.Operand is MethodReference m && m.Name == "StartContainerSupport"));
        int headless = awake.IndexOf(awake.Single(i => i.Operand is MethodReference m && m.Name == "get_graphicsDeviceType"));
        Program.Assert(registration < headless, "Container registration must run before the headless return");
        CheckCompiledLookups(game, vplus, cif, mod);
        var patchType = mod.MainModule.Types.Single(t => t.FullName == "SmartChestStorage.Integration.Patches");
        var openGuard = patchType.Methods.Single(m => m.Name == "AfterVPlusPrefix");
        Program.Assert(openGuard.Body.Instructions.Any(i => i.Operand is MethodReference m && m.Name == "CanUse"), "open chest must retain the access/ownership guard");
        Program.Assert(!openGuard.Body.Instructions.Any(i => i.Operand is FieldReference f && f.Name == "PrioritizeFilteredChests"), "nearby priority must not defer the open chest");
        var runtime = mod.MainModule.Types.Single(t => t.FullName == "SmartChestStorage.Integration.Runtime");
        Program.Assert(!runtime.Fields.Any(f => f.Name == "DeferredOpen"), "the open chest must not be reinserted into the nearby priority sweep");
        Program.Assert(Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(paths[1]))).Equals("9F6070177A0C58A2EDB598B78A7E444DAB533D87855C5ECC476E2BE244AAAE6B", StringComparison.Ordinal));
        Program.Assert(Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(paths[2]))).Equals("4C8DAF21D204FEA3A743BF8C98EAD59238A1EE7EE1EAE709DF3691F23FC0ECBE", StringComparison.Ordinal));
        var inventory = game.MainModule.Types.Single(t => t.FullName == "Inventory");
        var stackAll = inventory.Methods.Single(m => m.Name == "StackAll" && m.Parameters.Count == 2);
        var calls = stackAll.Body.Instructions.Where(i => i.Operand is MethodReference m && m.Name == "ContainsItemByName" && m.DeclaringType.FullName == "Inventory").ToArray();
        Program.Assert(calls.Length == 1 && stackAll.ReturnType.FullName == "System.Int32");
        var call = calls[0];
        Program.Assert(call.Previous.OpCode.Code == Code.Ldfld && ((FieldReference)call.Previous.Operand).Name == "m_name");
        Program.Assert(call.Previous.Previous.OpCode.Code == Code.Ldfld && ((FieldReference)call.Previous.Previous.Operand).Name == "m_shared");

        var sweep = vplus.MainModule.Types.Single(t => t.FullName == "ValheimPlus.GameClasses.AutoStackSweep");
        foreach (string name in new[] { "Start", "StackInto", "Finish", "IsCandidate", "Matching" })
            Program.Assert(sweep.Methods.Any(m => m.Name == name));
        var prefix = vplus.MainModule.Types.Single(t => t.FullName == "ValheimPlus.GameClasses.Inventory_StackAll_Patch").Methods.Single(m => m.Name == "Prefix");
        Program.Assert(prefix.Parameters.Count == 4 && prefix.Parameters[3].ParameterType.FullName.EndsWith("SweepStart&", StringComparison.Ordinal));
        var finder = vplus.MainModule.Types.Single(t => t.FullName == "ValheimPlus.InventoryAssistant").Methods.Single(m => m.Name == "GetNearbyChests");
        Program.Assert(finder.Parameters.Count == 4 && finder.Parameters[3].ParameterType.FullName == "System.Boolean");

        foreach (var requirement in new[]
        {
            ("VanillaChestItemCategory.StorageFilterCompatibility", "TryGetFilter"),
            ("VanillaChestItemCategory.StorageFilterCompatibility", "CanAcceptItem"),
            ("VanillaChestItemCategory.StorageFilterRouting", "IsExplicitDestination")
        })
        {
            var type = cif.MainModule.Types.Single(t => t.FullName == requirement.Item1);
            Program.Assert(type.IsPublic && type.Methods.Single(m => m.Name == requirement.Item2).IsPublic);
        }
        var helper = cif.MainModule.Types.Single(t => t.FullName == "VanillaChestItemCategory.StorageFilterCompatibility").Methods.Single(m => m.Name == "ContainsItemOrFilter");
        Program.Assert(!helper.IsPublic && helper.Parameters.Count == 2);
        Program.Assert(cif.MainModule.Types.Any(t => t.FullName == "VanillaChestItemCategory.StackAllDestinationPatch"));

        // This verifies the actual built product does not introduce its own item or
        // ownership writes. Actual network safety still needs multiplayer testing.
        foreach (var type in Types(mod.MainModule.Types))
            foreach (var method in type.Methods.Where(m => m.HasBody))
                foreach (var instruction in method.Body.Instructions)
                    if (instruction.Operand is MethodReference reference)
                        Program.Assert(reference.Name != "SetOwner" && reference.Name != "AddItem" && reference.Name != "RemoveItem" && reference.Name != "MoveItemToThis", "product unexpectedly contains a direct transfer mutation");
    }

    // Validate parameter lists emitted by the actual built Bindings constructor,
    // including optional arguments: reflection requires their real CLR signature.
    private static void CheckCompiledLookups(params AssemblyDefinition[] assemblies)
    {
        var product = assemblies[3];
        var bindings = product.MainModule.Types.Single(t => t.FullName == "SmartChestStorage.Integration.Bindings");
        var instructions = bindings.Methods.Single(m => m.IsConstructor).Body.Instructions;
        int checkedCount = 0;
        for (int site = 0; site < instructions.Count; site++)
        {
            if (instructions[site].Operand is not MethodReference called ||
                called.DeclaringType.FullName != bindings.FullName || called.Name != "Require") continue;
            int nameSite = site - 1;
            while (nameSite >= 0 && instructions[nameSite].OpCode.Code != Code.Ldstr) nameSite--;
            Program.Assert(nameSite >= 0, "lookup must have an explicit method name");
            string name = (string)instructions[nameSite].Operand;
            var parameters = new List<string>();
            for (int i = nameSite + 1; i < site; i++)
            {
                if (instructions[i].OpCode.Code == Code.Ldtoken && instructions[i].Operand is TypeReference type)
                    parameters.Add(type.FullName);
                if (instructions[i].Operand is MethodReference member && member.Name == "MakeByRefType")
                    parameters[^1] += "&";
            }
            string[] owners = name switch
            {
                "StackAll" => new[] { "Inventory" },
                "ContainsItemByName" => new[] { "Inventory", "ValheimPlus.GameClasses.Inventory_StackAll_Patch" },
                "ContainsItemOrFilter" => new[] { "VanillaChestItemCategory.StorageFilterCompatibility" },
                "Transpiler" => new[] { "ValheimPlus.GameClasses.Inventory_StackAll_Patch", "VanillaChestItemCategory.StackAllDestinationPatch" },
                "Prefix" => new[] { "ValheimPlus.GameClasses.Inventory_StackAll_Patch" },
                "Start" or "Finish" or "StackInto" => new[] { "ValheimPlus.GameClasses.AutoStackSweep" },
                "GetNearbyChests" => new[] { "ValheimPlus.InventoryAssistant" },
                "Shutdown" => new[] { "ZNet" },
                "CheckAccess" => new[] { "Container" },
                _ => throw new InvalidOperationException("Review new lookup owner: " + name)
            };
            var candidates = assemblies.Take(3).SelectMany(a => Types(a.MainModule.Types)).Where(t => owners.Contains(t.FullName))
                .SelectMany(t => t.Methods).Where(m => m.Name == name &&
                    m.Parameters.Select(p => p.ParameterType.FullName).SequenceEqual(parameters)).ToArray();
            Program.Assert(candidates.Length > 0, "compiled reflection lookup has no matching signature: " +
                name + "(" + string.Join(", ", parameters) + ")");
            checkedCount++;
        }
        Program.Assert(checkedCount == 13, "review newly added or removed reflection lookups; found " + checkedCount);
    }

    private static IEnumerable<TypeDefinition> Types(IEnumerable<TypeDefinition> input)
    {
        foreach (var type in input)
        {
            yield return type;
            foreach (var nested in Types(type.NestedTypes)) yield return nested;
        }
    }
}
