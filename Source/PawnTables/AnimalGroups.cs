using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace VanillaUIPlus;

/// <summary>Collapsed species are left out of the table's pawn list.</summary>
public static class AnimalGroups
{
    public const int HeaderHeight = 28;

    private static readonly ConditionalWeakTable<PawnTable, List<AnimalGroup>> tableGroups = new ConditionalWeakTable<PawnTable, List<AnimalGroup>>();

    // Expanded species per tab, kept between openings of the tab until the game is unloaded.
    private static readonly HashSet<ThingDef> expandedAnimals = new HashSet<ThingDef>();
    private static readonly HashSet<ThingDef> expandedWildlife = new HashSet<ThingDef>();

    public sealed class AnimalGroup
    {
        public ThingDef Race = null!;
        public List<Pawn> Pawns = new List<Pawn>();
        public int Start;
        public int End;
        public string? RevengeText;
        public string? RevengeTip;
        // Built on first draw; groups are rebuilt whenever the table recaches.
        public string? HeaderLabel;
    }

    public static void CollapseAll()
    {
        expandedAnimals.Clear();
        expandedWildlife.Clear();
    }

    private static HashSet<ThingDef> Expanded(PawnTable table)
    {
        return table is PawnTable_Wildlife ? expandedWildlife : expandedAnimals;
    }

    public static bool Applies(PawnTable table)
    {
        bool enabled = table switch
        {
            PawnTable_Animals => UiPlusMod.Settings.groupAnimalsBySpecies,
            PawnTable_Wildlife => UiPlusMod.Settings.groupWildlifeBySpecies,
            _ => false,
        };
        return enabled && !UiParts.Off(UiPart.AnimalGroups) && !GroupedPawnsListsCompat.Handles(table);
    }

    public static List<AnimalGroup>? Get(PawnTable table)
    {
        return tableGroups.TryGetValue(table, out List<AnimalGroup>? groups) ? groups : null;
    }

    // Every pawn in the table, including those in collapsed species, which PawnsListForReading leaves out.
    public static IEnumerable<Pawn> AllPawns(PawnTable table)
    {
        List<AnimalGroup>? groups = Get(table);
        return groups == null ? table.PawnsListForReading : groups.SelectMany(g => g.Pawns);
    }

    public static void Clear(PawnTable table)
    {
        tableGroups.Remove(table);
    }

    // Orders species as vanilla does (Animals: petness, body size, label; Wildlife: largest first, label), keeps each species' sorted order, and drops collapsed species' rows.
    public static List<Pawn> Group(PawnTable table, IEnumerable<Pawn> sorted)
    {
        List<AnimalGroup> groups = new List<AnimalGroup>();
        List<Pawn> visible = new List<Pawn>();
        HashSet<ThingDef> expanded = Expanded(table);
        IEnumerable<IGrouping<ThingDef, Pawn>> bySpecies = sorted.GroupBy(p => p.def);
        bySpecies = table is PawnTable_Wildlife
            ? bySpecies.OrderByDescending(g => g.Key.race?.baseBodySize ?? 0f).ThenBy(g => g.Key.label)
            : bySpecies.OrderBy(g => g.Key.race?.petness ?? 0f).ThenBy(g => g.Key.race?.baseBodySize ?? 0f).ThenBy(g => g.Key.label);
        foreach (IGrouping<ThingDef, Pawn> species in bySpecies)
        {
            AnimalGroup group = new AnimalGroup { Race = species.Key, Start = visible.Count };
            foreach (Pawn pawn in species)
            {
                group.Pawns.Add(pawn);
                if (expanded.Contains(species.Key))
                {
                    visible.Add(pawn);
                }
            }

            group.End = visible.Count;
            groups.Add(group);
        }

        tableGroups.Remove(table);
        tableGroups.Add(table, groups);
        return visible;
    }

    public static void Draw(PawnTable table, List<AnimalGroup> groups, Vector2 position, ref Vector2 scrollPosition, Vector2 size,
        List<float> columnWidths, List<float> rowHeights, List<Pawn> pawns, List<LookTargets> lookTargets, float headerHeight, float heightNoScrollbar)
    {
        float availableWidth = size.x - 16f;
        List<PawnColumnDef> columns = table.Columns;
        int x = 0;
        for (int i = 0; i < columns.Count; i++)
        {
            int width = ColumnWidth(i, columns.Count, columnWidths, availableWidth, x);
            columns[i].Worker.DoHeader(new Rect((int)position.x + x, (int)position.y, width, (int)headerHeight), table);
            x += width;
        }

        Rect outRect = new Rect((int)position.x, (int)position.y + (int)headerHeight, (int)size.x, (int)size.y - (int)headerHeight);
        Rect viewRect = new Rect(0f, 0f, outRect.width - 16f, (int)heightNoScrollbar - (int)headerHeight);
        Widgets.BeginScrollView(outRect, ref scrollPosition, viewRect);
        ThingDef? toggled = null;
        int y = 0;
        foreach (AnimalGroup group in groups)
        {
            // Headers outside the scrolled view are skipped, as rows are; their controls check every animal of the species.
            bool visible = y + HeaderHeight >= scrollPosition.y && y <= scrollPosition.y + outRect.height;
            if (visible && DrawHeader(new Rect(0f, y, viewRect.width, HeaderHeight), group, table, columns, columnWidths, availableWidth))
            {
                toggled = group.Race;
            }

            y += HeaderHeight;
            y = DrawRows(table, columns, group, y, scrollPosition, outRect.height, viewRect.width, availableWidth, columnWidths, rowHeights, pawns, lookTargets);
        }

        Widgets.EndScrollView();
        if (toggled != null)
        {
            Toggle(toggled, groups, table, Event.current.shift);
        }
    }

    // Matches the table's integer column widths, with the last column taking the remainder.
    private static int ColumnWidth(int index, int count, List<float> columnWidths, float availableWidth, int usedWidth)
    {
        return index == count - 1 ? (int)(availableWidth - usedWidth) : (int)columnWidths[index];
    }

    // The title runs up to the first column with a group control; those columns get cells that apply to the whole species.
    private static bool DrawHeader(Rect rect, AnimalGroup group, PawnTable table, List<PawnColumnDef> columns, List<float> columnWidths, float availableWidth)
    {
        bool isCollapsed = !Expanded(table).Contains(group.Race);
        UiWidgets.LineHorizontal(rect.x, rect.y, rect.width, UiStyle.Border);
        Widgets.DrawLightHighlight(rect);
        if (Mouse.IsOver(rect))
        {
            Widgets.DrawHighlight(rect);
        }

        float titleWidth = -1f;
        int x = 0;
        for (int i = 0; i < columns.Count; i++)
        {
            int width = ColumnWidth(i, columns.Count, columnWidths, availableWidth, x);
            if (AnimalGroupControls.HasControl(columns[i]))
            {
                if (titleWidth < 0f)
                {
                    titleWidth = x;
                }

                AnimalGroupControls.Draw(new Rect(rect.x + x, rect.y, width, rect.height), columns[i], group, table);
            }

            x += width;
        }

        Rect titleRect = new Rect(rect.x, rect.y, titleWidth < 0f ? rect.width : titleWidth, rect.height);
        Rect arrowRect = new Rect(titleRect.x + 6f, titleRect.y + (titleRect.height - 18f) / 2f, 18f, 18f);
        GUI.DrawTexture(arrowRect, isCollapsed ? TexButton.Reveal : TexButton.Collapse);
        Rect iconRect = new Rect(arrowRect.xMax + 6f, titleRect.y + 2f, titleRect.height - 4f, titleRect.height - 4f);
        Widgets.DefIcon(iconRect, group.Race);
        Rect labelRect = new Rect(iconRect.xMax + 6f, titleRect.y, titleRect.xMax - iconRect.xMax - 6f, titleRect.height);
        Text.Anchor = TextAnchor.MiddleLeft;
        Text.WordWrap = false;
        group.HeaderLabel ??= "VUIP.AnimalGroupHeader".Translate(group.Race.LabelCap, group.Pawns.Count);
        Widgets.Label(labelRect, group.HeaderLabel);
        Text.WordWrap = true;
        Text.Anchor = TextAnchor.UpperLeft;
        TooltipHandler.TipRegion(titleRect, TextCache.Key(isCollapsed ? "VUIP.AnimalGroupExpandTip" : "VUIP.AnimalGroupCollapseTip"));
        return Widgets.ButtonInvisible(titleRect);
    }

    // Draws one species' rows as vanilla PawnTableOnGUI does, merging groupable cells only within the species.
    private static int DrawRows(PawnTable table, List<PawnColumnDef> columns, AnimalGroup group, int top, Vector2 scrollPosition, float visibleHeight,
        float rowWidth, float availableWidth, List<float> columnWidths, List<float> rowHeights, List<Pawn> pawns, List<LookTargets> lookTargets)
    {
        int x = 0;
        for (int i = 0; i < columns.Count; i++)
        {
            PawnColumnDef column = columns[i];
            int width = ColumnWidth(i, columns.Count, columnWidths, availableWidth, x);
            int y = top;
            for (int k = group.Start; k < group.End; k++)
            {
                UiWidgets.LineHorizontal(x, y, width, UiStyle.Border);
                Rect cell = new Rect(x, y, width, (int)rowHeights[k]);
                Pawn pawn = pawns[k];
                bool merged = false;
                if (column.groupable)
                {
                    int last = k;
                    for (int l = k + 1; l < group.End && column.Worker.CanGroupWith(pawns[k], pawns[l]); l++)
                    {
                        cell.yMax += (int)rowHeights[l];
                        last = l;
                        merged = true;
                    }

                    k = last;
                }

                if (!(y - scrollPosition.y + (int)rowHeights[k] < 0f) && !(y - scrollPosition.y > visibleHeight))
                {
                    column.Worker.DoCell(cell, pawn, table);
                    if (merged)
                    {
                        UiWidgets.LineVertical(cell.xMin, cell.yMin, cell.height, UiStyle.Border);
                        UiWidgets.LineVertical(cell.xMax, cell.yMin, cell.height, UiStyle.Border);
                    }
                }

                GUI.color = Color.white;
                y += (int)cell.height;
            }

            x += width;
        }

        int rowY = top;
        for (int k = group.Start; k < group.End; k++)
        {
            Rect row = new Rect(0f, rowY, rowWidth, (int)rowHeights[k]);
            if (Find.Selector.IsSelected(pawns[k]))
            {
                Widgets.DrawHighlight(row, 0.6f);
            }

            if (Mouse.IsOver(row))
            {
                Widgets.DrawHighlight(row);
                lookTargets[k].Highlight(arrow: true, pawns[k].IsColonist);
            }

            if (pawns[k].Downed)
            {
                GUI.color = new Color(1f, 0f, 0f, 0.5f);
                Widgets.DrawLineHorizontal(0f, row.center.y, rowWidth);
                GUI.color = Color.white;
            }

            rowY += (int)rowHeights[k];
        }

        return rowY;
    }

    // Shift applies the clicked species' change to every species.
    private static void Toggle(ThingDef race, List<AnimalGroup> groups, PawnTable table, bool all)
    {
        HashSet<ThingDef> expanded = Expanded(table);
        bool expand = !expanded.Contains(race);
        if (all)
        {
            foreach (AnimalGroup group in groups)
            {
                if (expand)
                {
                    expanded.Add(group.Race);
                }
                else
                {
                    expanded.Remove(group.Race);
                }
            }
        }
        else if (expand)
        {
            expanded.Add(race);
        }
        else
        {
            expanded.Remove(race);
        }

        (expand ? SoundDefOf.TabOpen : SoundDefOf.TabClose).PlayOneShotOnCamera();

        // Notify_PawnsChanged also resizes the tab to the new table height.
        table.SetDirty();
        (Find.MainTabsRoot.OpenTab?.TabWindow as MainTabWindow_PawnTable)?.Notify_PawnsChanged();
    }
}
