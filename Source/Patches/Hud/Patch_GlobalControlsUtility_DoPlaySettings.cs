using System;
using HarmonyLib;
using RimWorld;
using Verse;

namespace VanillaUIPlus;

[HarmonyPatch(typeof(GlobalControlsUtility), nameof(GlobalControlsUtility.DoPlaySettings))]
public static class Patch_GlobalControlsUtility_DoPlaySettings
{
    public static bool Prefix(WidgetRow rowVisibility, bool worldView, ref float curBaseY)
    {
        if (!UiPlusMod.Enabled)
        {
            return true;
        }

        UiParts.Enter();
        try
        {
            TimeSpeedControls.ResetDrewThisGui();
            ReadoutDrawer.DrawPlaySettings(rowVisibility, worldView, ref curBaseY);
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
