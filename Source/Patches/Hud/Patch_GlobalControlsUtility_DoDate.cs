using System;
using HarmonyLib;
using RimWorld;

namespace VanillaUIPlus;

[HarmonyPatch(typeof(GlobalControlsUtility), nameof(GlobalControlsUtility.DoDate))]
public static class Patch_GlobalControlsUtility_DoDate
{
    public static bool Prefix(ref float curBaseY)
    {
        if (!UiPlusMod.Enabled)
        {
            return true;
        }

        UiParts.Enter();
        try
        {
            ReadoutDrawer.DrawDate(ref curBaseY);
            return false;
        }
        catch (Exception exception)
        {
            UiParts.Fail(UiPart.Hud, exception);
            return true;
        }
        finally
        {
            UiParts.Exit();
        }
    }
}
