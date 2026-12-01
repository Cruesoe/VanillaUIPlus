using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

public sealed partial class Dialog_MainButtonSettings
{
    private const float RowHeight = 28f;
    private const float HeaderRowHeight = 30f;
    private const float Indent = 22f;
    private const float NewMenuHeight = 30f;

    private enum RowKind
    {
        BarHeader,
        HiddenHeader,
        Entry,
        EmptyMenu,
        EmptyHidden
    }

    private struct TreeRow
    {
        public RowKind Kind;
        public MainButtonLayoutEntry? Entry;
        public int Depth;
        // The menu a row sits in, for tabs in a menu and an empty menu's placeholder.
        public string MenuId;
        // A menu row's number of tabs.
        public int Count;
        public Rect Rect;
    }

    // Lifetime: the window. Menus are open unless folded here.
    private readonly HashSet<string> collapsed = new HashSet<string>();
    private readonly List<TreeRow> rows = new List<TreeRow>();
    private Vector2 treeScroll;

    private void DrawTree(Rect rect)
    {
        Rect outRect = new Rect(rect.x, rect.y, rect.width, rect.height - NewMenuHeight - 8f);
        Widgets.DrawMenuSection(outRect);
        Rect inner = outRect.ContractedBy(4f);
        BuildRows();
        float height = 0f;
        foreach (TreeRow row in rows)
        {
            height += IsHeader(row.Kind) ? HeaderRowHeight : RowHeight;
        }

        Rect view = new Rect(0f, 0f, inner.width - 16f, height);
        Widgets.BeginScrollView(inner, ref treeScroll, view);
        float y = 0f;
        for (int i = 0; i < rows.Count; i++)
        {
            TreeRow row = rows[i];
            float rowHeight = IsHeader(row.Kind) ? HeaderRowHeight : RowHeight;
            row.Rect = new Rect(0f, y, view.width, rowHeight);
            rows[i] = row;
            DrawTreeRow(row, i);
            y += rowHeight;
        }

        if (dragging != null && Mouse.IsOver(new Rect(0f, treeScroll.y, view.width, inner.height)))
        {
            TreeDrop();
        }

        Widgets.EndScrollView();

        Rect newMenu = new Rect(rect.x, outRect.yMax + 8f, Mathf.Min(rect.width, Mathf.Max(160f, TextCache.Width(TextCache.Key("VUIP.MainBarNewMenu")) + 24f)), NewMenuHeight);
        TooltipHandler.TipRegion(newMenu, TextCache.Key("VUIP.MainBarNewMenuTip"));
        if (dragging == null && Widgets.ButtonText(newMenu, TextCache.Key("VUIP.MainBarNewMenu")))
        {
            MainButtonLayout.PromptNewMenu(null, menu => Select(menu));
        }
    }

    private static bool IsHeader(RowKind kind) => kind == RowKind.BarHeader || kind == RowKind.HiddenHeader;

    // On the bar in bar order, each menu followed by its tabs unless folded, then the hidden tabs.
    private void BuildRows()
    {
        rows.Clear();
        List<MainButtonLayoutEntry> entries = UiPlusMod.Settings.mainButtons;
        rows.Add(new TreeRow { Kind = RowKind.BarHeader, MenuId = string.Empty });
        foreach (MainButtonLayoutEntry entry in entries)
        {
            if (MainButtonLayout.IsMenu(entry))
            {
                int menuRow = rows.Count;
                rows.Add(new TreeRow { Kind = RowKind.Entry, Entry = entry, MenuId = string.Empty });
                bool open = !collapsed.Contains(entry.defName);
                int count = 0;
                foreach (MainButtonLayoutEntry tab in entries)
                {
                    if (MainButtonLayout.IsMenu(tab) || tab.placement != MainButtonPlacement.Dropdown || MainButtonLayout.MenuKey(tab) != entry.defName)
                    {
                        continue;
                    }

                    count++;
                    if (open)
                    {
                        rows.Add(new TreeRow { Kind = RowKind.Entry, Entry = tab, Depth = 1, MenuId = entry.defName });
                    }
                }

                TreeRow header = rows[menuRow];
                header.Count = count;
                rows[menuRow] = header;
                if (open && count == 0)
                {
                    rows.Add(new TreeRow { Kind = RowKind.EmptyMenu, Depth = 1, MenuId = entry.defName });
                }
            }
            else if (entry.placement == MainButtonPlacement.Bar && MainButtonLayout.DefOf(entry) != null)
            {
                rows.Add(new TreeRow { Kind = RowKind.Entry, Entry = entry, MenuId = string.Empty });
            }
        }

        rows.Add(new TreeRow { Kind = RowKind.HiddenHeader, MenuId = string.Empty });
        bool anyHidden = false;
        foreach (MainButtonLayoutEntry entry in entries)
        {
            if (!MainButtonLayout.IsMenu(entry) && entry.placement == MainButtonPlacement.Hidden && MainButtonLayout.DefOf(entry) != null)
            {
                anyHidden = true;
                rows.Add(new TreeRow { Kind = RowKind.Entry, Entry = entry, MenuId = string.Empty });
            }
        }

        if (!anyHidden)
        {
            rows.Add(new TreeRow { Kind = RowKind.EmptyHidden, MenuId = string.Empty });
        }
    }

    private void DrawTreeRow(TreeRow row, int index)
    {
        Rect rect = row.Rect;
        switch (row.Kind)
        {
            case RowKind.BarHeader:
            case RowKind.HiddenHeader:
                RowLabel(new Rect(rect.x + 4f, rect.y + 4f, rect.width - 8f, rect.height - 4f),
                    TextCache.Key(row.Kind == RowKind.BarHeader ? "VUIP.MainBarGroupBar" : "VUIP.MainBarGroupHidden"), Color.white);
                UiWidgets.LineHorizontal(rect.x, rect.yMax - 1f, rect.width, UiStyle.Divider);
                return;
            case RowKind.EmptyMenu:
            case RowKind.EmptyHidden:
                RowLabel(new Rect(rect.x + 8f + row.Depth * Indent, rect.y, rect.width, rect.height),
                    TextCache.Key(row.Kind == RowKind.EmptyMenu ? "VUIP.MainBarMenuEmpty" : "VUIP.MainBarHiddenEmpty"), UiStyle.Muted);
                return;
        }

        MainButtonLayoutEntry entry = row.Entry!;
        bool menu = MainButtonLayout.IsMenu(entry);
        if (ReferenceEquals(entry, selected))
        {
            Widgets.DrawBoxSolid(rect, UiStyle.Selected);
        }
        else if (ReferenceEquals(entry, dragging))
        {
            Widgets.DrawBoxSolid(rect, UiStyle.DragSource);
        }
        else if (index % 2 == 0)
        {
            Widgets.DrawBoxSolid(rect, UiStyle.RowAlt);
        }

        float x = rect.x + 4f + row.Depth * Indent;
        DrawGrip(new Rect(x, rect.y, 12f, rect.height));
        x += 16f;
        Rect fold = new Rect(x, rect.y + (rect.height - 16f) / 2f, 16f, 16f);
        if (menu)
        {
            bool open = !collapsed.Contains(entry.defName);
            GUI.DrawTexture(fold, open ? TexButton.Collapse : TexButton.Reveal);
        }

        x += 20f;
        Rect icon = new Rect(x, rect.y + (rect.height - 22f) / 2f, 22f, 22f);
        if (MainButtonPainter.ResolveIcon(menu ? null : MainButtonLayout.DefOf(entry), entry) is { } tex)
        {
            GUI.DrawTexture(icon, tex);
        }

        x = icon.xMax + 6f;
        string tag = menu ? CountTag(row.Count) : MainButtonLayout.HiddenByMod(entry) ? TextCache.Key("VUIP.MainBarHiddenByMod") : string.Empty;
        float tagWidth = tag.Length == 0 ? 0f : Mathf.Min(rect.width * 0.45f, TextCache.Width(tag) + 8f);
        Color nameColor = MainButtonLayout.HiddenByMod(entry) || entry.placement == MainButtonPlacement.Hidden && !menu ? UiStyle.Soft : Color.white;
        Text.WordWrap = false;
        RowLabel(new Rect(x, rect.y, rect.xMax - x - tagWidth - 4f, rect.height), TextCache.Truncate(MainButtonLayout.Label(entry), rect.xMax - x - tagWidth - 4f), nameColor);
        if (tagWidth > 0f)
        {
            Text.Anchor = TextAnchor.MiddleRight;
            GUI.color = UiStyle.Muted;
            Widgets.Label(new Rect(rect.xMax - tagWidth - 4f, rect.y, tagWidth, rect.height), TextCache.Truncate(tag, tagWidth));
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;
        }

        Text.WordWrap = true;
        if (dragging != null)
        {
            return;
        }

        Widgets.DrawHighlightIfMouseover(rect);
        if (menu && Widgets.ButtonInvisible(fold))
        {
            if (!collapsed.Remove(entry.defName))
            {
                collapsed.Add(entry.defName);
            }

            return;
        }

        Widgets.DraggableResult result = Widgets.ButtonInvisibleDraggable(rect);
        if (result == Widgets.DraggableResult.Pressed)
        {
            Select(entry);
        }
        else if (result == Widgets.DraggableResult.Dragged)
        {
            Select(entry);
            dragging = entry;
        }
    }

    // Lifetime: the session; one string per tab count.
    private static readonly Dictionary<int, string> CountTags = new Dictionary<int, string>();

    private static string CountTag(int count)
    {
        if (!CountTags.TryGetValue(count, out string? tag))
        {
            tag = "VUIP.MainBarMenuCount".Translate(count);
            CountTags[count] = tag;
        }

        return tag;
    }

    private static void RowLabel(Rect rect, string text, Color color)
    {
        GUI.color = color;
        Text.Anchor = TextAnchor.MiddleLeft;
        Widgets.Label(rect, text);
        Text.Anchor = TextAnchor.UpperLeft;
        GUI.color = Color.white;
    }

    private static void DrawGrip(Rect rect)
    {
        GUI.color = UiStyle.Faded;
        float cx = rect.center.x;
        float cy = rect.center.y;
        for (int i = -1; i <= 1; i++)
        {
            Widgets.DrawLineHorizontal(cx - 4f, cy + i * 3.5f, 8f);
        }

        GUI.color = Color.white;
    }

    // Works out where the dragged entry would land from the row under the cursor, and marks it.
    private void TreeDrop()
    {
        float mouseY = Event.current.mousePosition.y;
        int index = -1;
        for (int i = 0; i < rows.Count; i++)
        {
            if (mouseY < rows[i].Rect.yMax)
            {
                index = i;
                break;
            }
        }

        if (index < 0)
        {
            index = rows.Count - 1;
        }

        TreeRow row = rows[index];
        bool draggingMenu = MainButtonLayout.IsMenu(dragging!);
        float within = (mouseY - row.Rect.y) / row.Rect.height;
        bool upper = within < 0.5f;
        Rect highlight = default;
        float lineY = -1f;
        int lineDepth = 0;
        Drop target = default;
        switch (row.Kind)
        {
            case RowKind.BarHeader:
                target = Drop.To(MainButtonPlacement.Bar, string.Empty, NextAt(index + 1, 0, false));
                lineY = row.Rect.yMax;
                break;
            case RowKind.HiddenHeader:
            case RowKind.EmptyHidden:
                if (!draggingMenu)
                {
                    target = Drop.To(MainButtonPlacement.Hidden, string.Empty, row.Kind == RowKind.HiddenHeader ? NextAt(index + 1, 0, true) : null);
                    lineY = row.Kind == RowKind.HiddenHeader ? row.Rect.yMax : row.Rect.y;
                }
                else
                {
                    target = Drop.To(MainButtonPlacement.Bar, string.Empty, null);
                    lineY = BarEndY();
                }

                break;
            case RowKind.EmptyMenu:
                if (!draggingMenu)
                {
                    target = Drop.To(MainButtonPlacement.Dropdown, row.MenuId, null);
                    highlight = row.Rect;
                }

                break;
            default:
                MainButtonLayoutEntry entry = row.Entry!;
                bool inHidden = row.Depth == 0 && !MainButtonLayout.IsMenu(entry) && entry.placement == MainButtonPlacement.Hidden;
                if (row.Depth == 1)
                {
                    if (draggingMenu)
                    {
                        break;
                    }

                    target = Drop.To(MainButtonPlacement.Dropdown, row.MenuId, upper ? entry : NextAt(index + 1, 1, false));
                    lineY = upper ? row.Rect.y : row.Rect.yMax;
                    lineDepth = 1;
                }
                else if (inHidden)
                {
                    if (draggingMenu)
                    {
                        target = Drop.To(MainButtonPlacement.Bar, string.Empty, null);
                        lineY = BarEndY();
                        break;
                    }

                    target = Drop.To(MainButtonPlacement.Hidden, string.Empty, upper ? entry : NextAt(index + 1, 0, true));
                    lineY = upper ? row.Rect.y : row.Rect.yMax;
                }
                else if (MainButtonLayout.IsMenu(entry) && !draggingMenu && within > 0.25f && within < 0.75f && !ReferenceEquals(entry, dragging))
                {
                    target = Drop.To(MainButtonPlacement.Dropdown, entry.defName, null);
                    highlight = row.Rect;
                }
                else if (!MainButtonLayout.IsMenu(entry) && !draggingMenu && within > 0.25f && within < 0.75f && !ReferenceEquals(entry, dragging))
                {
                    target = Drop.Group(entry);
                    highlight = row.Rect;
                }
                else
                {
                    target = Drop.To(MainButtonPlacement.Bar, string.Empty, upper ? entry : NextAt(index + 1, 0, false));
                    lineY = upper ? row.Rect.y : NextBarRowY(index);
                }

                break;
        }

        drop = target;
        if (!target.Valid || Event.current.type != EventType.Repaint)
        {
            return;
        }

        if (highlight.width > 0f)
        {
            GUI.color = UiStyle.DropLine;
            Widgets.DrawBox(highlight, 2);
            GUI.color = Color.white;
        }
        else if (lineY >= 0f)
        {
            float x = 4f + lineDepth * Indent;
            UiWidgets.DropLine(x, lineY, rows[0].Rect.width - x);
        }
    }

    // The next entry row at that depth in the same group (bar or hidden), skipping a menu's tabs; null at the group's end.
    private MainButtonLayoutEntry? NextAt(int from, int depth, bool hidden)
    {
        for (int i = from; i < rows.Count; i++)
        {
            TreeRow row = rows[i];
            if (IsHeader(row.Kind) || row.Depth < depth)
            {
                return null;
            }

            if (row.Kind == RowKind.Entry && row.Depth == depth)
            {
                bool rowHidden = !MainButtonLayout.IsMenu(row.Entry!) && row.Entry!.placement == MainButtonPlacement.Hidden;
                return rowHidden == hidden ? row.Entry : null;
            }
        }

        return null;
    }

    // The line under a bar row and its menu's tabs, where the next bar row starts.
    private float NextBarRowY(int index)
    {
        for (int i = index + 1; i < rows.Count; i++)
        {
            if (rows[i].Depth == 0)
            {
                return rows[i].Rect.y;
            }
        }

        return rows[rows.Count - 1].Rect.yMax;
    }

    private float BarEndY()
    {
        for (int i = 0; i < rows.Count; i++)
        {
            if (rows[i].Kind == RowKind.HiddenHeader)
            {
                return rows[i].Rect.y;
            }
        }

        return 0f;
    }
}
