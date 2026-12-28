using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;

namespace VanillaUIPlus;

// Combat Extended's Gear tab overrides FillTab without calling the base game's.
[HarmonyPatch]
public static class Patch_CombatExtended_ITab_Inventory_FillTab
{
    private static readonly Type? Tab = AccessTools.TypeByName("CombatExtended.ITab_Inventory");

    public static bool Prepare() => TargetMethod() != null;

    public static MethodBase? TargetMethod() => Tab == null ? null : AccessTools.DeclaredMethod(Tab, "FillTab");

    public static bool Prefix(ITab_Pawn_Gear __instance) => Patch_ITab_Pawn_Gear_FillTab.Prefix(__instance);
}
