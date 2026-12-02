using System;
using HarmonyLib;
using RimWorld;
using UnityEngine;

namespace VanillaUIPlus;

[HarmonyPatch(typeof(Alert), nameof(Alert.DrawAt))]
public static class Patch_Alert_DrawAt
{
    public static bool Prefix(Alert __instance, float topY, ref Rect __result)
    {
        if (!UiPlusMod.Enabled || UiParts.Off(UiPart.Alerts))
        {
            return true;
        }

        UiParts.Enter();
        try
        {
            __result = AlertDrawer.DrawAt(__instance, topY);
            return false;
        }
        catch (Exception exception)
        {
            UiParts.Fail(UiPart.Alerts, exception);
            return true;
        }
        finally
        {
            UiParts.Exit();
        }
    }
}
