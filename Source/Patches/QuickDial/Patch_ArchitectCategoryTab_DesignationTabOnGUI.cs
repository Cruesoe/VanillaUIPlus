using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace VanillaUIPlus;

// Also patches subclasses that hide the method with their own (Architect Icons does), since those never call the base one.
[HarmonyPatch]
public static class Patch_ArchitectCategoryTab_DesignationTabOnGUI
{
    public static IEnumerable<MethodBase> TargetMethods()
    {
        return GenTypes.AllTypes
            .Where(type => typeof(ArchitectCategoryTab).IsAssignableFrom(type) && !type.ContainsGenericParameters)
            .Select(type => AccessTools.DeclaredMethod(type, nameof(ArchitectCategoryTab.DesignationTabOnGUI)))
            .Where(method => method != null && !method.IsAbstract)
            .Distinct()
            .Cast<MethodBase>();
    }

    public static void Prefix()
    {
        QuickDial.ArchitectDepth++;
    }

    public static Exception? Finalizer(Exception? __exception)
    {
        QuickDial.ArchitectDepth--;
        return __exception;
    }
}
