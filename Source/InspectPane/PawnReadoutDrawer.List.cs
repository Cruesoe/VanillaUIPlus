using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

public static partial class PawnReadoutDrawer
{
    private const float ListCellGap = 8f;

    // Space before a row's label: the icon and its margins in list view, the card view's icon space otherwise.
    private static float RowIconSpace => ReadoutFont.ListView ? ReadoutFont.IconSize + 8f : IconSpace;

    private static Rect RowIconRect(Rect row)
    {
        if (!ReadoutFont.ListView)
        {
            return new Rect(row.x + 4f, row.y + 3f, 16f, 16f);
        }

        float size = ReadoutFont.IconSize;
        return new Rect(row.x + 4f, row.y + (row.height - size) / 2f, size, size);
    }

    private static void DrawIcon(Rect rect, ReadoutIcon icon, Texture2D? texture, ThingDef? thing, Thing? instance)
    {
        if (texture != null)
        {
            GUI.DrawTexture(rect, texture, ScaleMode.ScaleToFit);
        }
        else if (instance != null)
        {
            Widgets.ThingIcon(rect, instance);
            GUI.color = Color.white;
        }
        else if (thing != null)
        {
            Widgets.ThingIcon(rect, thing);
        }
        else if (icon != ReadoutIcon.None)
        {
            DrawStatIcon(rect, icon);
        }
    }

    // One stat in a shared row: the value right-aligned in a fixed-width column, with its icon just before that column so icons line up between rows.
    private static void ListCell(Rect cell, ReadoutIcon icon, Texture2D? texture, ThingDef? thing, string value, Color valueColor)
    {
        float size = ReadoutFont.IconSize;
        float valueWidth = Mathf.Min(Mathf.Max(SharedValueWidth, ReadoutFont.Width(value) + 2f), cell.width - size - 4f);
        Rect valueRect = new Rect(cell.xMax - valueWidth, cell.y, valueWidth, cell.height);
        DrawIcon(new Rect(valueRect.x - 4f - size, cell.y + (cell.height - size) / 2f, size, size), icon, texture, thing, null);
        ReadoutFont.Label(valueRect, value, valueColor, TextAnchor.MiddleRight);
    }

    // Width of a shared row's value column: room for the widest usual value.
    private static float SharedValueWidth => Mathf.Max(ReadoutFont.Width("100%"), ReadoutFont.Width("10.00")) + 2f;

    // The grid shared rows use: three equal cells from where the other rows' bars start to the row's right edge, where their values end.
    private static Rect SharedCell(Rect row, int index)
    {
        float start = Mathf.Min(StatLabelWidth, row.width * 0.45f);
        Rect cells = new Rect(row.x + start, row.y, row.width - start - 4f, row.height);
        float width = (cells.width - ListCellGap * 2f) / 3f;
        return new Rect(cells.x + (width + ListCellGap) * index, cells.y, width, cells.height);
    }

    private static void SharedRowLabel(Rect row, Texture2D icon, string label)
    {
        GUI.color = UiStyle.IconTint;
        GUI.DrawTexture(RowIconRect(row), icon, ScaleMode.ScaleToFit);
        GUI.color = Color.white;
        ReadoutFont.Label(new Rect(row.x + RowIconSpace, row.y, Mathf.Min(StatLabelWidth, row.width * 0.45f) - RowIconSpace, row.height), label, UiStyle.Muted);
    }


    private static void ArmorListRow(Rect area, ref float y, PawnReadout.Snapshot snapshot)
    {
        Rect row = NextStatRow(area, ref y);
        SharedRowLabel(row, UiIcons.Shield, TextCache.Key("VUIP.PawnPaneArmor"));
        ArmorCell(SharedCell(row, 0), ReadoutIcon.Sharp, snapshot.ArmorSharpText, snapshot, 0x5C1A21);
        ArmorCell(SharedCell(row, 1), ReadoutIcon.Blunt, snapshot.ArmorBluntText, snapshot, 0x5C1A22);
        ArmorCell(SharedCell(row, 2), ReadoutIcon.Heat, snapshot.ArmorHeatText, snapshot, 0x5C1A23);
    }

    private static void ArmorCell(Rect cell, ReadoutIcon icon, string value, PawnReadout.Snapshot snapshot, int tipId)
    {
        ListCell(cell, icon, null, null, value, Color.white);
        Tip(cell, snapshot, ArmorTip, tipId);
    }

    private static void StatListRow(Rect area, ref float y, PawnReadout.Snapshot snapshot)
    {
        UiPlusSettings settings = UiPlusMod.Settings;
        Rect row = NextStatRow(area, ref y);
        SharedRowLabel(row, UiIcons.ClipboardPulse, TextCache.Key("VUIP.PawnPaneStats"));
        int slot = 0;
        if (settings.pawnPaneShowSpeed)
        {
            Rect move = SharedCell(row, slot++);
            ListCell(move, ReadoutIcon.Movement, null, null, snapshot.MoveText, Color.white);
            Tip(move, snapshot, s => StatTip(s.Pawn, StatDefOf.MoveSpeed, s.MoveSpeed), 0x5C1A03);
            Rect work = SharedCell(row, slot++);
            ListCell(work, ReadoutIcon.WorkSpeed, null, null, snapshot.WorkText, Color.white);
            Tip(work, snapshot, s => StatTip(s.Pawn, StatDefOf.WorkSpeedGlobal, s.WorkSpeed), 0x5C1A09);
        }

        if (settings.pawnPaneShowDps)
        {
            Rect dps = SharedCell(row, slot);
            ListCell(dps, ReadoutIcon.Damage, null, null, snapshot.DpsText, snapshot.Ranged && snapshot.Dps < 0f ? UiStyle.Muted : Color.white);
            Tip(dps, snapshot, CombatTip, 0x5C1A04);
        }
    }

    // One row: icon, label, and the value right-aligned at valueRight (the row's right edge when 0); the value gives way to the label only past half the row.
    private static void ListRow(Rect row, ReadoutIcon icon, Texture2D? texture, ThingDef? thing, Thing? instance, string caption, string value, Color valueColor, float valueRight = 0f)
    {
        bool hasIcon = icon != ReadoutIcon.None || texture != null || thing != null || instance != null;
        if (hasIcon)
        {
            DrawIcon(RowIconRect(row), icon, texture, thing, instance);
        }

        // Labels line up whether or not the row has an icon.
        float x = row.x + RowIconSpace;
        float right = valueRight > 0f ? Mathf.Min(valueRight, row.xMax) : row.xMax;
        float available = right - 4f - x;
        float captionWidth = Mathf.Min(ReadoutFont.Width(caption) + 4f, available);
        float valueWidth = Mathf.Min(ReadoutFont.Width(value) + 2f, Mathf.Max(available - captionWidth - ListCellGap, available / 2f));
        ReadoutFont.Label(new Rect(right - 4f - valueWidth, row.y, valueWidth, row.height), value, valueColor, TextAnchor.MiddleRight);
        ReadoutFont.Label(new Rect(x, row.y, Mathf.Min(captionWidth, available - valueWidth - ListCellGap), row.height), caption, UiStyle.Muted);
    }

    internal static float CardListHeight(List<ReadoutCard> cards, float width)
    {
        return (TwoCardColumns(cards, width) ? (cards.Count + 1) / 2 : cards.Count) * PawnReadout.RowHeight;
    }

    private static float CardColumnWidth(float width) => (width - ListCellGap) / 2f;

    // Two columns when every card's label and value fit side by side in half the width.
    private static bool TwoCardColumns(List<ReadoutCard> cards, float width)
    {
        float column = CardColumnWidth(width);
        return cards.Count > 1 && CardValueRight(new Rect(0f, 0f, column, 0f), cards) <= column;
    }

    // One row per card from y, filling the left column first when two fit, with their tooltips and clicks; returns the y under them.
    private static float DrawCardList(Rect rect, float y, List<ReadoutCard> cards, int tipIdBase)
    {
        if (!TwoCardColumns(cards, rect.width))
        {
            return DrawCardColumn(rect, y, cards, 0, cards.Count, CardValueRight(rect, cards), tipIdBase);
        }

        int split = (cards.Count + 1) / 2;
        float column = CardColumnWidth(rect.width);
        float bottom = DrawCardColumn(new Rect(rect.x, rect.y, column, rect.height), y, cards, 0, split, 0f, tipIdBase);
        DrawCardColumn(new Rect(rect.xMax - column, rect.y, column, rect.height), y, cards, split, cards.Count, 0f, tipIdBase);
        return bottom;
    }

    private static float DrawCardColumn(Rect rect, float y, List<ReadoutCard> cards, int from, int to, float valueRight, int tipIdBase)
    {
        for (int i = from; i < to; i++)
        {
            ReadoutCard card = cards[i];
            Rect row = NextStatRow(rect, ref y);
            ListRow(row, card.Icon, card.IconTexture, card.IconThing, card.IconInstance, card.Caption, card.Value, card.ValueColor, valueRight);
            if (Mouse.IsOver(row))
            {
                TooltipHandler.TipRegion(row, new TipSignal(card.TipText, tipIdBase + i));
            }

            if (card.Click != null && Widgets.ButtonInvisible(row))
            {
                card.Click();
            }
        }

        return y;
    }

    // Where the cards' values end: one column just past the widest label and value, so values sit beside their labels instead of at the pane's edge.
    private static float CardValueRight(Rect rect, List<ReadoutCard> cards)
    {
        float caption = 0f;
        float value = 0f;
        for (int i = 0; i < cards.Count; i++)
        {
            caption = Mathf.Max(caption, ReadoutFont.Width(cards[i].Caption));
            value = Mathf.Max(value, ReadoutFont.Width(cards[i].Value));
        }

        return ValueRight(rect, caption, value);
    }

    // The column's right edge, or further right for a row whose label and value don't fit before it.
    private static float RowValueRight(Rect rect, float column, string caption, string value)
    {
        return Mathf.Max(column, ValueRight(rect, ReadoutFont.Width(caption), ReadoutFont.Width(value)));
    }

    // The value column's right edge for the widest label and value, with ListRow's margins: 4 after the label, the gap, 2 after the value, 4 before the edge.
    private static float ValueRight(Rect rect, float caption, float value)
    {
        return rect.x + RowIconSpace + caption + 4f + ListCellGap * 2f + value + 2f + 4f;
    }

    // Creature rows: armor on one row, movement and damage sharing the next, then a row per other card.
    private static int CreatureListRows(CreatureView view)
    {
        int rows = 0;
        bool armor = false;
        bool stats = false;
        for (int i = 0; i < view.Cards.Count; i++)
        {
            switch (view.Cards[i].Line)
            {
                case CreatureLine.Armor:
                    armor = true;
                    break;
                case CreatureLine.Stats:
                    stats = true;
                    break;
                default:
                    rows++;
                    break;
            }
        }

        return rows + (armor ? 1 : 0) + (stats ? 1 : 0);
    }

    private static float DrawCreatureList(CreatureView view, Rect rect, float y)
    {
        if (view.Cards.Count > 0 && view.Cards[0].Line == CreatureLine.Armor)
        {
            ArmorListRow(rect, ref y, view.Snapshot);
        }

        int statCount = 0;
        float caption = 0f;
        float value = 0f;
        for (int i = 0; i < view.Cards.Count; i++)
        {
            CreatureCard card = view.Cards[i];
            if (card.Line == CreatureLine.Stats)
            {
                statCount++;
            }
            else if (card.Line == CreatureLine.Own || card.Line == CreatureLine.Text)
            {
                caption = Mathf.Max(caption, ReadoutFont.Width(card.Line == CreatureLine.Own ? card.ListCaption ?? card.Caption : card.Caption));
                value = Mathf.Max(value, ReadoutFont.Width(card.Value));
            }
        }

        // Stats share the second row, under armor, as on the pawn pane.
        if (statCount > 0)
        {
            Rect statRow = NextStatRow(rect, ref y);
            SharedRowLabel(statRow, UiIcons.ClipboardPulse, TextCache.Key("VUIP.PawnPaneStats"));
            int slot = 0;
            for (int i = 0; i < view.Cards.Count && slot < 3; i++)
            {
                CreatureCard card = view.Cards[i];
                if (card.Line != CreatureLine.Stats)
                {
                    continue;
                }

                Rect cell = SharedCell(statRow, slot++);
                ListCell(cell, card.Icon, card.IconTexture, card.IconThing, card.Value, card.ValueColor);
                Tip(cell, view.Snapshot, card.Tip, card.TipId);
            }
        }

        // Values end where the shared rows' first column does; without shared rows, just past the widest label and value.
        bool shared = statCount > 0 || view.Cards.Count > 0 && view.Cards[0].Line == CreatureLine.Armor;
        float column = shared ? SharedCell(new Rect(rect.x, y, rect.width, PawnReadout.RowHeight), 0).xMax + 4f : ValueRight(rect, caption, value);
        for (int i = 0; i < view.Cards.Count; i++)
        {
            CreatureCard card = view.Cards[i];
            if (card.Line == CreatureLine.Own)
            {
                Rect row = NextStatRow(rect, ref y);
                string label = card.ListCaption ?? card.Caption;
                ListRow(row, card.Icon, card.IconTexture, card.IconThing, null, label, card.Value, card.ValueColor, RowValueRight(rect, column, label, card.Value));
                Tip(row, view.Snapshot, card.Tip, card.TipId);
            }
        }

        // Rows from the inspect text, each with its own tooltip id after the cards' ids.
        for (int i = 0; i < view.Cards.Count; i++)
        {
            CreatureCard card = view.Cards[i];
            if (card.Line == CreatureLine.Text)
            {
                Rect row = NextStatRow(rect, ref y);
                ListRow(row, ReadoutIcon.None, null, null, null, card.Caption, card.Value, card.ValueColor, RowValueRight(rect, column, card.Caption, card.Value));
                Tip(row, view.Snapshot, card.Tip, 0x5C1A80 + i);
            }
        }

        return y;
    }

    private enum CreatureLine
    {
        Own,
        Armor,
        Stats,
        Text
    }
}
