using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

/// <summary>Dims build material menu lines for materials with too little in stock for one build; they stay clickable.</summary>
public static class MaterialShortfall
{
    private const float Brightness = 0.5f;

    // The game tags each material line "SelectStuff-<building defName>-<material defName>"; Material Sub-Menu's submenus copy it.
    private const string TagPrefix = "SelectStuff-";

    private static readonly AccessTools.FieldRef<FloatMenuOption, ThingDef?>? ShownItem =
        ReflectionGuard.FieldRef<FloatMenuOption, ThingDef?>(nameof(FloatMenuOption), "shownItem", AccessTools.Field(typeof(FloatMenuOption), "shownItem"));

    // Worked out on an option's first draw and kept as long as the option exists.
    private static readonly ConditionalWeakTable<FloatMenuOption, object> Verdicts = new ConditionalWeakTable<FloatMenuOption, object>();
    private static readonly object Short = new object();
    private static readonly object Enough = new object();

    /// <summary>Dims GUI.color for a short material's line and returns the color to restore, or null for any other line.</summary>
    public static Color? BeginDraw(FloatMenuOption option)
    {
        string? tag = option.tutorTag;
        if (tag == null || !tag.StartsWith(TagPrefix, StringComparison.Ordinal) || !UiPlusMod.Settings.dimShortMaterials)
        {
            return null;
        }

        if (!Verdicts.TryGetValue(option, out object? verdict))
        {
            verdict = IsShort(option, tag) ? Short : Enough;
            Verdicts.Add(option, verdict);
        }

        if (verdict != Short)
        {
            return null;
        }

        Color color = GUI.color;
        GUI.color = Dimmed(color);
        return color;
    }

    private static bool IsShort(FloatMenuOption option, string tag)
    {
        ThingDef? stuff = ShownItem?.Invoke(option);
        Map? map = Find.CurrentMap;
        if (stuff == null || map == null || !stuff.IsStuff)
        {
            return false;
        }

        int nameEnd = tag.Length - stuff.defName.Length - 1;
        if (nameEnd <= TagPrefix.Length || tag[nameEnd] != '-' || !tag.EndsWith(stuff.defName, StringComparison.Ordinal))
        {
            return false;
        }

        ThingDef? building = DefDatabase<ThingDef>.GetNamedSilentFail(tag.Substring(TagPrefix.Length, nameEnd - TagPrefix.Length));
        if (building == null || !building.MadeFromStuff || !stuff.stuffProps.CanMake(building)
            || map.resourceCounter.GetCount(stuff) >= Needed(building, stuff))
        {
            return false;
        }

        option.forceThingColor = Dimmed(option.forceThingColor ?? stuff.uiIconColor);
        return true;
    }

    private static int Needed(ThingDef building, ThingDef stuff)
    {
        List<ThingDefCountClass> costs = building.CostListAdjusted(stuff, errorOnNullStuff: false);
        for (int i = 0; i < costs.Count; i++)
        {
            if (costs[i].thingDef == stuff)
            {
                return costs[i].count;
            }
        }

        return 0;
    }

    private static Color Dimmed(Color color)
    {
        return new Color(color.r * Brightness, color.g * Brightness, color.b * Brightness, color.a);
    }
}
