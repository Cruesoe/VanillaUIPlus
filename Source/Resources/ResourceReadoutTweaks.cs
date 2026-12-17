using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

/// <summary>Keys are "C:defName" for categories and "T:defName" for things; unsaved rows keep vanilla order after saved ones.</summary>
public static partial class ResourceReadoutTweaks
{
    public const int CategorizedOpenMask = 32;
    public const float SimpleRowHeight = 24f;

    private const string CategoryPrefix = "C:";
    private const string ThingPrefix = "T:";
    public const string TopLevelKey = "TOP";

    private static UiPlusSettings Settings => UiPlusMod.Settings;

    // True when Resource Readout+ is active: it replaces the readout and brings these settings over, so the readout patches stay off.
    public static bool HandedOver => StepAside.Active(SteppedAsideFeature.ResourceReadout);

    public static readonly HashSet<Type> ReadoutPatches = new HashSet<Type>
    {
        typeof(Patch_ResourceReadout_DoReadoutCategorized),
        typeof(Patch_ResourceReadout_DoReadoutSimple),
        typeof(Patch_Listing_ResourceReadout_DoCategory),
        typeof(Patch_Listing_ResourceReadout_DoCategoryChildren),
        typeof(Patch_Listing_ResourceReadout_DoThingDef),
        typeof(Patch_ResourceCounter_UpdateResourceCounts),
        typeof(Patch_TreeNode_SetOpen),
        typeof(Patch_ResourceReadout_ResourceReadoutOnGUI),
        typeof(Patch_Message_Draw),
    };

    public static readonly Action<Listing_ResourceReadout, ThingDef, int>? DoThingDef =
        ReflectionGuard.Delegate<Action<Listing_ResourceReadout, ThingDef, int>>(
            nameof(Listing_ResourceReadout), "DoThingDef",
            AccessTools.Method(typeof(Listing_ResourceReadout), "DoThingDef"));

    // Bumped on any order, move or count-all change; every cache below rebuilds on next read.
    private static int version;
    private static int cacheVersion = -1;

    public static void Forget()
    {
        TotalsCounter.SetTarget(null);
        CategoryTotals.Clear();
        CountedMap.SetTarget(null);
        MapCounts.Clear();
        mapCountsDirty = true;
        ResourceJump.Forget();
    }

    public static string KeyFor(Def def)
    {
        return (def is ThingCategoryDef ? CategoryPrefix : ThingPrefix) + def.defName;
    }

    public static bool HasCustomOrder =>
        Settings.resourceOrderSimple.Count > 0 || Settings.resourceOrderCategorized.Count > 0 || Settings.resourceParents.Count > 0;

    public static void ResetOrder()
    {
        Settings.resourceOrderSimple.Clear();
        ResetCategorized();
    }

    private static void ResetCategorized()
    {
        Settings.resourceOrderCategorized.Clear();
        Settings.resourceParents.Clear();
        NotifyChanged();
    }

    public static void ShowAllHidden()
    {
        Settings.resourceHidden.Clear();
        NotifyChanged();
    }

    public static void ClearCountAll()
    {
        Settings.resourceCountAll.Clear();
        NotifyChanged();
    }

    public static void NotifyChanged()
    {
        version++;
        mapCountsDirty = true;
        HasResourcesCache.Clear();
        CategoryTotals.Clear();
        UiPlusMod.Instance?.WriteSettings();
    }

    // Called after ResourceCounter.UpdateResourceCounts, the only place vanilla changes counts.
    public static void NotifyCountsUpdated()
    {
        mapCountsDirty = true;
        CategoryTotals.Clear();
        orderedSimpleSource = null;
    }
}
