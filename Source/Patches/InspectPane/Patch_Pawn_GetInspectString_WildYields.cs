using HarmonyLib;
using Verse;

namespace VanillaUIPlus;

[HarmonyPatch(typeof(Pawn), nameof(Pawn.GetInspectString))]
public static class Patch_Pawn_GetInspectString_WildYields
{
    public static void Postfix(Pawn __instance, ref string __result)
    {
        if (!WildAnimalYields.GetsYields(__instance))
        {
            return;
        }

        string yields = WildAnimalYields.Cached(__instance);
        if (yields.Length > 0)
        {
            __result = __result.NullOrEmpty() ? yields : __result.TrimEndNewlines() + "\n" + yields;
        }
    }
}
