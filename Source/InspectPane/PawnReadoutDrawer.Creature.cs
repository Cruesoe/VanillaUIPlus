using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

public static partial class PawnReadoutDrawer
{
    private const int CardsPerRow = 3;
    private const float CreatureRefreshSeconds = 0.25f;
    // Where the base game's pane starts its text (health bar row).
    private const float CreatureTop = 21f;
    public const float PaneChromeHeight = 40f;

    private static CreatureView? creatureView;
    private static float creatureBodyWidth = 600f;

    private sealed class CreatureCard
    {
        public string Caption = string.Empty;
        public string Value = string.Empty;
        public Color ValueColor = Color.white;
        public ReadoutIcon Icon = ReadoutIcon.None;
        public ThingDef? IconThing;
        public Texture2D? IconTexture;
        public Func<PawnReadout.Snapshot, string> Tip = _ => string.Empty;
        public int TipId;
        // The list view row this card goes on, and its label there when the card has no caption.
        public CreatureLine Line;
        public string? ListCaption;

        // Tooltip text built on first hover and kept for the card's lifetime (its view).
        private string? tipText;

        public string TipText(PawnReadout.Snapshot snapshot)
        {
            return tipText ??= Tip(snapshot);
        }
    }

    private sealed class CreatureView
    {
        public Pawn Pawn = null!;
        public float RealTime;
        public PawnReadout.Snapshot Snapshot = null!;
        public readonly List<CreatureCard> Cards = new List<CreatureCard>();
        public string Text = string.Empty;
        public float TextHeight;

        public int Rows => (Cards.Count + CardsPerRow - 1) / CardsPerRow;
    }

    private static float CreatureCardsHeight(CreatureView view)
    {
        return ReadoutFont.ListView ? CreatureListRows(view) * PawnReadout.RowHeight : view.Rows * PawnReadout.ArmorHeight;
    }

    public static float CreaturePaneHeight(Pawn pawn)
    {
        CreatureView view = CreatureViewFor(pawn);
        float body = PawnReadout.SectionGap + CreatureCardsHeight(view) + view.TextHeight + PawnReadout.SectionGap;
        return Mathf.Max(InspectPaneUtility.PaneHeight, CreatureTop + body + PaneChromeHeight);
    }

    // Replaces the base game's inspect text area (under its bar row): the cards, then the text the cards don't cover.
    public static void DrawCreatureBody(Pawn pawn, Rect rect)
    {
        CreatureView view = CreatureViewFor(pawn);
        creatureBodyWidth = rect.width;
        float y = rect.y + PawnReadout.SectionGap;
        float textY;
        if (ReadoutFont.ListView)
        {
            textY = DrawCreatureList(view, rect, y);
        }
        else
        {
            for (int i = 0; i < view.Cards.Count; i++)
            {
                CreatureCard card = view.Cards[i];
                Rect slot = CardSlot(rect, y + i / CardsPerRow * PawnReadout.ArmorHeight, i % CardsPerRow);
                CardFace(slot, card.Icon, card.Caption, card.Value, card.ValueColor, card.IconThing, card.IconTexture);
                CardTip(slot, card, view.Snapshot, card.TipId);
            }

            textY = y + view.Rows * PawnReadout.ArmorHeight;
        }

        if (view.Text.Length > 0)
        {
            ReadoutFont.InspectText(view.Text, new Rect(rect.x, textY, rect.width, Mathf.Max(0f, rect.yMax - textY)));
        }
    }

    private static CreatureView CreatureViewFor(Pawn pawn)
    {
        float now = Time.realtimeSinceStartup;
        CreatureView? current = creatureView;
        if (current != null && current.Pawn == pawn && now - current.RealTime < CreatureRefreshSeconds && now >= current.RealTime)
        {
            return current;
        }

        current = new CreatureView { Pawn = pawn, RealTime = now, Snapshot = PawnReadout.For(pawn) };
        AddCreatureCards(current, pawn);
        current.Text = CreatureText(pawn, current.Snapshot);
        if (ReadoutFont.ListView && current.Text.Length > 0)
        {
            current.Text = CreatureLinesToRows(current, current.Text);
        }

        if (current.Text.Length > 0)
        {
            current.TextHeight = ReadoutFont.WrappedHeight(current.Text, creatureBodyWidth);
        }

        creatureView = current;
        return current;
    }

    private static void AddCreatureCards(CreatureView view, Pawn pawn)
    {
        PawnReadout.Snapshot snapshot = view.Snapshot;
        UiPlusSettings settings = UiPlusMod.Settings;
        view.Cards.Add(new CreatureCard { Icon = ReadoutIcon.Sharp, Caption = TextCache.Key("VUIP.PawnPaneArmorSharpShort"), Value = snapshot.ArmorSharpText, Tip = ArmorTip, TipId = 0x5C1A21, Line = CreatureLine.Armor });
        view.Cards.Add(new CreatureCard { Icon = ReadoutIcon.Blunt, Caption = TextCache.Key("VUIP.PawnPaneArmorBluntShort"), Value = snapshot.ArmorBluntText, Tip = ArmorTip, TipId = 0x5C1A22, Line = CreatureLine.Armor });
        view.Cards.Add(new CreatureCard { Icon = ReadoutIcon.Heat, Caption = TextCache.Key("VUIP.PawnPaneArmorHeatShort"), Value = snapshot.ArmorHeatText, Tip = ArmorTip, TipId = 0x5C1A23, Line = CreatureLine.Armor });
        if (snapshot.HasDurability)
        {
            Color color = snapshot.DurabilityPercent < 0.25f ? ColorLibrary.RedReadable : snapshot.DurabilityPercent < 0.5f ? UiStyle.Warning : Color.white;
            view.Cards.Add(new CreatureCard
            {
                IconTexture = UiIcons.ArmorDurability, Value = snapshot.DurabilityText, ValueColor = color, Tip = DurabilityTip, TipId = 0x5C1A24,
                ListCaption = TextCache.Key("VUIP.PawnPaneDurabilityTipTitle")
            });
        }

        if (WildAnimalYields.GetsYields(pawn))
        {
            AddYieldCard(view, pawn, pawn.RaceProps.meatDef, StatDefOf.MeatAmount, 0x5C1A25);
            AddYieldCard(view, pawn, pawn.RaceProps.leatherDef, StatDefOf.LeatherAmount, 0x5C1A26);
            string revenge = PawnUtility.GetManhunterOnDamageChance(pawn).ToStringPercent();
            view.Cards.Add(new CreatureCard
            {
                Icon = ReadoutIcon.Lethal, Caption = TextCache.Key("VUIP.PawnPaneRevengeShort"), Value = revenge, TipId = 0x5C1A27,
                Tip = _ => "HarmedRevengeChance".Translate().Resolve().AsTipTitle() + "\n\n" + "HarmedRevengeChanceExplanation".Translate()
            });
        }

        if (settings.pawnPaneShowSpeed)
        {
            view.Cards.Add(new CreatureCard
            {
                Icon = ReadoutIcon.Movement, Caption = TextCache.Key("VUIP.PawnPaneMovementShort"), Value = snapshot.MoveText, TipId = 0x5C1A03, Line = CreatureLine.Stats,
                Tip = s => StatTip(s.Pawn, StatDefOf.MoveSpeed, s.MoveSpeed)
            });
        }

        if (settings.pawnPaneShowDps)
        {
            view.Cards.Add(new CreatureCard
            {
                Icon = ReadoutIcon.Damage, Caption = TextCache.Key(snapshot.Ranged ? "VUIP.PawnPaneRangedDpsShort" : "VUIP.PawnPaneMeleeDpsShort"), Value = snapshot.DpsText,
                ValueColor = snapshot.Ranged && snapshot.Dps < 0f ? UiStyle.Muted : Color.white, Tip = CombatTip, TipId = 0x5C1A04, Line = CreatureLine.Stats
            });
        }
    }

    // Meat or leather: the product's icon and name, with the amount a butcher gets before efficiency.
    private static void AddYieldCard(CreatureView view, Pawn pawn, ThingDef? product, StatDef stat, int tipId)
    {
        int amount = WildAnimalYields.ButcherAmount(pawn, product, stat);
        if (product == null || amount <= 0)
        {
            return;
        }

        view.Cards.Add(new CreatureCard
        {
            IconThing = product, Caption = product.LabelCap, Value = amount.ToString(), TipId = tipId,
            Tip = s => StatTip(s.Pawn, stat, s.Pawn.GetStatValue(stat)) + "\n\n" + "VUIP.PawnPaneYieldTip".Translate().Resolve().Colorize(ColoredText.SubtleGrayColor)
        });
    }

    // The base game's inspect text without the lines the header icons and cards already show.
    private static string CreatureText(Pawn pawn, PawnReadout.Snapshot snapshot)
    {
        string[] lines = InspectText(pawn).Split('\n');
        string basics = pawn.MainDesc(false);
        bool hasMainDesc = !pawn.def.hideMainDesc;
        string durability = PawnReadout.CombatExtendedActive ? "CE_ArmorDurability".Translate().ToString().Trim() : string.Empty;
        List<string> kept = new List<string>(lines.Length);
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].TrimEnd('\r');
            if (i == 0 && hasMainDesc)
            {
                // Sex and age are in the header; a faction keeps its kind and name, without them.
                if (line == basics)
                {
                    continue;
                }

                if (pawn.Faction != null)
                {
                    string kind = GenLabel.BestKindLabel(pawn, false, true).CapitalizeFirst();
                    line = pawn.FactionDesc(kind, true, kind, pawn.gender.GetLabel(pawn.AnimalOrWildMan())).Resolve();
                }
            }
            else if (snapshot.HasDurability && durability.Length > 0 && line.StartsWith(durability))
            {
                continue;
            }

            kept.Add(line);
        }

        return string.Join("\n", kept).Trim('\n');
    }

    // List view: "Label: value" lines become rows under the stats row; returns the lines that aren't in that form.
    private static string CreatureLinesToRows(CreatureView view, string text)
    {
        string[] lines = text.Split('\n');
        List<string> kept = new List<string>(lines.Length);
        foreach (string line in lines)
        {
            if (!InspectRows.TrySplit(line, out string label, out string value))
            {
                kept.Add(line);
                continue;
            }

            string tip = line;
            view.Cards.Add(new CreatureCard { Caption = label.CapitalizeFirst(), Value = value, Tip = _ => tip, Line = CreatureLine.Text });
        }

        return string.Join("\n", kept);
    }

    private static void CardTip(Rect rect, CreatureCard card, PawnReadout.Snapshot snapshot, int tipId)
    {
        if (Mouse.IsOver(rect))
        {
            TooltipHandler.TipRegion(rect, new TipSignal(card.TipText(snapshot), tipId));
        }
    }
}
