using HarmonyLib;
using RimWorld;

namespace VanillaUIPlus;

[HarmonyPatch(typeof(Designator_Build), nameof(Designator_Build.ProcessInput))]
public static class Patch_Designator_Build_ProcessInput
{
    public static void Postfix(Designator_Build __instance)
    {
        MaterialShortfall.MarkMenu(__instance);
    }
}
