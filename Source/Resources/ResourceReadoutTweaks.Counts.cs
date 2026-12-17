using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

public static partial class ResourceReadoutTweaks
{
    // Category totals for one counter, cleared whenever counts or settings change; weak so a removed map is not kept alive.
    private static readonly Dictionary<ThingCategoryDef, int> CategoryTotals = new Dictionary<ThingCategoryDef, int>();
    private static readonly System.WeakReference<ResourceCounter?> TotalsCounter = new System.WeakReference<ResourceCounter?>(null);

    // Map-wide totals for count-all things, refreshed after vanilla's counter updates.
    private static readonly Dictionary<ThingDef, int> MapCounts = new Dictionary<ThingDef, int>();
    private static readonly System.WeakReference<Map?> CountedMap = new System.WeakReference<Map?>(null);
    private static bool mapCountsDirty = true;

    private static readonly AccessTools.FieldRef<ResourceCounter, Map>? CounterMap =
        ReflectionGuard.FieldRef<ResourceCounter, Map>(nameof(ResourceCounter), "map",
            AccessTools.Field(typeof(ResourceCounter), "map"));

    public static int Count(ResourceCounter counter, ThingDef def)
    {
        EnsureCaches();
        if (CountAllDefs.Count == 0 || !CountAllDefs.Contains(def) || CounterMap == null)
        {
            return counter.GetCount(def);
        }

        Map map = CounterMap(counter);
        if (map == null)
        {
            return counter.GetCount(def);
        }

        EnsureMapCounts(map);
        return MapCounts.TryGetValue(def, out int count) ? count : 0;
    }

    public static int CountIn(ResourceCounter counter, ThingCategoryDef category)
    {
        EnsureCaches();
        bool skipHidden = !Settings.countHiddenInTotals && HiddenDefs.Count > 0;
        if (CountAllDefs.Count == 0 && Moved.Count == 0 && !skipHidden)
        {
            return counter.GetCountIn(category);
        }

        if (!TotalsCounter.TryGetTarget(out ResourceCounter? totalsCounter) || !ReferenceEquals(totalsCounter, counter))
        {
            TotalsCounter.SetTarget(counter);
            CategoryTotals.Clear();
        }

        if (CategoryTotals.TryGetValue(category, out int cached))
        {
            return cached;
        }

        // Vanilla's GetCountIn walk, over the category as the readout shows it.
        int total = 0;
        foreach (Def child in Children(category))
        {
            if (skipHidden && HiddenDefs.Contains(child))
            {
                continue;
            }

            total += child is ThingCategoryDef inner ? CountIn(counter, inner) : Count(counter, (ThingDef)child);
        }

        CategoryTotals[category] = total;
        return total;
    }

    public static bool IsCountedAll(ThingDef def)
    {
        EnsureCaches();
        return CountAllDefs.Contains(def);
    }

    // True for a category ticked itself; its things answer through IsCountedAll.
    private static bool IsMarkedCountAll(Def def)
    {
        return def is ThingDef thing ? IsCountedAll(thing) : Settings.resourceCountAll.Contains(KeyFor(def));
    }

    private static void EnsureMapCounts(Map map)
    {
        if (!mapCountsDirty && CountedMap.TryGetTarget(out Map? counted) && counted == map)
        {
            return;
        }

        mapCountsDirty = false;
        CountedMap.SetTarget(map);
        MapCounts.Clear();
        foreach (ThingDef def in CountAllDefs)
        {
            int total = 0;
            List<Thing> things = map.listerThings.ThingsOfDef(def);
            for (int i = 0; i < things.Count; i++)
            {
                Thing thing = things[i];
                // Installed furniture shares its def with the minified item but is not stock.
                if (thing.def.category != ThingCategory.Building && ShouldCount(thing, thing, map))
                {
                    total += thing.stackCount;
                }
            }

            MapCounts[def] = total;
        }

        List<Thing> minified = map.listerThings.ThingsInGroup(ThingRequestGroup.MinifiedThing);
        for (int i = 0; i < minified.Count; i++)
        {
            Thing inner = minified[i].GetInnerIfMinified();
            if (inner != minified[i] && CountAllDefs.Contains(inner.def) && ShouldCount(minified[i], inner, map))
            {
                MapCounts[inner.def] += inner.stackCount;
            }
        }

        // Things held inside storage buildings, which the listers above miss.
        List<SlotGroup> groups = map.haulDestinationManager.AllGroupsListForReading;
        for (int i = 0; i < groups.Count; i++)
        {
            foreach (Thing held in groups[i].HeldThings)
            {
                if (held.Spawned)
                {
                    continue;
                }

                Thing inner = held.GetInnerIfMinified();
                if (CountAllDefs.Contains(inner.def) && !inner.IsNotFresh())
                {
                    MapCounts[inner.def] += inner.stackCount;
                }
            }
        }
    }

    // Matches vanilla's rule for stockpiles: no rotten food and nothing under fog.
    private static bool ShouldCount(Thing outer, Thing inner, Map map)
    {
        return !inner.IsNotFresh() && !outer.Position.Fogged(map);
    }

    // Lying on the map outside storage, as the base game counts stock: nothing rotten, fogged or installed.
    public static int OutsideStorage(Map map, ThingDef def)
    {
        int total = 0;
        List<Thing> things = map.listerThings.ThingsOfDef(def);
        for (int i = 0; i < things.Count; i++)
        {
            Thing thing = things[i];
            if (thing.def.category != ThingCategory.Building && !thing.IsInAnyStorage() && ShouldCount(thing, thing, map))
            {
                total += thing.stackCount;
            }
        }

        return total;
    }
}
