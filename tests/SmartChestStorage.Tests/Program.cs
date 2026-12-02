using System.Reflection;
using System.Reflection.Emit;
using System.Diagnostics;
using HarmonyLib;
using SmartChestStorage.Core;
using SmartChestStorage.Integration;

namespace SmartChestStorage.Tests;

internal static class Program
{
    private static int passed;
    private static int failed;

    private static int Main(string[] args)
    {
        Run("destination matrix and legacy contents", Matrix);
        Run("all V+ exclusions, including equipped items", ExcludedItems);
        Run("raw ingredient exception excludes meals and meads", IngredientFoods);
        Run("ingredient food stays in hotbar and protected slots", IngredientSlotProtection);
        Run("ingredient exception preserves other exclusions and config opt-out", IngredientExclusions);
        Run("OdinArchitect storage and barrel prefab registration", ContainerDefaults);
        Run("custom container entries deduplicate and reject invalid IDs independently", ContainerCustomEntries);
        Run("stable explicit priority among nearby chests", PriorityOrder);
        Run("partial stacks retain filter priority and stable ties", PartialPriority);
        Run("partial stack compatibility follows native quality and world level", PartialCompatibility);
        Run("open chest first with partial overflow and filter rejection", OpenChestFirst);
        Run("six-chest capacity and fallback simulation", SixChests);
        Run("multi-resource and partial-capacity simulation", MultipleResources);
        Run("seeded model conservation / authoritative assignments", Conservation);
        Run("bounded deduplicated diagnostics", Logging);
        Run("both eligibility transpiler orders", TranspilerOrders);
        Run("bridge preserves original instructions and labels", InstructionPreservation);
        Run("bridge refuses changed/ambiguous item expression", InvalidInstructions);
        Run("actual Harmony unsafe-open skip preserves the sweep postfix", PrefixDeferral);
        if (args.Length is 4 or 5 or 6) Run("actual installed assembly contracts", () => AssemblyContracts.Check(args));
        else Console.WriteLine("SKIP assembly contracts: pass game Managed directory, V+ DLL, CIF DLL, and built mod DLL.");
        Console.WriteLine($"RESULT: {passed} passed, {failed} failed. No Valheim process or multiplayer session was run.");
        return failed == 0 ? 0 : 1;
    }

    private static void Run(string name, Action test)
    {
        try { test(); passed++; Console.WriteLine("PASS " + name); }
        catch (Exception exception) { failed++; Console.WriteLine("FAIL " + name + ": " + exception); }
    }

    internal static void Assert(bool value, string message = "assertion failed")
    {
        if (!value) throw new InvalidOperationException(message);
    }

    private static void Matrix()
    {
        foreach (bool originalMatch in new[] { false, true })
        {
            Assert(DestinationPolicy.Accepts(DestinationKind.AssignedMatch, originalMatch, true));
            Assert(!DestinationPolicy.Accepts(DestinationKind.AssignedMismatch, originalMatch, true));
            Assert(DestinationPolicy.Accepts(DestinationKind.Unfiltered, originalMatch, true) == originalMatch);
            Assert(!DestinationPolicy.Accepts(DestinationKind.Unfiltered, originalMatch, false));
        }
        Assert(!DestinationPolicy.Accepts(DestinationKind.AssignedMismatch, true, true), "legacy contents must not defeat an explicit rejection");
    }

    private static void ExcludedItems()
    {
        var all = new Exclusions(true, true, true, true);
        Assert(!all.Rejects(new ItemFlags(false, false, false, false, false)));
        Assert(all.Rejects(new ItemFlags(true, false, false, false, false)));
        Assert(all.Rejects(new ItemFlags(false, true, false, false, false)));
        Assert(all.Rejects(new ItemFlags(false, false, true, false, false)));
        Assert(all.Rejects(new ItemFlags(false, false, false, true, false)));
        Assert(all.Rejects(new ItemFlags(false, false, false, false, true)));
        var none = new Exclusions(false, false, false, false);
        Assert(!none.Rejects(new ItemFlags(false, true, true, true, true)));
        Assert(none.Rejects(new ItemFlags(true, false, false, false, false)));
    }

    private static void PriorityOrder()
    {
        var candidates = new[] { "near-unfiltered", "assigned-stone", "assigned-wood", "far-unfiltered" };
        var result = DestinationPolicy.Prioritize(candidates, x => x.StartsWith("assigned-", StringComparison.Ordinal));
        Assert(result.SequenceEqual(new[] { "assigned-stone", "assigned-wood", "near-unfiltered", "far-unfiltered" }));
        Assert(DestinationPolicy.Prioritize(candidates, _ => false).SequenceEqual(candidates));
    }

    private static void PartialPriority()
    {
        var input = new[] { "unfiltered-empty", "assigned-empty", "unfiltered-partial", "assigned-partial-a", "assigned-full", "assigned-partial-b" };
        bool Assigned(string x) => x.StartsWith("assigned-", StringComparison.Ordinal);
        bool Partial(string x) => x.Contains("partial", StringComparison.Ordinal);
        Assert(DestinationPolicy.Prioritize(input, Assigned, Partial).SequenceEqual(new[] {
            "assigned-partial-a", "assigned-partial-b", "assigned-empty", "assigned-full", "unfiltered-partial", "unfiltered-empty" }));
        Assert(DestinationPolicy.Prioritize(input, Assigned, _ => false).SequenceEqual(DestinationPolicy.Prioritize(input, Assigned)));
        Assert(DestinationPolicy.Prioritize(input, _ => false, Partial).Take(3).SequenceEqual(new[] {
            "unfiltered-partial", "assigned-partial-a", "assigned-partial-b" }));
        Assert(DestinationPolicy.Prioritize(input, _ => false, _ => false).SequenceEqual(input));
    }

    private static void PartialCompatibility()
    {
        Assert(DestinationPolicy.CanMerge("stone", 1, 0, 50, "stone", 1, 0, 49, 50));
        Assert(!DestinationPolicy.CanMerge("stone", 1, 0, 50, "stone", 1, 0, 50, 50));
        Assert(!DestinationPolicy.CanMerge("stone", 1, 0, 50, "wood", 1, 0, 49, 50));
        Assert(!DestinationPolicy.CanMerge("stone", 1, 0, 50, "stone", 2, 0, 49, 50));
        Assert(!DestinationPolicy.CanMerge("stone", 1, 0, 50, "stone", 1, 1, 49, 50));
        Assert(!DestinationPolicy.CanMerge("tool", 1, 0, 1, "tool", 1, 0, 1, 1));
    }

    private static void IngredientFoods()
    {
        var defaults = IngredientPolicy.Parse(IngredientPolicy.DefaultPrefabs);
        var food = new ItemFlags(false, false, false, true, false);
        foreach (var id in new[] { "Carrot", "Onion", "Raspberry", "Mushroom", "Honey", "RawMeat", "FishRaw" })
            Assert(IngredientPolicy.AllowsFoodException(true, true, food, id, defaults, false, false), id);
        foreach (var id in new[] { "CarrotSoup", "OnionSoup", "CookedMeat", "Bread", "FishWraps", "RawMeatSoup", "MyModdedMeal", "carrot", "" })
            Assert(!IngredientPolicy.AllowsFoodException(true, true, food, id, defaults, false, false), "not an ingredient: " + id);
        var custom = IngredientPolicy.Parse("Carrot, Onion;Carrot, ,MyModdedIngredient");
        Assert(custom.Count == 3 && custom.Contains("MyModdedIngredient"));
        Assert(!custom.Contains("MyModdedMeal"));
        var mead = new ItemFlags(false, false, false, true, true);
        custom.Add("MeadHealthMinor");
        Assert(!IngredientPolicy.AllowsFoodException(true, true, mead, "MeadHealthMinor", custom, false, false));
    }

    private static void IngredientSlotProtection()
    {
        var ingredients = IngredientPolicy.Parse("Carrot");
        var food = new ItemFlags(false, false, false, true, false);
        foreach (bool hotbar in new[] { false, true })
            foreach (bool slot in new[] { false, true })
                Assert(IngredientPolicy.AllowsFoodException(true, true, food, "Carrot", ingredients, hotbar, slot) == (!hotbar && !slot));
        Assert(!IngredientPolicy.AllowsFoodException(true, true,
            new ItemFlags(true, false, false, true, false), "Carrot", ingredients, false, false));
        // A missing/failing installed slot API is represented as protected, never
        // as permission to deposit. No runtime network or Unity execution here.
        Assert(!IngredientPolicy.AllowsFoodException(true, true, food, "Carrot", ingredients, false, true));
    }

    private static void IngredientExclusions()
    {
        var ingredients = IngredientPolicy.Parse("Carrot");
        var food = new ItemFlags(false, false, false, true, false);
        var exclusions = new Exclusions(true, true, true, true);
        Assert(exclusions.Rejects(food));
        Assert(!exclusions.Rejects(food, IngredientPolicy.AllowsFoodException(true, true, food, "Carrot", ingredients, false, false)));
        Assert(!IngredientPolicy.AllowsFoodException(false, true, food, "Carrot", ingredients, false, false));
        Assert(!IngredientPolicy.AllowsFoodException(true, false, food, "Carrot", ingredients, false, false));
        Assert(exclusions.Rejects(new ItemFlags(false, true, false, true, false), true));
        Assert(exclusions.Rejects(new ItemFlags(false, false, true, true, false), true));
        Assert(exclusions.Rejects(new ItemFlags(false, false, false, true, true), true));
        Assert(exclusions.Rejects(new ItemFlags(true, false, false, true, false), true));
    }

    private static void ContainerDefaults()
    {
        var registered = new HashSet<string>(StringComparer.Ordinal);
        int count = ContainerPrefabPolicy.Register(ContainerPrefabPolicy.DefaultPrefabs,
            id => registered.Add(id), (_, exception) => throw exception);
        Assert(count == 7 && registered.SetEquals(new[] { "rae_bronze_storage_small", "rae_bronze_storage_big",
            "rae_iron_storage_small", "rae_iron_storage_big", "IG_Barrels_Closed_Up", "IG_Barrels_Closed_Down", "IG_Wood_Crates" }));
        Assert(!registered.Contains("Cart") && !registered.Contains("Karve") && !registered.Contains("TombStone"));
    }

    private static void ContainerCustomEntries()
    {
        var registered = new List<string>();
        var rejected = new List<string>();
        int count = ContainerPrefabPolicy.Register("MyChest; ,Bad Name, MyChest,SecondChest", id =>
        {
            if (id.Contains(' ')) throw new ArgumentException("Invalid prefab ID");
            registered.Add(id);
        }, (id, _) => rejected.Add(id));
        Assert(count == 2 && registered.Contains("MyChest") && registered.Contains("SecondChest"));
        Assert(rejected.SequenceEqual(new[] { "Bad Name" }));
        Assert(ContainerPrefabPolicy.Register("", _ => throw new InvalidOperationException(), (_, _) => { }) == 0);
    }

    private static void OpenChestFirst()
    {
        // Model the retained V+ sequence: native open-chest transfer, then nearby
        // assignment priority for the remainder. This is not a game/network test.
        var open = new Chest(50, null, ("Stone", 40));
        var assigned = new Chest(50, new[] { "Stone" });
        var fallback = new Chest(50, null, ("Stone", 1));
        var player = new Dictionary<string, int> { ["Stone"] = 20 };
        Deposit(player, new[] { open });
        Deposit(player, new[] { fallback, assigned });
        Assert(open.Contents["Stone"] == 50 && assigned.Contents["Stone"] == 10 && fallback.Contents["Stone"] == 1);
        Assert(player["Stone"] + open.Used + assigned.Used + fallback.Used == 61);

        open = new Chest(50, null, ("Stone", 1));
        assigned = new Chest(50, new[] { "Stone" });
        player["Stone"] = 20;
        Deposit(player, new[] { open }); Deposit(player, new[] { assigned });
        Assert(open.Contents["Stone"] == 21 && assigned.Used == 0);

        open = new Chest(50, new[] { "Wood" }, ("Stone", 1));
        player["Stone"] = 20;
        Deposit(player, new[] { open }); Deposit(player, new[] { assigned });
        Assert(open.Contents["Stone"] == 1 && assigned.Contents["Stone"] == 20 && player["Stone"] == 0);
    }

    // This bounded model exercises the production selection policy; it is not the
    // game's transfer implementation and does not certify network conservation.
    private sealed class Chest
    {
        internal readonly HashSet<string>? Filter;
        internal readonly Dictionary<string, int> Contents;
        internal int Capacity;
        internal Chest(int capacity, string[]? filter, params (string id, int count)[] items)
        {
            Capacity = capacity;
            Filter = filter == null ? null : new HashSet<string>(filter, StringComparer.Ordinal);
            Contents = items.ToDictionary(x => x.id, x => x.count, StringComparer.Ordinal);
        }
        internal bool Assigned(string id) => Filter?.Contains(id) == true;
        internal int Used => Contents.Values.Sum();
    }

    private static void Deposit(Dictionary<string, int> player, IReadOnlyList<Chest> input)
    {
        var ordered = DestinationPolicy.Prioritize(input, c => player.Keys.Any(c.Assigned));
        foreach (var chest in ordered)
            foreach (var id in player.Keys.ToArray())
            {
                var kind = chest.Filter == null ? DestinationKind.Unfiltered : chest.Assigned(id) ? DestinationKind.AssignedMatch : DestinationKind.AssignedMismatch;
                if (!DestinationPolicy.Accepts(kind, chest.Contents.GetValueOrDefault(id) > 0, true)) continue;
                int moved = Math.Min(player[id], Math.Max(0, chest.Capacity - chest.Used));
                chest.Contents[id] = chest.Contents.GetValueOrDefault(id) + moved;
                player[id] -= moved;
            }
    }

    private static void SixChests()
    {
        var chests = Enumerable.Range(0, 6).Select(i => new Chest(50, new[] { "Stone" }, ("Stone", i < 4 ? 50 : 0))).ToArray();
        var player = new Dictionary<string, int> { ["Stone"] = 75 };
        Deposit(player, chests);
        Assert(player["Stone"] == 0 && chests[4].Used == 50 && chests[5].Used == 25);
        var empty = Enumerable.Range(0, 6).Select(_ => new Chest(50, new[] { "Stone" })).ToArray();
        player["Stone"] = 301; Deposit(player, empty);
        Assert(player["Stone"] == 1 && empty.All(c => c.Used == 50));
    }

    private static void MultipleResources()
    {
        var legacy = new Chest(100, new[] { "Stone" }, ("Wood", 10));
        var multi = new Chest(20, new[] { "Wood", "Stone" });
        var fallback = new Chest(100, null, ("Wood", 1));
        var unfilteredEmpty = new Chest(100, null);
        var player = new Dictionary<string, int> { ["Wood"] = 30, ["Stone"] = 15 };
        Deposit(player, new[] { fallback, unfilteredEmpty, legacy, multi });
        Assert(legacy.Contents["Wood"] == 10, "legacy wood must not attract new wood");
        Assert(legacy.Contents["Stone"] == 15);
        Assert(multi.Contents["Wood"] == 20 && fallback.Contents["Wood"] == 11);
        Assert(unfilteredEmpty.Used == 0 && player.Values.Sum() == 0);
        var partial = new Chest(50, new[] { "Stone" }, ("Stone", 49));
        player = new Dictionary<string, int> { ["Stone"] = 5 }; Deposit(player, new[] { partial });
        Assert(partial.Used == 50 && player["Stone"] == 4);
        var large = new Chest(10000, new[] { "Stone" });
        player["Stone"] = 5000; Deposit(player, new[] { large }); Assert(large.Used == 5000);
    }

    private static void Conservation()
    {
        var random = new Random(20261202);
        string[] ids = { "Stone", "Wood", "ModdedOre" };
        for (int run = 0; run < 500; run++)
        {
            var player = ids.ToDictionary(id => id, _ => random.Next(201));
            var chests = Enumerable.Range(0, 8).Select(_ =>
                new Chest(random.Next(101), random.Next(3) == 0 ? null : ids.Where(_ => random.Next(2) == 0).ToArray())).ToArray();
            foreach (var chest in chests)
                if (random.Next(2) == 0) chest.Contents[ids[random.Next(ids.Length)]] = random.Next(chest.Capacity + 1);
            var before = ids.ToDictionary(id => id, id => player[id] + chests.Sum(c => c.Contents.GetValueOrDefault(id)));
            var old = chests.Select(c => new Dictionary<string, int>(c.Contents)).ToArray();
            Deposit(player, chests);
            foreach (string id in ids)
                Assert(before[id] == player[id] + chests.Sum(c => c.Contents.GetValueOrDefault(id)), "model conservation failed");
            for (int i = 0; i < chests.Length; i++)
                foreach (string id in ids)
                    if (chests[i].Filter != null && !chests[i].Assigned(id))
                        Assert(chests[i].Contents.GetValueOrDefault(id) == old[i].GetValueOrDefault(id));
        }
    }

    private static void Logging()
    {
        var budget = new DecisionBudget(3);
        Assert(budget.Allow("a")); Assert(!budget.Allow("a"));
        Assert(budget.Allow("b")); Assert(budget.Allow("c"));
        Assert(!budget.Allow("d") && !budget.Allow("d") && budget.Suppressed == 1);
    }

    private static MethodInfo Method(string name) => typeof(BridgeFixture).GetMethod(name)!;
    private static readonly FieldInfo Shared = typeof(BridgeItem).GetField(nameof(BridgeItem.Shared))!;
    private static readonly FieldInfo Name = typeof(BridgeShared).GetField(nameof(BridgeShared.Name))!;

    private static List<CodeInstruction> Input(MethodInfo eligibility) => new List<CodeInstruction>
    {
        new CodeInstruction(OpCodes.Ldarg_0), new CodeInstruction(OpCodes.Ldarg_1),
        new CodeInstruction(OpCodes.Ldfld, Shared), new CodeInstruction(OpCodes.Ldfld, Name),
        new CodeInstruction(OpCodes.Call, eligibility), new CodeInstruction(OpCodes.Ret)
    };

    private static void TranspilerOrders()
    {
        var native = Method(nameof(BridgeFixture.Native));
        var cif = Method(nameof(BridgeFixture.Filter));
        var vplus = Method(nameof(BridgeFixture.VPlus));
        var bridge = Method(nameof(BridgeFixture.Smart));
        foreach (bool cifFirst in new[] { true, false })
        {
            var code = Input(native);
            foreach (var next in cifFirst ? new[] { cif, vplus } : new[] { vplus, cif })
            {
                var other = next == cif ? vplus : cif;
                code = CallBridge.Replace(code, new[] { other }, native, false, false);
                code = CallBridge.Replace(code, new[] { native }, next, false, true);
            }
            code = CallBridge.ReplaceItemEligibility(code, new[] { native, cif, vplus }, bridge, Shared, Name);
            var dm = new DynamicMethod("EligibilityTest", typeof(bool), new[] { typeof(object), typeof(BridgeItem) }, typeof(Program).Module, true);
            var il = dm.GetILGenerator();
            foreach (var instruction in code)
            {
                if (instruction.operand is MethodInfo m) il.Emit(instruction.opcode, m);
                else if (instruction.operand is FieldInfo f) il.Emit(instruction.opcode, f);
                else il.Emit(instruction.opcode);
            }
            var call = (Func<object, BridgeItem, bool>)dm.CreateDelegate(typeof(Func<object, BridgeItem, bool>));
            Assert(call(new object(), new BridgeItem { Allowed = true }));
            Assert(!call(new object(), new BridgeItem { Allowed = false }));
        }
    }

    private static void InstructionPreservation()
    {
        var original = Input(Method(nameof(BridgeFixture.Native)));
        var generator = new DynamicMethod("Labels", typeof(void), Type.EmptyTypes).GetILGenerator();
        Label label = generator.DefineLabel(); original[4].labels.Add(label);
        original[0].blocks.Add(new ExceptionBlock(ExceptionBlockType.BeginExceptionBlock));
        var output = CallBridge.ReplaceItemEligibility(original, new[] { Method(nameof(BridgeFixture.Native)) }, Method(nameof(BridgeFixture.Smart)), Shared, Name);
        Assert(original[2].opcode == OpCodes.Ldfld && original[4].operand as MethodInfo == Method(nameof(BridgeFixture.Native)));
        Assert(output[2].opcode == OpCodes.Nop && output[3].opcode == OpCodes.Nop);
        Assert(output[4].labels.Contains(label) && output[0].blocks.Count == 1);
    }

    private static void InvalidInstructions()
    {
        var native = Method(nameof(BridgeFixture.Native));
        var input = Input(native); input[2].opcode = OpCodes.Nop;
        Throws(() => CallBridge.ReplaceItemEligibility(input, new[] { native }, Method(nameof(BridgeFixture.Smart)), Shared, Name));
        input = Input(native); input.Add(new CodeInstruction(OpCodes.Call, native));
        Throws(() => CallBridge.ReplaceItemEligibility(input, new[] { native }, Method(nameof(BridgeFixture.Smart)), Shared, Name));
        Throws(() => CallBridge.ReplaceItemEligibility(Input(native), Array.Empty<MethodInfo>(), Method(nameof(BridgeFixture.Smart)), Shared, Name));
    }

    private static void Throws(Action action)
    {
        try { action(); } catch (InvalidOperationException) { return; }
        throw new InvalidOperationException("Expected a closed-failure guard.");
    }

    private static void PrefixDeferral()
    {
        string? executable = Environment.GetEnvironmentVariable("SMARTCHEST_HARMONY_PROBE");
        Assert(!string.IsNullOrEmpty(executable) && File.Exists(executable), "Build the .NET Framework Harmony probe with build.ps1. The game's Harmony version does not initialize on .NET 8.");
        using var process = Process.Start(new ProcessStartInfo(executable!) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true })!;
        if (!process.WaitForExit(15000)) { process.Kill(true); throw new InvalidOperationException("Harmony probe timed out."); }
        string output = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
        Assert(process.ExitCode == 0, output);
    }
}

public sealed class BridgeShared { public string Name = "same-localization-key"; }
public sealed class BridgeItem { public BridgeShared Shared = new BridgeShared(); public bool Allowed; }
public static class BridgeFixture
{
    public static bool Native(object inventory, string name) => false;
    public static bool Filter(object inventory, string name) => false;
    public static bool VPlus(object inventory, string name) => false;
    public static bool Smart(object inventory, BridgeItem item) => item.Allowed;
}
