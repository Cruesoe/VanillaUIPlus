using HarmonyLib;
using RimWorld;
using UnityEngine;

namespace VanillaUIPlus;

// Keeps camera edge-scrolling from starting under the taller pane, and makes the pane's name clickable for renaming.
[HarmonyPatch(typeof(InspectPaneUtility), nameof(InspectPaneUtility.InspectPaneOnGUI))]
public static class Patch_InspectPaneUtility_InspectPaneOnGUI
{
    public static void Prefix(IInspectPane pane)
    {
        InspectPaneName.Begin(pane);
    }

    public static void Postfix(Rect inRect, IInspectPane pane)
    {
        InspectPaneName.End(inRect);
        if (pane is MainTabWindow_Inspect && pane.RecentHeight < PawnReadout.CurrentPaneHeight())
        {
            pane.RecentHeight = PawnReadout.CurrentPaneHeight();
        }
    }
}
