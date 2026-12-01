using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

public static partial class ResourceReadoutTweaks
{
    private static readonly Dictionary<string, int> SimpleRanks = new Dictionary<string, int>();
    private static readonly Dictionary<string, int> CategorizedRanks = new Dictionary<string, int>();
    private static readonly HashSet<ThingDef> CountAllDefs = new HashSet<ThingDef>();
    private static readonly HashSet<Def> HiddenDefs = new HashSet<Def>();
    private static readonly Dictionary<ThingCategoryDef, List<Def>> OrderedChildren = new Dictionary<ThingCategoryDef, List<Def>>();
    private static readonly List<Def> OrderedTopLevel = new List<Def>();
    private static List<ThingCategoryDef>? orderedTopLevelSource;
    private static readonly List<Def> OrderedSimple = new List<Def>();
    private static Dictionary<ThingDef, int>? orderedSimpleSource;
    private static int orderedSimpleSourceCount = -1;
    private static readonly Dictionary<ThingCategoryDef, bool> HasResourcesCache = new Dictionary<ThingCategoryDef, bool>();


    // Rows moved out of their vanilla list, with their new parent (null for the top level), and the reverse lookup.
    private static readonly Dictionary<Def, ThingCategoryDef?> Moved = new Dictionary<Def, ThingCategoryDef?>();
    private static readonly Dictionary<ThingCategoryDef, List<Def>> MovedInto = new Dictionary<ThingCategoryDef, List<Def>>();
    private static readonly List<Def> MovedToTop = new List<Def>();

    // Hidden rows are left out of the readout but still count towards their category.
    public static bool ShowThing(int count, ThingDef def)
    {
        return !IsHidden(def) && (count != 0 || (Settings.showZeroResources && def.CountAsResource));
    }

    public static bool ShowCategory(int count, TreeNode_ThingCategory node)
    {
        return !IsHidden(node.catDef) && (count != 0 || (Settings.showZeroResources && HasResources(node.catDef)));
    }

    public static bool ShowSimple(int count, ThingDef def)
    {
        return !IsHidden(def) && (count > 0 || def.resourceReadoutAlwaysShow || (Settings.showZeroResources && def.PlayerAcquirable));
    }

    private static bool IsHidden(Def def)
    {
        EnsureCaches();
        return HiddenDefs.Count > 0 && HiddenDefs.Contains(def);
    }

    // Categories that could never hold a counted resource stay hidden even with zero counts shown.
    private static bool HasResources(ThingCategoryDef category)
    {
        if (HasResourcesCache.TryGetValue(category, out bool has))
        {
            return has;
        }

        HasResourcesCache[category] = false;
        foreach (Def child in Children(category))
        {
            if (child is ThingCategoryDef inner ? HasResources(inner) : IsAcquirableResource((ThingDef)child))
            {
                has = true;
                break;
            }
        }

        HasResourcesCache[category] = has;
        return has;
    }

    private static bool IsAcquirableResource(ThingDef def)
    {
        return def.CountAsResource && def.PlayerAcquirable;
    }

    // Every read of vanilla's top-level list; empty once DrawTopLevel draws it.
    public static List<ThingCategoryDef> VanillaTopLevel(List<ThingCategoryDef> vanilla)
    {
        if (orderedTopLevelSource != vanilla)
        {
            orderedTopLevelSource = vanilla;
            OrderedTopLevel.Clear();
        }

        return DrawsTopLevel && DoThingDef != null ? NoCategories : vanilla;
    }

    public static List<Def> TopLevel()
    {
        EnsureCaches();
        if (OrderedTopLevel.Count == 0 && orderedTopLevelSource != null)
        {
            foreach (ThingCategoryDef category in orderedTopLevelSource)
            {
                if (!Moved.ContainsKey(category))
                {
                    OrderedTopLevel.Add(category);
                }
            }

            OrderedTopLevel.AddRange(MovedToTop);
            Sort(OrderedTopLevel, CategorizedRanks);
        }

        return OrderedTopLevel;
    }

    public static List<Def> Children(ThingCategoryDef category)
    {
        EnsureCaches();
        if (OrderedChildren.TryGetValue(category, out List<Def>? children))
        {
            return children;
        }

        children = new List<Def>();
        foreach (ThingCategoryDef child in category.childCategories)
        {
            if (!child.resourceReadoutRoot && !Moved.ContainsKey(child))
            {
                children.Add(child);
            }
        }

        foreach (ThingDef thing in category.childThingDefs)
        {
            if (!Moved.ContainsKey(thing))
            {
                children.Add(thing);
            }
        }

        if (MovedInto.TryGetValue(category, out List<Def>? added))
        {
            children.AddRange(added);
        }

        Sort(children, CategorizedRanks);
        OrderedChildren[category] = children;
        return children;
    }

    public static List<Def> Simple(Dictionary<ThingDef, int> counted)
    {
        EnsureCaches();
        if (!ReferenceEquals(orderedSimpleSource, counted) || orderedSimpleSourceCount != counted.Count)
        {
            orderedSimpleSource = counted;
            orderedSimpleSourceCount = counted.Count;
            OrderedSimple.Clear();
            foreach (ThingDef def in counted.Keys)
            {
                OrderedSimple.Add(def);
            }

            Sort(OrderedSimple, SimpleRanks);
        }

        return OrderedSimple;
    }

    private static void Sort<T>(List<T> items, Dictionary<string, int> ranks)
        where T : Def
    {
        if (ranks.Count == 0)
        {
            return;
        }

        List<(T def, int rank, int index)> keyed = new List<(T, int, int)>(items.Count);
        for (int i = 0; i < items.Count; i++)
        {
            int rank = ranks.TryGetValue(KeyFor(items[i]), out int r) ? r : int.MaxValue;
            keyed.Add((items[i], rank, i));
        }

        keyed.Sort((a, b) => a.rank != b.rank ? a.rank.CompareTo(b.rank) : a.index.CompareTo(b.index));
        for (int i = 0; i < keyed.Count; i++)
        {
            items[i] = keyed[i].def;
        }
    }

    private static void EnsureCaches()
    {
        if (cacheVersion == version)
        {
            return;
        }

        cacheVersion = version;
        FillRanks(SimpleRanks, Settings.resourceOrderSimple);
        FillRanks(CategorizedRanks, Settings.resourceOrderCategorized);
        OrderedChildren.Clear();
        OrderedTopLevel.Clear();
        orderedSimpleSource = null;
        HasResourcesCache.Clear();
        CategoryTotals.Clear();
        LoadMoves();

        HiddenDefs.Clear();
        foreach (string key in Settings.resourceHidden)
        {
            if (Resolve(key) is Def hidden)
            {
                HiddenDefs.Add(hidden);
            }
        }

        CountAllDefs.Clear();
        foreach (string key in Settings.resourceCountAll)
        {
            Def? def = Resolve(key);
            if (def is ThingDef thing && thing.CountAsResource)
            {
                CountAllDefs.Add(thing);
            }
            else if (def is ThingCategoryDef category)
            {
                AddDescendants(category, 0);
            }
        }
    }

    private static void FillRanks(Dictionary<string, int> ranks, List<string> saved)
    {
        ranks.Clear();
        for (int i = 0; i < saved.Count; i++)
        {
            ranks[saved[i]] = i;
        }
    }

    private static void AddDescendants(ThingCategoryDef category, int depth)
    {
        if (depth > MaxDepth)
        {
            return;
        }

        foreach (Def child in Children(category))
        {
            if (child is ThingCategoryDef inner)
            {
                AddDescendants(inner, depth + 1);
            }
            else if (child is ThingDef thing && thing.CountAsResource)
            {
                CountAllDefs.Add(thing);
            }
        }
    }

    private static Def? Resolve(string key)
    {
        if (key.StartsWith(ThingPrefix))
        {
            return DefDatabase<ThingDef>.GetNamedSilentFail(key.Substring(ThingPrefix.Length));
        }

        if (key.StartsWith(CategoryPrefix))
        {
            return DefDatabase<ThingCategoryDef>.GetNamedSilentFail(key.Substring(CategoryPrefix.Length));
        }

        return null;
    }

    private const int MaxDepth = 64;

    private static void LoadMoves()
    {
        Moved.Clear();
        MovedInto.Clear();
        MovedToTop.Clear();
        foreach (KeyValuePair<string, string> entry in Settings.resourceParents)
        {
            Def? def = Resolve(entry.Key);
            if (def == null)
            {
                continue;
            }

            if (entry.Value == TopLevelKey)
            {
                Moved[def] = null;
            }
            else if (Resolve(entry.Value) is ThingCategoryDef parent)
            {
                Moved[def] = parent;
            }
        }

        // A saved move that would put a category inside itself is ignored.
        List<Def> looping = new List<Def>();
        foreach (Def def in Moved.Keys)
        {
            if (def is ThingCategoryDef category && IsWithin(ParentOf(category), category))
            {
                looping.Add(def);
            }
        }

        foreach (Def def in looping)
        {
            Moved.Remove(def);
        }

        foreach (KeyValuePair<Def, ThingCategoryDef?> entry in Moved)
        {
            if (entry.Value == null)
            {
                MovedToTop.Add(entry.Key);
                continue;
            }

            if (!MovedInto.TryGetValue(entry.Value, out List<Def>? list))
            {
                list = new List<Def>();
                MovedInto[entry.Value] = list;
            }

            list.Add(entry.Key);
        }
    }

    // A row's saved parent if moved, else its first vanilla category; null is the top level.
    private static ThingCategoryDef? ParentOf(Def def)
    {
        if (Moved.TryGetValue(def, out ThingCategoryDef? moved))
        {
            return moved;
        }

        if (def is ThingCategoryDef category)
        {
            return category.resourceReadoutRoot ? null : category.parent;
        }

        List<ThingCategoryDef>? categories = (def as ThingDef)?.thingCategories;
        return categories != null && categories.Count > 0 ? categories[0] : null;
    }

    // True when start is the category or somewhere inside it.
    private static bool IsWithin(ThingCategoryDef? start, ThingCategoryDef category)
    {
        ThingCategoryDef? current = start;
        for (int depth = 0; current != null && depth < MaxDepth; depth++)
        {
            if (current == category)
            {
                return true;
            }

            current = ParentOf(current);
        }

        return false;
    }

    private static bool IsVanillaParent(Def def, ThingCategoryDef? parent)
    {
        if (def is ThingCategoryDef category)
        {
            return parent == (category.resourceReadoutRoot ? null : category.parent);
        }

        // Any move pins a thing listed under several categories to one place.
        List<ThingCategoryDef>? categories = (def as ThingDef)?.thingCategories;
        return parent != null && categories != null && categories.Count == 1 && categories[0] == parent;
    }

    private static void SetParent(Def def, ThingCategoryDef? parent)
    {
        string key = KeyFor(def);
        if (IsVanillaParent(def, parent))
        {
            Settings.resourceParents.Remove(key);
        }
        else
        {
            Settings.resourceParents[key] = parent == null ? TopLevelKey : KeyFor(parent);
        }
    }

    private static bool restoringOpen;

    // Reopens the categories left open last time, since vanilla starts every category closed.
    public static void RestoreOpenCategories()
    {
        if (HandedOver)
        {
            return;
        }

        restoringOpen = true;
        try
        {
            foreach (string defName in Settings.resourceOpenCategories)
            {
                DefDatabase<ThingCategoryDef>.GetNamedSilentFail(defName)?.treeNode?.SetOpen(CategorizedOpenMask, true);
            }
        }
        finally
        {
            restoringOpen = false;
        }
    }

    public static void OnCategoryToggled(TreeNode_ThingCategory node, bool open)
    {
        string? defName = node.catDef?.defName;
        if (restoringOpen || defName == null)
        {
            return;
        }

        List<string> saved = Settings.resourceOpenCategories;
        bool changed = open ? !saved.Contains(defName) : saved.Remove(defName);
        if (!changed)
        {
            return;
        }

        if (open)
        {
            saved.Add(defName);
        }

        UiPlusMod.Instance?.WriteSettings();
    }
}
