using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

public static class QuestRewardDefaults
{
    public static bool IsSet => UiPlusMod.Settings.defaultGoodwillRewards.Count > 0
        || UiPlusMod.Settings.defaultRoyalFavorRewards.Count > 0;

    public static void SaveCurrent()
    {
        Dictionary<string, bool> goodwill = new Dictionary<string, bool>(UiPlusMod.Settings.defaultGoodwillRewards);
        Dictionary<string, bool> royalFavor = new Dictionary<string, bool>(UiPlusMod.Settings.defaultRoyalFavorRewards);
        foreach (Faction faction in Find.FactionManager.AllFactionsVisibleInViewOrder)
        {
            if (faction.IsPlayer)
            {
                continue;
            }

            // Keyed by faction def, so factions of the same type share defaults.
            string defName = faction.def.defName;
            if (faction.CanEverGiveGoodwillRewards)
            {
                goodwill[defName] = faction.allowGoodwillRewards;
            }

            if (faction.def.HasRoyalTitles)
            {
                royalFavor[defName] = faction.allowRoyalFavorRewards;
            }
        }

        UiPlusMod.Settings.defaultGoodwillRewards = goodwill;
        UiPlusMod.Settings.defaultRoyalFavorRewards = royalFavor;
        NewGameDefaults.Saved("VUIP.QuestRewardDefaultsSaved");
    }

    public static void Apply(Faction faction)
    {
        if (faction.def == null || StepAside.Active(SteppedAsideFeature.NewGameDefaults))
        {
            return;
        }

        string defName = faction.def.defName;
        if (UiPlusMod.Settings.defaultGoodwillRewards.TryGetValue(defName, out bool allowGoodwill))
        {
            faction.allowGoodwillRewards = allowGoodwill;
        }

        if (UiPlusMod.Settings.defaultRoyalFavorRewards.TryGetValue(defName, out bool allowRoyalFavor))
        {
            faction.allowRoyalFavorRewards = allowRoyalFavor;
        }
    }

    public static void Clear()
    {
        UiPlusMod.Settings.defaultGoodwillRewards.Clear();
        UiPlusMod.Settings.defaultRoyalFavorRewards.Clear();
        UiPlusMod.Instance.WriteSettings();
    }

    public static void DrawSaveButton(Rect inRect)
    {
        if (StepAside.Active(SteppedAsideFeature.NewGameDefaults))
        {
            return;
        }

        Rect button = NewGameDefaults.ButtonRect(inRect);
        TooltipHandler.TipRegion(button, TextCache.Key("VUIP.SetQuestRewardDefaultsTip"));
        if (Widgets.ButtonText(button, TextCache.Key("VUIP.SetAsDefault")))
        {
            SaveCurrent();
        }
    }
}
