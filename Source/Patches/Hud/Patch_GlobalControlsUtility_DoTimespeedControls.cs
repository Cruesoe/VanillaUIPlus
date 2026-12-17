using System;
using HarmonyLib;
using RimWorld;

namespace VanillaUIPlus;

[HarmonyPatch(typeof(GlobalControlsUtility), nameof(GlobalControlsUtility.DoTimespeedControls))]
public static class Patch_GlobalControlsUtility_DoTimespeedControls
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
            TimeSpeedControls.Draw(ref curBaseY);
            DubsTpsDisplay.Draw(ref curBaseY);
            FpsAndTpsDisplay.Draw(ref curBaseY);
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
