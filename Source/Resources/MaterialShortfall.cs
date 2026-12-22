using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

/// <summary>Dims the build material menu's lines for materials with too little in stock for one build; they stay clickable.</summary>
public static class MaterialShortfall
{
    private const float Brightness = 0.5f;

    private static readonly AccessTools.FieldRef<FloatMenu, List<FloatMenuOption>>? MenuOptions =
        ReflectionGuard.FieldRef<FloatMenu, List<FloatMenuOption>>(nameof(FloatMenu), "options", AccessTools.Field(typeof(FloatMenu), "options"));

    private static readonly AccessTools.FieldRef<FloatMenuOption, ThingDef?>? ShownItem =
        ReflectionGuard.FieldRef<FloatMenuOption, ThingDef?>(nameof(FloatMenuOption), "shownItem", AccessTools.Field(typeof(FloatMenuOption), "shownItem"));

    // Entries live as long as their option, so they go with the menu that holds it.
    private static readonly ConditionalWeakTable<FloatMenuOption, object> ShortOptions = new ConditionalWeakTable<FloatMenuOption, object>();
    private static readonly object Marker = new object();

    public static void MarkMenu(Designator_Build designator)
    {
        if (!UiPlusMod.Settings.dimShortMaterials || MenuOptions == null || ShownItem == null
            || designator.PlacingDef is not ThingDef { MadeFromStuff: true } building)
        {
            return;
        }

        Map? map = Find.CurrentMap;
        FloatMenu? menu = Find.WindowStack.FloatMenu;
        if (map == null || menu == null)
        {
            return;
        }

        foreach (FloatMenuOption option in MenuOptions(menu))
        {
            ThingDef? stuff = ShownItem(option);
            if (stuff == null || !stuff.IsStuff || !stuff.stuffProps.CanMake(building)
                || map.resourceCounter.GetCount(stuff) >= Needed(building, stuff))
            {
                continue;
            }

            ShortOptions.Remove(option);
            ShortOptions.Add(option, Marker);
            Color icon = option.forceThingColor ?? stuff.uiIconColor;
            option.forceThingColor = Dimmed(icon);
        }
    }

    /// <summary>Dims GUI.color for a marked option and returns the color to restore, or null when the option isn't marked.</summary>
    public static Color? BeginDraw(FloatMenuOption option)
    {
        if (!ShortOptions.TryGetValue(option, out _))
        {
            return null;
        }

        Color color = GUI.color;
        GUI.color = Dimmed(color);
        return color;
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
