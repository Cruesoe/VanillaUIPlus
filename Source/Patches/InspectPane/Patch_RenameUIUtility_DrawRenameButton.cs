using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

// Records what the inspect pane header's rename button renames, so clicking the pane's name can do the same.
public static class Patch_RenameUIUtility_DrawRenameButton
{
    [HarmonyPatch(typeof(RenameUIUtility), nameof(RenameUIUtility.DrawRenameButton), typeof(Rect), typeof(Pawn))]
    public static class ForPawn
    {
        public static void Postfix(Pawn __1)
        {
            PaneRename.Record(PaneRename.Kind.Pawn, __1, __1.RaceProps.IsMechanoid ? "RenameMech" : "RenameAnimal");
        }
    }

    [HarmonyPatch(typeof(RenameUIUtility), nameof(RenameUIUtility.DrawRenameButton), typeof(Rect), typeof(IRenameable))]
    public static class ForRenameable
    {
        public static void Postfix(IRenameable __1)
        {
            PaneRename.Record(PaneRename.Kind.Renameable, __1, "Rename");
        }
    }

    [HarmonyPatch(typeof(RenameUIUtility), nameof(RenameUIUtility.DrawRenameButton), typeof(Rect), typeof(IStorageGroupMember))]
    public static class ForStorageMember
    {
        public static void Postfix(IStorageGroupMember __1)
        {
            PaneRename.Record(PaneRename.Kind.NewStorageGroup, __1, "Rename");
        }
    }

    [HarmonyPatch(typeof(RenameUIUtility), nameof(RenameUIUtility.DrawRenameButton), typeof(Rect), typeof(CompAnimalPenMarker))]
    public static class ForAnimalPen
    {
        public static void Postfix(CompAnimalPenMarker __1)
        {
            PaneRename.Record(PaneRename.Kind.AnimalPen, __1, "Rename");
        }
    }

    [HarmonyPatch(typeof(RenameUIUtility), nameof(RenameUIUtility.DrawRenameButton), typeof(Rect), typeof(Building_GravEngine))]
    public static class ForGravship
    {
        public static void Postfix(Building_GravEngine __1)
        {
            PaneRename.Record(PaneRename.Kind.Gravship, __1, "Rename");
        }
    }
}
