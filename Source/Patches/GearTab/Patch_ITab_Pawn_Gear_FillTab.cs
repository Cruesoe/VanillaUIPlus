using System;
using HarmonyLib;
using RimWorld;

namespace VanillaUIPlus;

[HarmonyPatch(typeof(ITab_Pawn_Gear), "FillTab")]
public static class Patch_ITab_Pawn_Gear_FillTab
{
    public static bool Prefix(ITab_Pawn_Gear __instance)
    {
        if (!GearTab.Enabled)
        {
            GearTabDrawer.ResetWidth(ref GearTabAccess.Size(__instance));
            return true;
        }

        UiParts.Enter();
        try
        {
            return !GearTabDrawer.Draw(__instance);
        }
        catch (Exception exception)
        {
            UiParts.Fail(UiPart.GearTab, exception);
            GearTabDrawer.ResetWidth(ref GearTabAccess.Size(__instance));
            return true;
        }
        finally
        {
            UiParts.Exit();
        }
    }
}
