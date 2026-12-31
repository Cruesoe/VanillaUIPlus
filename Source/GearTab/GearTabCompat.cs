using System;
using HarmonyLib;
using RimWorld;
using Verse;

namespace VanillaUIPlus;

/// <summary>UI Rethemed - Inspector Tabs can turn its Gear tab off; Vanilla UI+'s steps aside only while that one is on.</summary>
public static class GearTabCompat
{
    private const string RethemedTabs = "UIRethemed.InspectorTabs.TabAccess";

    private static bool resolved;
    private static Func<Type, bool>? rethemedTabOn;

    public static bool SteppedAside => StepAside.Active(SteppedAsideFeature.GearTab) || RethemedOn();

    /// <summary>The settings tooltip while another mod draws the Gear tab, or null.</summary>
    public static string? Reason()
    {
        return StepAside.Reason(SteppedAsideFeature.GearTab)
            ?? (RethemedOn() ? TextCache.Key("VUIP.GearTabSteppedAside", OtherMods.Find(OtherMods.UIRethemedInspectorTabs)!.Name) : null);
    }

    // Counts as on when its switch can't be read.
    private static bool RethemedOn()
    {
        if (!OtherMods.IsActive(OtherMods.UIRethemedInspectorTabs))
        {
            return false;
        }

        if (!resolved)
        {
            resolved = true;
            rethemedTabOn = ReflectionGuard.Delegate<Func<Type, bool>>(RethemedTabs, "On", AccessTools.Method(RethemedTabs + ":On", new[] { typeof(Type) }));
        }

        try
        {
            return rethemedTabOn == null || rethemedTabOn(typeof(ITab_Pawn_Gear));
        }
        catch (Exception exception)
        {
            Log.ErrorOnce($"[Vanilla UI+] Reading UI Rethemed - Inspector Tabs' Gear tab setting failed: {exception}", 0x5C1D08);
            rethemedTabOn = null;
            return true;
        }
    }
}
