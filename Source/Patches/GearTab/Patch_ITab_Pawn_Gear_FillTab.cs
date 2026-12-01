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
            GearTabAccess.Size(__instance).x = GearTabDrawer.VanillaWidth;
            return true;
        }

        UiParts.Enter();
        try
        {
            GearTabDrawer.Draw(__instance);
            return false;
        }
        catch (Exception exception)
        {
            UiParts.Fail(UiPart.GearTab, exception);
            GearTabAccess.Size(__instance).x = GearTabDrawer.VanillaWidth;
            return true;
        }
        finally
        {
            UiParts.Exit();
        }
    }
}
