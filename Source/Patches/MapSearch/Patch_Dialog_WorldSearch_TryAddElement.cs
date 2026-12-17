using System.Collections.Generic;
using HarmonyLib;
using RimWorld;

namespace VanillaUIPlus;

// Vanilla resizes after each added result through the shared Dialog_Search code, which this mod can't patch on 1.7.
[HarmonyPatch(typeof(Dialog_WorldSearch), "TryAddElement")]
public static class Patch_Dialog_WorldSearch_TryAddElement
{
    public static void Prefix(Dialog_WorldSearch __instance, out int __state)
    {
        __state = ResultCount(__instance);
    }

    public static void Postfix(Dialog_WorldSearch __instance, int __state)
    {
        if (__state < 0 || ResultCount(__instance) != __state)
        {
            MapSearchUi.AfterSetSize(__instance);
        }
    }

    private static int ResultCount(Dialog_WorldSearch dialog)
    {
        AccessTools.FieldRef<Dialog_Search<WorldSearchElement>, SortedList<string, WorldSearchElement>>? results = SearchDialogAccess<WorldSearchElement>.Results;
        return results != null ? results(dialog).Count : -1;
    }
}
