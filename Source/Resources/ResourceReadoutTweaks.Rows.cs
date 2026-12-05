using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

public static partial class ResourceReadoutTweaks
{
    private sealed class DragGroup
    {
        public int id = -1;
        public bool simple;
        public ThingCategoryDef? parent;
        public readonly List<Def> rows = new List<Def>();
        public List<Def> all = new List<Def>();
        public Action<int, int>? onReorder;
    }

    // Keyed by parent and open mask, so Dubs Mint Menus' pinned copy stays out of the joined set.
    private static readonly Dictionary<(Def?, int), DragGroup> Groups = new Dictionary<(Def?, int), DragGroup>();
    private static readonly Stack<DragGroup> Parents = new Stack<DragGroup>();
    private static DragGroup? simpleGroup;

    // The categorized lists drawn this repaint, for the joined drag set.
    private static readonly Dictionary<int, DragGroup> JoinedById = new Dictionary<int, DragGroup>();
    private static readonly List<int> JoinedIds = new List<int>();
    private static readonly Action<int, int, int, int> OnMoveAcross = MoveAcross;

    // Set once the top-level loop is taken over; vanilla's own loop then draws nothing.
    public static bool DrawsTopLevel;
    private static readonly List<ThingCategoryDef> NoCategories = new List<ThingCategoryDef>();

    // Draws the categorized top level in place of vanilla's loop, joining every open list into one drag set.
    public static void DrawTopLevel(Listing_ResourceReadout listing)
    {
        if (!DrawsTopLevel || DoThingDef == null)
        {
            return;
        }

        bool repaint = Event.current.type == EventType.Repaint;
        if (repaint)
        {
            JoinedById.Clear();
            JoinedIds.Clear();
        }

        List<Def> top = TopLevel();
        Parents.Push(BeginGroup(null, CategorizedOpenMask, top, simple: false));
        try
        {
            DrawList(listing, top, 0, 0, CategorizedOpenMask);
        }
        finally
        {
            Parents.Clear();
        }

        if (repaint && Settings.editResourceReadout && JoinedIds.Count > 1)
        {
            ReorderableWidget.NewMultiGroup(JoinedIds, OnMoveAcross);
        }
    }

    public static void DrawChildren(Listing_ResourceReadout listing, TreeNode_ThingCategory node, int indentLevel, int openMask)
    {
        List<Def> children = Children(node.catDef);
        Parents.Push(BeginGroup(node.catDef, openMask, children, simple: false));
        try
        {
            DrawList(listing, children, indentLevel, indentLevel + 1, openMask);
        }
        finally
        {
            if (Parents.Count > 0)
            {
                Parents.Pop();
            }
        }
    }

    private static void DrawList(Listing_ResourceReadout listing, List<Def> list, int categoryNest, int thingNest, int openMask)
    {
        foreach (Def child in list)
        {
            if (child is ThingCategoryDef category)
            {
                listing.DoCategory(category.treeNode, categoryNest, openMask);
            }
            else if (child is ThingDef thing && thing.PlayerAcquirable)
            {
                DoThingDef!(listing, thing, thingNest);
            }
        }
    }

    public static void EndTopLevel()
    {
        Parents.Clear();
    }

    public static void BeginSimple(List<Def> all)
    {
        simpleGroup = BeginGroup(null, 0, all, simple: true);
    }

    public static void EndSimple()
    {
        simpleGroup = null;
    }

    public static void CategoryRow(Listing_ResourceReadout listing, TreeNode_ThingCategory node, int nestLevel, int openMask)
    {
        // Rows outside our lists, such as Dubs Mint Menus' pinned section, are left alone.
        Rect rect = TreeRowRect(listing, nestLevel);
        Row(Parents.Count > 0 ? Parents.Peek() : null, node.catDef, rect);
        DrawCategoryName(rect, node.catDef);
    }

    public static void ThingRow(Listing_ResourceReadout listing, ThingDef def, int nestLevel)
    {
        Rect rect = TreeRowRect(listing, nestLevel);
        Row(Parents.Count > 0 ? Parents.Peek() : null, def, rect);
        DrawThingName(rect, def);
    }

    public static void SimpleRow(Rect rect, ThingDef def)
    {
        Row(simpleGroup, def, rect);
    }

    // The rect vanilla uses for the row, right of the open/close arrow.
    private static Rect TreeRowRect(Listing_ResourceReadout listing, int nestLevel)
    {
        Rect rect = new Rect(0f, listing.CurHeight, listing.ColumnWidth, listing.lineHeight);
        rect.xMin = nestLevel * listing.nestIndentWidth + 18f;
        return rect;
    }

    private static DragGroup BeginGroup(ThingCategoryDef? parent, int openMask, List<Def> all, bool simple)
    {
        if (!Groups.TryGetValue((parent, openMask), out DragGroup? group))
        {
            group = new DragGroup { simple = simple, parent = parent };
            DragGroup captured = group;
            group.onReorder = (from, to) => Reorder(captured, from, to);
            Groups[(parent, openMask)] = group;
        }

        group.all = all;

        // Group ids exist only on repaint; other events reuse the last one, as vanilla does.
        if (Event.current.type == EventType.Repaint)
        {
            group.rows.Clear();
            // A zero-size area, or hovering anywhere in a list would drop at its end.
            group.id = Settings.editResourceReadout
                ? ReorderableWidget.NewGroup(group.onReorder, ReorderableDirection.Vertical, Rect.zero)
                : -1;

            if (group.id >= 0 && !simple && openMask == CategorizedOpenMask)
            {
                JoinedById[group.id] = group;
                JoinedIds.Add(group.id);
            }
        }

        return group;
    }

    private static void Row(DragGroup? group, Def def, Rect rect)
    {
        Event current = Event.current;
        bool improvedThing = def is ThingDef && Improved;
        if (improvedThing)
        {
            HandleClick(rect, (ThingDef)def);
        }

        // An improved thing row's own tooltip says when it counts everything.
        if (!improvedThing && OverRow(rect) && IsMarkedCountAll(def))
        {
            TooltipHandler.TipRegionByKey(rect, "VUIP.ResourceCountingAllTip");
        }

        if (group != null && group.id >= 0 && Settings.editResourceReadout)
        {
            if (current.type == EventType.Repaint)
            {
                group.rows.Add(def);
            }

            if (!overInspectTabs)
            {
                ReorderableWidget.Reorderable(group.id, rect);
            }

            // Otherwise the click also starts a box selection on the map underneath.
            if (current.type == EventType.MouseDown && current.button == 0 && OverRow(rect))
            {
                current.Use();
            }
        }

        if (Settings.editResourceReadout && current.type == EventType.MouseDown && current.button == 1 && OverRow(rect))
        {
            OpenMenu(def, group?.simple ?? !Prefs.ResourceReadoutCategorized);
            current.Use();
        }
    }

    private static void Reorder(DragGroup group, int from, int to)
    {
        if (from < 0 || from >= group.rows.Count)
        {
            return;
        }

        Def dragged = group.rows[from];
        SaveOrder(group, Place(group, dragged, to));
        NotifyChanged();
    }

    private static void MoveAcross(int from, int fromId, int to, int toId)
    {
        if (!JoinedById.TryGetValue(fromId, out DragGroup? source)
            || !JoinedById.TryGetValue(toId, out DragGroup? target)
            || from < 0 || from >= source.rows.Count)
        {
            return;
        }

        Def dragged = source.rows[from];
        if (dragged is ThingCategoryDef category && IsWithin(target.parent, category))
        {
            Messages.Message("VUIP.ResourceMoveIntoItself".Translate(), MessageTypeDefOf.RejectInput, historical: false);
            return;
        }

        SetParent(dragged, target.parent);
        SaveOrder(target, Place(target, dragged, to));
        NotifyChanged();
    }

    // The list order with the dragged row placed at "to", which counts visible rows only.
    private static List<Def> Place(DragGroup group, Def dragged, int to)
    {
        List<Def> order = new List<Def>(group.all);
        order.Remove(dragged);

        int index = -1;
        if (to >= 0 && to < group.rows.Count)
        {
            index = order.IndexOf(group.rows[to]);
        }
        else if (group.rows.Count > 0)
        {
            Def last = group.rows[group.rows.Count - 1];
            index = last == dragged ? -1 : order.IndexOf(last) + 1;
        }

        if (index < 0)
        {
            index = order.Count;
        }

        order.Insert(index, dragged);
        return order;
    }

    private static void SaveOrder(DragGroup group, List<Def> order)
    {
        List<string> saved = group.simple ? Settings.resourceOrderSimple : Settings.resourceOrderCategorized;
        HashSet<string> keys = new HashSet<string>();
        foreach (Def def in order)
        {
            keys.Add(KeyFor(def));
        }

        // Ranks only compare siblings, so the list is rewritten as one block at the end.
        saved.RemoveAll(keys.Contains);
        foreach (Def def in order)
        {
            saved.Add(KeyFor(def));
        }
    }
}
