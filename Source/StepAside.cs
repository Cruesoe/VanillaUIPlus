using System.Collections.Generic;
using Verse;

namespace VanillaUIPlus;

/// <summary>Features Vanilla UI+ leaves to another mod that does the same job; the first active mod listed for a feature takes it over.</summary>
public static class StepAside
{
    private static readonly Dictionary<SteppedAsideFeature, string[]> TakenOverBy = new Dictionary<SteppedAsideFeature, string[]>
    {
        [SteppedAsideFeature.PawnPane] = new[] { OtherMods.RimHud, OtherMods.RimHudFix, OtherMods.BetterInspectPane },
        [SteppedAsideFeature.GearTab] = new[] { OtherMods.CombatExtended, OtherMods.NiceInventoryTab, OtherMods.RpgStyleInventory, OtherMods.UIRethemedInspectorTabs },
        [SteppedAsideFeature.ResourceReadout] = new[] { OtherMods.ResourceReadoutPlus },
        [SteppedAsideFeature.ThreatPoints] = new[] { OtherMods.VisibleRaidPoints },
        [SteppedAsideFeature.UnforbidAllHotkey] = new[] { OtherMods.KeyzAllowUtilities, OtherMods.AllowTool },
        [SteppedAsideFeature.ScheduleTimeLine] = new[] { OtherMods.ChronosPointer },
        [SteppedAsideFeature.NewGameDefaults] = new[] { OtherMods.ColonyDefaults },
        [SteppedAsideFeature.ColonistDefaults] = new[] { OtherMods.ColonyDefaults },
        [SteppedAsideFeature.Alerts] = new[] { OtherMods.MoreNotifications },
        [SteppedAsideFeature.ColonyWealth] = new[] { OtherMods.MoreNotifications },
    };

    private static readonly Dictionary<SteppedAsideFeature, ModMetaData?> Resolved = new Dictionary<SteppedAsideFeature, ModMetaData?>();
    private static readonly Dictionary<SteppedAsideFeature, string?> Reasons = new Dictionary<SteppedAsideFeature, string?>();
    private static LoadedLanguage? reasonsLanguage;

    public static ModMetaData? TakenBy(SteppedAsideFeature feature)
    {
        if (Resolved.TryGetValue(feature, out ModMetaData? mod))
        {
            return mod;
        }

        foreach (string packageId in TakenOverBy[feature])
        {
            mod = OtherMods.Find(packageId);
            if (mod != null)
            {
                break;
            }
        }

        Resolved[feature] = mod;
        return mod;
    }

    public static bool Active(SteppedAsideFeature feature) => TakenBy(feature) != null;

    /// <summary>The settings tooltip for an option the other mod has taken over, or null while Vanilla UI+ handles it.</summary>
    public static string? Reason(SteppedAsideFeature feature)
    {
        if (reasonsLanguage != LanguageDatabase.activeLanguage)
        {
            reasonsLanguage = LanguageDatabase.activeLanguage;
            Reasons.Clear();
        }

        if (!Reasons.TryGetValue(feature, out string? reason))
        {
            reason = TakenBy(feature) is { } mod ? "VUIP.SteppedAside".Translate(mod.Name).ToString() : null;
            Reasons[feature] = reason;
        }

        return reason;
    }
}
