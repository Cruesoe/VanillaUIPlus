using System;
using HarmonyLib;
using RimWorld;

namespace VanillaUIPlus;

[HarmonyPatch(typeof(ArchitectCategoryTab), nameof(ArchitectCategoryTab.DesignationTabOnGUI))]
public static class Patch_ArchitectCategoryTab_DesignationTabOnGUI
{
    public static void Prefix()
    {
        QuickDial.InArchitect = true;
    }

    public static Exception? Finalizer(Exception? __exception)
    {
        QuickDial.InArchitect = false;
        return __exception;
    }
}
