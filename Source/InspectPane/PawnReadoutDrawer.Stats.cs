using System;
using RimWorld;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

public static partial class PawnReadoutDrawer
{
    private const float CardGap = 4f;
    private const float IconSpace = 28f;
    private static readonly Rect[] IconPixels =
    {
        new Rect(16f, 8f, 95f, 111f), new Rect(148f, 5f, 87f, 118f),
        new Rect(276f, 4f, 88f, 120f), new Rect(416f, 6f, 64f, 117f),
        new Rect(18f, 138f, 91f, 108f), new Rect(140f, 140f, 104f, 103f),
        new Rect(262f, 134f, 115f, 115f), new Rect(404f, 133f, 89f, 118f),
        new Rect(5f, 261f, 118f, 118f), new Rect(143f, 265f, 98f, 110f),
        new Rect(267f, 267f, 106f, 106f), new Rect(412f, 261f, 73f, 118f)
    };
    private static LoadedLanguage? measuredLanguage;
    private static float measuredScale = -1f;
    private static int measuredFont = -1;
    private static float statLabelWidth = -1f;
    private static float minStatsWidth = -1f;
    private static GUIStyle? armorValueStyle;
    private static readonly GUIContent MeasureContent = new GUIContent();

    private static void DrawStats(PawnReadout.Snapshot snapshot, Rect rect)
    {
        UiPlusSettings settings = UiPlusMod.Settings;
        float y = rect.y;
        bool list = ReadoutFont.ListView;
        if (settings.pawnPaneShowArmor)
        {
            if (PawnReadout.ArmorUnavailable)
            {
                StatRow(rect, ref y, TextCache.Key("VUIP.PawnPaneArmor"), "-", UiStyle.Muted, snapshot,
                    _ => TextCache.Key("VUIP.PawnPaneArmorCombatExtended"), 0x5C1A01, ReadoutIcon.Blunt);
            }
            else if (list)
            {
                ArmorListRow(rect, ref y, snapshot);
            }
            else
            {
                ArmorRow(rect, ref y, snapshot);
            }
        }

        if (settings.pawnPaneShowSpeed || settings.pawnPaneShowDps)
        {
            if (list)
            {
                StatListRow(rect, ref y, snapshot);
            }
            else
            {
                StatCardRow(rect, ref y, snapshot);
            }
        }

        for (int i = 0; i < snapshot.HealthRows.Count; i++)
        {
            HealthRow(rect, ref y, snapshot.HealthRows[i], 0x5C1A40 + i);
        }

        for (int i = 0; i < snapshot.NeedRows.Count; i++)
        {
            HealthRow(rect, ref y, snapshot.NeedRows[i], 0x5C1A60 + i);
        }

        CloseRows(rect, rect.y, y);
    }

    // A line under the last row, as the skills column ends in one; rows draw only the line above them, so it is never doubled.
    private static void CloseRows(Rect area, float top, float y)
    {
        if (ReadoutFont.ListView && y > top)
        {
            Widgets.DrawBoxSolid(new Rect(area.x, y - 1f, area.width, 1f), UiStyle.DividerSoft);
        }
    }

    // Label, a bar (two stacked for a disease: severity over immunity) and the value when there is one.
    private static void HealthRow(Rect area, ref float y, PawnReadout.HealthRow health, int tipId)
    {
        Rect row = NextStatRow(area, ref y);
        if (health.Icon != ReadoutIcon.None)
        {
            DrawStatIcon(RowIconRect(row), health.Icon);
        }

        Color color = health.Level switch
        {
            PawnReadout.HealthLevel.Good => UiStyle.Good,
            PawnReadout.HealthLevel.Warning => UiStyle.Warning,
            _ => ColorLibrary.RedReadable,
        };
        // Rows without an icon start their label at the row edge, in line with the cards.
        float labelX = health.Icon != ReadoutIcon.None ? RowIconSpace : 4f;
        float labelWidth = ReadoutFont.Width(health.Label) + 4f;
        Label(new Rect(row.x + labelX, row.y, Mathf.Min(labelWidth, row.width * 0.45f), row.height), health.Label, UiStyle.Muted);
        float valueX = row.xMax;
        if (!health.Value.NullOrEmpty())
        {
            float valueWidth = ReadoutFont.Width(health.Value) + 4f;
            Rect value = new Rect(row.xMax - valueWidth - 4f, row.y, valueWidth, row.height);
            Label(value, health.Value, color, TextAnchor.MiddleRight);
            valueX = value.x - 4f;
        }

        if (health.Bar.HasValue)
        {
            float barX = row.x + Mathf.Max(StatLabelWidth, labelX + Mathf.Min(labelWidth, row.width * 0.45f) + 6f);
            float barWidth = Mathf.Max(0f, valueX - 4f - barX);
            if (health.SecondBar.HasValue)
            {
                HealthBar(new Rect(barX, row.y + row.height / 2f - 4f, barWidth, 3f), health.Bar.Value, UiStyle.Bad);
                HealthBar(new Rect(barX, row.y + row.height / 2f + 1f, barWidth, 3f), health.SecondBar.Value, UiStyle.Good);
            }
            else
            {
                HealthBar(new Rect(barX, row.y + row.height / 2f - 3f, barWidth, 6f), health.Bar.Value,
                    health.Level switch
                    {
                        PawnReadout.HealthLevel.Critical => UiStyle.Bad,
                        PawnReadout.HealthLevel.Good => UiStyle.Good,
                        _ => UiStyle.Warning,
                    });
            }
        }

        if (Mouse.IsOver(row))
        {
            HealthTip(row, health, tipId);
        }
    }

    // Separate so the tooltip closure is only allocated while the row is hovered.
    private static void HealthTip(Rect row, PawnReadout.HealthRow health, int tipId)
    {
        TooltipHandler.TipRegion(row, new TipSignal(() => health.Tip(), tipId));
    }

    private static void HealthBar(Rect bar, float fill, Color color)
    {
        Widgets.DrawBoxSolid(bar, UiStyle.BarTrack);
        Widgets.DrawBoxSolid(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(fill), bar.height), color);
    }

    private static void DrawNeeds(PawnReadout.Snapshot snapshot, Rect rect)
    {
        float labelWidth = 0f;
        for (int i = 0; i < snapshot.Needs.Count; i++)
        {
            labelWidth = Mathf.Max(labelWidth, ReadoutFont.Width(snapshot.Needs[i].LabelCap));
        }

        float threshold = UiPlusMod.Settings.pawnPaneNeedThreshold / 100f;
        float valueWidth = ReadoutFont.Width("100%") + 6f;
        float y = rect.y;
        for (int i = 0; i < snapshot.Needs.Count; i++)
        {
            Need need = snapshot.Needs[i];
            float level = snapshot.NeedLevels[i];
            Rect row = NextStatRow(rect, ref y);
            float shownLabel = Mathf.Min(labelWidth + 4f, row.width * 0.45f);
            Label(new Rect(row.x + 4f, row.y, shownLabel, row.height), need.LabelCap, UiStyle.Muted);
            Label(new Rect(row.xMax - valueWidth - 4f, row.y, valueWidth, row.height), snapshot.NeedTexts[i],
                level < threshold / 2f ? ColorLibrary.RedReadable : level < threshold ? UiStyle.Warning : Color.white, TextAnchor.MiddleRight);
            float barX = row.x + 4f + shownLabel + 6f;
            Rect bar = new Rect(barX, row.y + row.height / 2f - 3f, Mathf.Max(0f, row.xMax - valueWidth - 10f - barX), 6f);
            Widgets.DrawBoxSolid(bar, UiStyle.BarTrack);
            Widgets.DrawBoxSolid(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(level), bar.height),
                level < threshold / 2f ? UiStyle.Bad : level < threshold ? UiStyle.Warning : UiStyle.Good);
            if (Mouse.IsOver(row))
            {
                TooltipHandler.TipRegion(row, new TipSignal(need.GetTipString, 0x5C1A30 + i));
            }
        }

        CloseRows(rect, rect.y, y);
    }

    private static void ArmorRow(Rect area, ref float y, PawnReadout.Snapshot snapshot)
    {
        Card(CardSlot(area, y, 0), ReadoutIcon.Sharp, TextCache.Key("VUIP.PawnPaneArmorSharpShort"), snapshot.ArmorSharpText, Color.white, snapshot, ArmorTip, 0x5C1A21);
        Card(CardSlot(area, y, 1), ReadoutIcon.Blunt, TextCache.Key("VUIP.PawnPaneArmorBluntShort"), snapshot.ArmorBluntText, Color.white, snapshot, ArmorTip, 0x5C1A22);
        Card(CardSlot(area, y, 2), ReadoutIcon.Heat, TextCache.Key("VUIP.PawnPaneArmorHeatShort"), snapshot.ArmorHeatText, Color.white, snapshot, ArmorTip, 0x5C1A23);
        y += PawnReadout.ArmorCardHeight + PawnReadout.SectionGap;
    }

    private static string DurabilityTip(PawnReadout.Snapshot snapshot)
    {
        return "VUIP.PawnPaneDurabilityTipTitle".Translate().Resolve().AsTipTitle() + "\n\n"
            + "VUIP.PawnPaneDurabilityValue".Translate(snapshot.Durability.ToString("0.#"), snapshot.DurabilityMax.ToString("0.#"), snapshot.DurabilityText) + "\n\n"
            + "VUIP.PawnPaneDurabilityTip".Translate().Resolve().Colorize(ColoredText.SubtleGrayColor);
    }

    private static void StatCardRow(Rect area, ref float y, PawnReadout.Snapshot snapshot)
    {
        UiPlusSettings settings = UiPlusMod.Settings;
        int slot = 0;
        if (settings.pawnPaneShowSpeed)
        {
            Card(CardSlot(area, y, slot++), ReadoutIcon.Movement, TextCache.Key("VUIP.PawnPaneMovementShort"), snapshot.MoveText, Color.white, snapshot,
                s => StatTip(s.Pawn, StatDefOf.MoveSpeed, s.MoveSpeed), 0x5C1A03);
            Card(CardSlot(area, y, slot++), ReadoutIcon.WorkSpeed, TextCache.Key("VUIP.PawnPaneWorkSpeedShort"), snapshot.WorkText, Color.white, snapshot,
                s => StatTip(s.Pawn, StatDefOf.WorkSpeedGlobal, s.WorkSpeed), 0x5C1A09);
        }

        if (settings.pawnPaneShowDps)
        {
            Card(CardSlot(area, y, slot), ReadoutIcon.Damage, snapshot.Ranged ? TextCache.Key("VUIP.PawnPaneRangedDpsShort") : TextCache.Key("VUIP.PawnPaneMeleeDpsShort"),
                snapshot.DpsText, snapshot.Ranged && snapshot.Dps < 0f ? UiStyle.Muted : Color.white, snapshot, CombatTip, 0x5C1A04);
        }

        y += PawnReadout.ArmorCardHeight + PawnReadout.SectionGap;
    }

    private static Rect CardSlot(Rect area, float y, int slot, int count = 3)
    {
        float width = (area.width - CardGap * (count - 1)) / count;
        return new Rect(area.x + (width + CardGap) * slot, y, width, PawnReadout.ArmorCardHeight);
    }

    private static void Card(Rect card, ReadoutIcon icon, string caption, string value, Color valueColor,
        PawnReadout.Snapshot snapshot, Func<PawnReadout.Snapshot, string> tip, int tipId, ThingDef? iconThing = null, Texture2D? iconTexture = null)
    {
        CardFace(card, icon, caption, value, valueColor, iconThing, iconTexture);
        Tip(card, snapshot, tip, tipId);
    }

    // The card without its tooltip, for readouts that aren't about a pawn.
    private static void CardFace(Rect card, ReadoutIcon icon, string caption, string value, Color valueColor, ThingDef? iconThing = null, Texture2D? iconTexture = null,
        Thing? iconInstance = null)
    {
        DrawCardFrame(card);
        Widgets.DrawHighlightIfMouseover(card);
        Rect iconRect = new Rect(card.x + 6f, card.center.y - 12f, 24f, 24f);
        if (iconTexture != null)
        {
            GUI.DrawTexture(iconRect, iconTexture, ScaleMode.ScaleToFit);
        }
        else if (iconInstance != null)
        {
            Widgets.ThingIcon(iconRect, iconInstance);
            GUI.color = Color.white;
        }
        else if (iconThing != null)
        {
            Widgets.ThingIcon(iconRect, iconThing);
        }
        else
        {
            DrawStatIcon(iconRect, icon);
        }

        // A card taller than one row wraps its value under the caption.
        if (card.height > PawnReadout.ArmorCardHeight + 1f)
        {
            Rect captionRect = new Rect(card.x + 36f, card.y + 4f, card.width - 40f, 20f);
            Label(captionRect, caption, UiStyle.Muted);
            GUI.color = valueColor;
            GUI.Label(new Rect(captionRect.x, captionRect.y + 17f, captionRect.width, card.yMax - captionRect.y - 21f), value, WrappedValueStyle);
            GUI.color = Color.white;
            return;
        }

        // A card without a caption has its value centered.
        Rect text = new Rect(card.x + 36f, card.center.y - (caption.Length > 0 ? 19f : 10f), card.width - 40f, 20f);
        if (caption.Length > 0)
        {
            Label(text, caption, UiStyle.Muted);
            text.y += 17f;
        }

        GUI.color = valueColor;
        GUI.Label(text, value, ArmorValueStyle);
        GUI.color = Color.white;
    }

    private static void DrawCardFrame(Rect card)
    {
        Widgets.DrawBoxSolid(new Rect(card.x + 2f, card.y, card.width - 4f, card.height), UiStyle.CardFill);
        Widgets.DrawBoxSolid(new Rect(card.x, card.y + 2f, 2f, card.height - 4f), UiStyle.CardFill);
        Widgets.DrawBoxSolid(new Rect(card.xMax - 2f, card.y + 2f, 2f, card.height - 4f), UiStyle.CardFill);
        Widgets.DrawBoxSolid(new Rect(card.x + 2f, card.y, card.width - 4f, 1f), UiStyle.CardBorder);
        Widgets.DrawBoxSolid(new Rect(card.x + 2f, card.yMax - 1f, card.width - 4f, 1f), UiStyle.CardBorder);
        Widgets.DrawBoxSolid(new Rect(card.x, card.y + 2f, 1f, card.height - 4f), UiStyle.CardBorder);
        Widgets.DrawBoxSolid(new Rect(card.xMax - 1f, card.y + 2f, 1f, card.height - 4f), UiStyle.CardBorder);
        Widgets.DrawBoxSolid(new Rect(card.x + 1f, card.y + 1f, 1f, 1f), UiStyle.CardBorder);
        Widgets.DrawBoxSolid(new Rect(card.xMax - 2f, card.y + 1f, 1f, 1f), UiStyle.CardBorder);
        Widgets.DrawBoxSolid(new Rect(card.x + 1f, card.yMax - 2f, 1f, 1f), UiStyle.CardBorder);
        Widgets.DrawBoxSolid(new Rect(card.xMax - 2f, card.yMax - 2f, 1f, 1f), UiStyle.CardBorder);
    }

    private static GUIStyle ArmorValueStyle
    {
        get
        {
            EnsureLanguage();
            if (armorValueStyle == null)
            {
                Text.Font = GameFont.Small;
                armorValueStyle = new GUIStyle(Text.CurFontStyle)
                {
                    alignment = TextAnchor.MiddleLeft,
                    fontStyle = FontStyle.Bold,
                    wordWrap = false,
                    clipping = TextClipping.Clip
                };
                armorValueStyle.normal.textColor = Color.white;
            }

            return armorValueStyle;
        }
    }

    private static GUIStyle? wrappedValueStyle;

    private static GUIStyle WrappedValueStyle
    {
        get
        {
            GUIStyle baseStyle = ArmorValueStyle;
            wrappedValueStyle ??= new GUIStyle(baseStyle) { alignment = TextAnchor.UpperLeft, wordWrap = true };
            return wrappedValueStyle;
        }
    }

    private static void StatRow(Rect area, ref float y, string label, string value, Color valueColor,
        PawnReadout.Snapshot snapshot, Func<PawnReadout.Snapshot, string> tip, int tipId, ReadoutIcon icon = ReadoutIcon.None)
    {
        Rect row = NextStatRow(area, ref y);
        if (icon != ReadoutIcon.None)
        {
            DrawStatIcon(RowIconRect(row), icon);
        }

        float labelWidth = Mathf.Min(StatLabelWidth, row.width * 0.6f);
        Label(new Rect(row.x + RowIconSpace, row.y, labelWidth - RowIconSpace, row.height), label, UiStyle.Muted);
        Label(new Rect(row.x + labelWidth + 6f, row.y, row.width - labelWidth - 10f, row.height), value, valueColor, TextAnchor.MiddleRight);
        Tip(row, snapshot, tip, tipId);
    }

    private static Rect NextStatRow(Rect area, ref float y)
    {
        Rect row = new Rect(area.x, y, area.width, PawnReadout.RowHeight);
        y += PawnReadout.RowHeight;
        Widgets.DrawBoxSolid(new Rect(row.x, row.y, row.width, 1f), UiStyle.DividerSoft);
        Widgets.DrawHighlightIfMouseover(row);
        return row;
    }

    private static void Label(Rect rect, string value, Color color, TextAnchor anchor = TextAnchor.MiddleLeft)
    {
        ReadoutFont.Label(rect, value, color, anchor);
    }

    // Tight source bounds preserve each icon's proportions and remove the atlas cell padding.
    private static void DrawStatIcon(Rect rect, ReadoutIcon icon)
    {
        if (icon == ReadoutIcon.Needs)
        {
            GUI.color = UiStyle.IconTint;
            GUI.DrawTexture(rect, UiIcons.NeedsView, ScaleMode.ScaleToFit);
            GUI.color = Color.white;
            return;
        }

        Rect source = IconPixels[(int)icon];
        float scale = Mathf.Min(rect.width / source.width, rect.height / source.height);
        Rect target = new Rect(rect.center.x - source.width * scale / 2f, rect.center.y - source.height * scale / 2f,
            source.width * scale, source.height * scale);
        Rect uv = new Rect(source.x / UiIcons.ReadoutAtlas.width, 1f - source.yMax / UiIcons.ReadoutAtlas.height,
            source.width / UiIcons.ReadoutAtlas.width, source.height / UiIcons.ReadoutAtlas.height);
        GUI.DrawTextureWithTexCoords(target, UiIcons.ReadoutAtlas, uv, true);
    }

    private static void Tip(Rect rect, PawnReadout.Snapshot snapshot, Func<PawnReadout.Snapshot, string> tip, int tipId)
    {
        if (Mouse.IsOver(rect))
        {
            TooltipHandler.TipRegion(rect, new TipSignal(() => tip(snapshot), tipId));
        }
    }

    private static void EnsureLanguage()
    {
        int fontVersion = ReadoutFont.CurrentVersion;
        if (measuredLanguage == LanguageDatabase.activeLanguage && measuredScale == Prefs.UIScale && measuredFont == fontVersion)
        {
            return;
        }

        measuredLanguage = LanguageDatabase.activeLanguage;
        measuredScale = Prefs.UIScale;
        measuredFont = fontVersion;
        statLabelWidth = -1f;
        minStatsWidth = -1f;
        armorValueStyle = null;
        wrappedValueStyle = null;
        SkillLabels.Clear();
    }

    private static float StatLabelWidth
    {
        get
        {
            EnsureLanguage();
            if (statLabelWidth < 0f)
            {
                string[] labels = { "VUIP.PawnPaneArmor", "VUIP.PawnPaneStats", "VUIP.PawnPaneBleeding", "VUIP.PawnPaneNeedsTending", "VUIP.PawnPanePain" };
                foreach (string label in labels)
                {
                    statLabelWidth = Mathf.Max(statLabelWidth, ReadoutFont.Width(TextCache.Key(label)));
                }

                statLabelWidth += RowIconSpace + 4f;
            }

            return statLabelWidth;
        }
    }

    public static float MinStatsWidth
    {
        get
        {
            EnsureLanguage();
            if (minStatsWidth < 0f && ReadoutFont.ListView)
            {
                float value = SharedValueWidth;
                float armor = StatLabelWidth + 3f * (ReadoutFont.IconSize + 4f + value) + ListCellGap * 2f + 4f;
                minStatsWidth = Mathf.Max(armor, StatLabelWidth + ReadoutFont.Width("188%") + 12f);
            }
            else if (minStatsWidth < 0f)
            {
                // Card values: percentages, and plain numbers for movement, damage and Combat Extended armor.
                float valueWidth = 0f;
                foreach (string sample in new[] { "200%", "99.99" })
                {
                    MeasureContent.text = sample;
                    valueWidth = Mathf.Max(valueWidth, ArmorValueStyle.CalcSize(MeasureContent).x);
                }

                float captionWidth = 0f;
                foreach (string key in new[] { "VUIP.PawnPaneArmorSharpShort", "VUIP.PawnPaneArmorBluntShort", "VUIP.PawnPaneArmorHeatShort",
                    "VUIP.PawnPaneMovementShort", "VUIP.PawnPaneWorkSpeedShort", "VUIP.PawnPaneMeleeDpsShort", "VUIP.PawnPaneRangedDpsShort" })
                {
                    captionWidth = Mathf.Max(captionWidth, TextCache.Width(TextCache.Key(key)));
                }

                float cards = 3f * (40f + Mathf.Max(captionWidth, valueWidth)) + CardGap * 2f;
                minStatsWidth = Mathf.Max(cards, StatLabelWidth + TextCache.Width("188%") + 12f);
            }

            return minStatsWidth;
        }
    }

    public static float MinPaneWidth(bool withSkills)
    {
        return MinStatsWidth + (withSkills ? ColumnGap + SkillsWidth : 0f) + 24f;
    }
}
