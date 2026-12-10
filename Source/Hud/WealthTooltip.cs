using System.Collections.Generic;
using System.Linq;
using System.Text;
using RimWorld;
using RimWorld.QuestGen;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

/// <summary>Builds the wealth bar's tooltip: the wealth breakdown and the game's wealth and threat point thresholds, read from the loaded defs.</summary>
public static class WealthTooltip
{
    private static readonly StringBuilder Tip = new StringBuilder();

    // Defs don't change after load, so these live for the session.
    private static List<ExpectationDef>? expectations;
    private static List<(string Key, float Points)>? raidThresholds;

    public static string Build(Map map)
    {
        WealthWatcher watcher = map.wealthWatcher;
        float total = watcher.WealthTotal;
        Tip.Clear();
        Tip.Append("VUIP.ColonyWealthTip".Translate(
            total.ToStringMoney(),
            watcher.WealthItems.ToStringMoney(),
            watcher.WealthBuildings.ToStringMoney(),
            watcher.WealthPawns.ToStringMoney()).Resolve());

        AppendRaids(map);
        AppendExpectations(total);
        AppendOther(total);
        return Tip.ToString();
    }

    private static void AppendRaids(Map map)
    {
        float points = StorytellerUtility.DefaultThreatPointsNow(map);
        // Threat points on a pocket map come from the map it was entered from.
        Map target = map.IsPocketMap ? map.PocketMapParent?.sourceMap ?? map : map;
        Tip.Append("\n\n").Append(TextCache.Key("VUIP.WealthTipRaids").Colorize(ColoredText.TipSectionTitleColor));
        string wealthKey = !target.TreatAsPlayerHomeForThreatPoints ? "VUIP.WealthTipRaidWealthAway"
            : Find.Storyteller.difficulty.fixedWealthMode ? "VUIP.WealthTipRaidWealthFixed"
            : "VUIP.WealthTipRaidWealth";
        Tip.Append('\n').Append(wealthKey.Translate(target.PlayerWealthForStoryteller.ToStringMoney()).Resolve());
        Tip.Append('\n').Append("VUIP.WealthTipThreatPoints".Translate(Mathf.RoundToInt(points)).Resolve());
        foreach ((string key, float threshold) in RaidThresholds())
        {
            Tip.Append('\n').Append("VUIP.WealthTipFromPoints".Translate(TextCache.Key(key), Mathf.RoundToInt(threshold), Status(points >= threshold)).Resolve());
        }
    }

    private static void AppendExpectations(float total)
    {
        List<ExpectationDef> levels = Expectations();
        int current = levels.FindIndex(e => total < e.maxMapWealth);
        if (current < 0)
        {
            return;
        }

        Tip.Append("\n\n").Append("VUIP.WealthTipExpectations".Translate(levels[current].LabelCap).Resolve().Colorize(ColoredText.TipSectionTitleColor));
        Tip.Append('\n').Append(current + 1 < levels.Count
            ? "VUIP.WealthTipNextExpectation".Translate(levels[current + 1].label, levels[current].maxMapWealth.ToStringMoney()).Resolve()
            : TextCache.Key("VUIP.WealthTipHighestExpectation"));
    }

    private static void AppendOther(float total)
    {
        Tip.Append("\n\n").Append(TextCache.Key("VUIP.WealthTipOther").Colorize(ColoredText.TipSectionTitleColor));
        float valueFactor = DiplomacyTuning.VisitorGiftTotalMarketValueFactorFromPlayerWealthCurve.Evaluate(total);
        FloatRange value = DiplomacyTuning.VisitorGiftTotalMarketValueRangeBase;
        Tip.Append('\n').Append("VUIP.WealthTipVisitorGifts".Translate(
            (DiplomacyTuning.VisitorGiftChanceBase * DiplomacyTuning.VisitorGiftChanceFactorFromPlayerWealthCurve.Evaluate(total)).ToStringPercent(),
            (value.min * valueFactor).ToStringMoney(),
            (value.max * valueFactor).ToStringMoney()).Resolve());

        float tribute = TributeCollectorMinWealth();
        if (tribute > 0f)
        {
            Tip.Append('\n').Append("VUIP.WealthTipTribute".Translate(tribute.ToStringMoney(), Status(total >= tribute)).Resolve());
        }

        if (ModsConfig.IdeologyActive)
        {
            float all = WealthUtility.PlayerWealth;
            Tip.Append('\n').Append("VUIP.WealthTipArchonexus".Translate(
                QuestNode_Root_ArchonexusVictory_Cycle.RequiredWealth.ToStringMoney(),
                Status(all >= QuestNode_Root_ArchonexusVictory_Cycle.RequiredWealth),
                all.ToStringMoney()).Resolve());
        }
    }

    private static string Status(bool reached)
    {
        return reached ? TextCache.Key("VUIP.WealthTipReached") : TextCache.Key("VUIP.WealthTipNotYet").Colorize(ColoredText.SubtleGrayColor);
    }

    // Only when the storyteller sends tribute collectors, which needs Royalty.
    private static float TributeCollectorMinWealth()
    {
        List<StorytellerCompProperties>? comps = Find.Storyteller?.def?.comps;
        if (comps == null)
        {
            return 0f;
        }

        foreach (StorytellerCompProperties comp in comps)
        {
            if (comp is StorytellerCompProperties_FactionInteraction interaction && interaction.minWealth > 0f
                && interaction.incident?.defName == "CaravanArrivalTributeCollector")
            {
                return interaction.minWealth;
            }
        }

        return 0f;
    }

    private static List<ExpectationDef> Expectations()
    {
        return expectations ??= DefDatabase<ExpectationDef>.AllDefs.Where(e => e.WealthTriggered).OrderBy(e => e.order).ToList();
    }

    private static List<(string Key, float Points)> RaidThresholds()
    {
        if (raidThresholds != null)
        {
            return raidThresholds;
        }

        raidThresholds = new List<(string, float)>();
        AddStrategy("Siege", "VUIP.WealthTipSieges");
        AddStrategy("ImmediateAttackSappers", "VUIP.WealthTipSappers");
        AddStrategy("ImmediateAttackBreaching", "VUIP.WealthTipBreachers");
        IncidentDef? mechCluster = DefDatabase<IncidentDef>.GetNamedSilentFail("MechCluster");
        if (mechCluster != null && mechCluster.minThreatPoints > 0f)
        {
            raidThresholds.Add(("VUIP.WealthTipMechClusters", mechCluster.minThreatPoints));
        }

        raidThresholds.Sort((a, b) => a.Points.CompareTo(b.Points));
        return raidThresholds;
    }

    // The points a strategy's selection weight first rises above zero.
    private static void AddStrategy(string defName, string key)
    {
        List<CurvePoint>? curve = DefDatabase<RaidStrategyDef>.GetNamedSilentFail(defName)?.selectionWeightPerPointsCurve?.Points;
        if (curve == null || curve.Count == 0 || curve[0].y > 0f)
        {
            return;
        }

        int firstPositive = curve.FindIndex(p => p.y > 0f);
        if (firstPositive > 0)
        {
            raidThresholds!.Add((key, curve[firstPositive - 1].x));
        }
    }
}
