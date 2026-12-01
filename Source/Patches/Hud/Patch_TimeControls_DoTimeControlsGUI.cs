using System;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

[HarmonyPatch(typeof(TimeControls), nameof(TimeControls.DoTimeControlsGUI))]
public static class Patch_TimeControls_DoTimeControlsGUI
{
    public static bool Prefix(Rect timerRect)
    {
        if (!UiPlusMod.Enabled)
        {
            return true;
        }

        UiParts.Enter();
        try
        {
            if (TimeSpeedControls.DrewThisGui)
            {
                return false;
            }

            if (UiPlusMod.Settings.hideSpeedButtons)
            {
                TimeSpeedControls.HandleKeys(Find.TickManager);
                return false;
            }

            TimeSpeedControls.DrawButtons(timerRect);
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
