using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

// Fields are taken by ref so they are read after the recache below.
[HarmonyPatch(typeof(PawnTable), nameof(PawnTable.PawnTableOnGUI))]
public static class Patch_PawnTable_PawnTableOnGUI_AnimalGroups
{
    public static bool Prefix(PawnTable __instance, Vector2 position, ref Vector2 ___scrollPosition, ref Vector2 ___cachedSize,
        ref List<float> ___cachedColumnWidths, ref List<float> ___cachedRowHeights, ref List<Pawn> ___cachedPawns,
        ref List<LookTargets> ___cachedLookTargets, ref float ___cachedHeaderHeight, ref float ___cachedHeightNoScrollbar)
    {
        if (Event.current.type == EventType.Layout)
        {
            return true;
        }

        UiParts.Enter();
        try
        {
            // Recaches when the setting changed since the table was last built.
            bool applies = AnimalGroups.Applies(__instance);
            if (applies != (AnimalGroups.Get(__instance) != null))
            {
                __instance.SetDirty();
            }

            _ = __instance.Size;
            if (!applies || AnimalGroups.Get(__instance) is not { } groups)
            {
                return true;
            }

            AnimalGroups.Draw(__instance, groups, position, ref ___scrollPosition, ___cachedSize, ___cachedColumnWidths, ___cachedRowHeights,
                ___cachedPawns, ___cachedLookTargets, ___cachedHeaderHeight, ___cachedHeightNoScrollbar);
            return false;
        }
        catch (Exception exception)
        {
            UiParts.Fail(UiPart.AnimalGroups, exception);
            return true;
        }
        finally
        {
            UiParts.Exit();
        }
    }
}
