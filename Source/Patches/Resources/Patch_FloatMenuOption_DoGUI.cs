using HarmonyLib;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

[HarmonyPatch(typeof(FloatMenuOption), nameof(FloatMenuOption.DoGUI))]
public static class Patch_FloatMenuOption_DoGUI
{
    public static void Prefix(FloatMenuOption __instance, out Color? __state)
    {
        __state = MaterialShortfall.BeginDraw(__instance);
    }

    public static void Postfix(Color? __state)
    {
        if (__state.HasValue)
        {
            GUI.color = __state.Value;
        }
    }
}
