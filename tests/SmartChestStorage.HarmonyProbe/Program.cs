using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;

// Run in a separate .NET Framework process: the installed game's Harmony build
// does not initialize under the .NET 8 host used for the pure policy tests.
public static class Program
{
    public static int Main()
    {
        var baseline = new Harmony("SmartChestStorage.Probe.Baseline");
        var compatibility = new Harmony("SmartChestStorage.Probe.Compatibility");
        try
        {
            var target = typeof(Fixture).GetMethod("Target");
            var prefix = typeof(Fixture).GetMethod("Prefix");
            baseline.Patch(target, new HarmonyMethod(prefix), new HarmonyMethod(typeof(Fixture).GetMethod("Postfix")));
            compatibility.Patch(prefix, postfix: new HarmonyMethod(typeof(Fixture).GetMethod("Defer")));
            Fixture.Transfers = 0;
            Fixture.Sweeps = 0;
            new Fixture().Target(new object(), false);
            if (Fixture.Transfers != 0 || Fixture.Sweeps != 1)
                throw new InvalidOperationException("Nested-prefix detour did not retain the outer sweep postfix.");
            Console.WriteLine("PASS actual Harmony prefix deferral: zero initial transfers, one original sweep postfix.");
            return 0;
        }
        catch (Exception exception) { Console.Error.WriteLine(exception); return 1; }
        finally { compatibility.UnpatchSelf(); baseline.UnpatchSelf(); }
    }
}

public sealed class Fixture
{
    public struct StartState { public bool Starts; }
    public static int Transfers;
    public static int Sweeps;
    [MethodImpl(MethodImplOptions.NoInlining)]
    public int Target(object fromInventory, bool message) { Transfers++; return 0; }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool Prefix(Fixture __instance, object fromInventory, ref bool message, out StartState __state)
    { __state = new StartState { Starts = true }; message = false; return true; }
    public static void Postfix(StartState __state) { if (__state.Starts) Sweeps++; }
    public static void Defer(Fixture __0, object __1, ref StartState __3, ref bool __result)
    { if (__3.Starts) __result = false; }
}
