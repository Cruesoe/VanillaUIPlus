using HarmonyLib;
using RimWorld;
using Verse;

namespace VanillaUIPlus;

[HarmonyPatch(typeof(ThingWithComps), nameof(ThingWithComps.GetInspectString))]
public static class Patch_ThingWithComps_GetInspectString_RecreationType
{
    public static void Postfix(ThingWithComps __instance, ref string __result)
    {
        JoyKindDef? joyKind = __instance.def.building?.joyKind;
        if (joyKind == null || !UiPlusMod.Settings.showRecreationType)
        {
            return;
        }

        string line = joyKind.LabelCap;
        __result = __result.NullOrEmpty() ? line : __result.TrimEndNewlines() + "\n" + line;
    }
}
