using HarmonyLib;
using RimWorld;
using UnityEngine;

namespace VanillaUIPlus;

// Keeps camera edge-scrolling from starting under the taller pane, and makes the pane's name clickable for renaming.
[HarmonyPatch(typeof(InspectPaneUtility), nameof(InspectPaneUtility.InspectPaneOnGUI))]
public static class Patch_InspectPaneUtility_InspectPaneOnGUI
{
    // Runs after other mods' prefixes, so a pane another mod draws itself (RimHUD, Better Inspect Pane) is left alone.
    [HarmonyPriority(Priority.Last)]
    public static void Prefix(IInspectPane pane, bool __runOriginal)
    {
        InspectPaneName.Begin(pane, __runOriginal);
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
