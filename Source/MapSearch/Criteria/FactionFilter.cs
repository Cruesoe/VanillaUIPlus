using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

/// <summary>A specific faction missing from the current game counts as any.</summary>
public static class FactionFilter
{
    // Specific factions found in the current game; cleared on game unload or when the faction list changes.
    private static readonly Dictionary<(int Id, string? Name), Faction?> Resolved = new Dictionary<(int, string?), Faction?>();
    private static FactionManager? cachedManager;
    private static int cachedFactionCount = -1;

    public static bool Matches(Faction? faction, FactionMatch match, int factionId, string? factionName)
    {
        if (faction == null)
        {
            return false;
        }

        Faction player = Faction.OfPlayer;
        return match switch
        {
            FactionMatch.NotPlayer => !faction.IsPlayer,
            FactionMatch.NotHostile => !faction.HostileTo(player),
            FactionMatch.Hostile => faction.HostileTo(player),
            FactionMatch.NotPermanentEnemy => !faction.def.PermanentlyHostileTo(player.def),
            FactionMatch.PermanentEnemy => faction.def.PermanentlyHostileTo(player.def),
            FactionMatch.Specific => Specific(factionId, factionName) is not { } specific || faction == specific,
            _ => true
        };
    }

    public static string Label(FactionMatch match, int factionId, string? factionName)
    {
        return match switch
        {
            FactionMatch.NotPlayer => TextCache.Key("VUIP.WorldQueryFactionNotPlayer"),
            FactionMatch.NotHostile => TextCache.Key("VUIP.WorldQueryFactionNotHostile"),
            FactionMatch.Hostile => TextCache.Key("VUIP.WorldQueryFactionHostile"),
            FactionMatch.NotPermanentEnemy => TextCache.Key("VUIP.WorldQueryFactionNotPermanentEnemy"),
            FactionMatch.PermanentEnemy => TextCache.Key("VUIP.WorldQueryFactionPermanentEnemy"),
            FactionMatch.Specific when Specific(factionId, factionName) is { } faction => faction.Name,
            _ => TextCache.Key("VUIP.WorldQueryFactionAny")
        };
    }

    public static void Draw(Rect rect, FactionMatch match, int factionId, string? factionName, Action<FactionMatch, int, string?> set)
    {
        Rect button = new Rect(rect.x, rect.y + 2f, rect.width, rect.height - 4f);
        if (!Widgets.ButtonText(button, TextCache.Truncate(Label(match, factionId, factionName), button.width - 12f)))
        {
            return;
        }

        List<FloatMenuOption> options = new List<FloatMenuOption>();
        foreach (FactionMatch kind in Enum.GetValues(typeof(FactionMatch)))
        {
            if (kind != FactionMatch.Specific)
            {
                FactionMatch chosen = kind;
                options.Add(new FloatMenuOption(Label(kind, -1, null), () => set(chosen, -1, null)));
            }
        }

        if (Find.FactionManager != null)
        {
            foreach (Faction faction in Find.FactionManager.AllFactionsVisibleInViewOrder)
            {
                int id = faction.loadID;
                string name = faction.Name;
                options.Add(new FloatMenuOption(faction.Name, () => set(FactionMatch.Specific, id, name), faction.def.FactionIcon, faction.Color));
            }
        }

        Find.WindowStack.Add(new FloatMenu(options));
    }

    // Load IDs repeat between games, so the saved name must match too; searches saved without one match by ID alone.
    private static Faction? Specific(int factionId, string? factionName)
    {
        FactionManager? manager = Find.FactionManager;
        if (factionId < 0 || manager == null)
        {
            return null;
        }

        List<Faction> all = manager.AllFactionsListForReading;
        if (manager != cachedManager || all.Count != cachedFactionCount)
        {
            Forget();
            cachedManager = manager;
            cachedFactionCount = all.Count;
        }

        (int, string?) key = (factionId, factionName);
        if (Resolved.TryGetValue(key, out Faction? cached))
        {
            return cached;
        }

        Faction? found = null;
        foreach (Faction faction in all)
        {
            if (faction.loadID == factionId && (factionName == null || faction.Name == factionName))
            {
                found = faction;
                break;
            }
        }

        Resolved[key] = found;
        return found;
    }

    public static void Forget()
    {
        Resolved.Clear();
        cachedManager = null;
        cachedFactionCount = -1;
    }
}
