using System;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.Steam;

namespace VanillaUIPlus;

[HarmonyPatch(typeof(MainTabsRoot), nameof(MainTabsRoot.HandleLowPriorityShortcuts))]
public static class Patch_MainTabsRoot_HandleLowPriorityShortcuts
{
    // The base game's conditions for a right-click opening the Architect tab; the used event skips that.
    public static void Prefix()
    {
        Event current = Event.current;
        if (current.type != EventType.MouseDown || current.button != 1 || !QuickDial.Enabled
            || Find.Selector.NumSelected != 0 || WorldRendererUtility.WorldSelected || Find.CurrentMap == null
            || (SteamDeck.IsSteamDeck && Input.GetMouseButton(2)))
        {
            return;
        }

        UiParts.Enter();
        try
        {
            if (!QuickDialWindow.TryOpen())
            {
                return;
            }

            current.Use();
            MainButtonDef? open = Find.MainTabsRoot.OpenTab;
            if (open != null && open != MainButtonDefOf.Inspect)
            {
                Find.MainTabsRoot.EscapeCurrentTab(playSound: false);
            }
        }
        catch (Exception exception)
        {
            UiParts.Fail(UiPart.QuickDial, exception);
        }
        finally
        {
            UiParts.Exit();
        }
    }
}
