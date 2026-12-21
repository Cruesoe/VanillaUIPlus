using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

/// <summary>
/// Lets other mods add to the Gear tab's paper doll. Register once, from a mod constructor; the signatures use only base game
/// and Unity types, so a mod can find this class by name and register without referencing Vanilla UI+.
/// A callback that throws is dropped for the session.
/// </summary>
public static class GearDollHooks
{
    public const float PortraitButtonSize = 26f;

    private static readonly List<Action<Pawn, Rect>> PortraitButtons = new List<Action<Pawn, Rect>>();
    private static readonly List<Func<Pawn, Thing, IEnumerable<FloatMenuOption>>> ItemMenuOptions = new List<Func<Pawn, Thing, IEnumerable<FloatMenuOption>>>();
    private static readonly List<Func<Pawn, Thing, Texture2D?>> ItemBadges = new List<Func<Pawn, Thing, Texture2D?>>();

    /// <summary>Draws a button in its own square along the portrait's top edge, from the right, every GUI event the doll draws.</summary>
    public static void AddPortraitButton(Action<Pawn, Rect> draw) => PortraitButtons.Add(draw);

    /// <summary>Extra options at the end of the menu a worn or carried item opens.</summary>
    public static void AddItemMenuOptions(Func<Pawn, Thing, IEnumerable<FloatMenuOption>> options) => ItemMenuOptions.Add(options);

    /// <summary>A badge drawn on an item in the doll or inventory, or null for none; called every frame, so it must not allocate.</summary>
    public static void AddItemBadge(Func<Pawn, Thing, Texture2D?> badge) => ItemBadges.Add(badge);

    internal static void DrawPortraitButtons(Pawn pawn, Rect portrait)
    {
        float x = portrait.xMax - 2f;
        for (int i = PortraitButtons.Count - 1; i >= 0; i--)
        {
            x -= PortraitButtonSize;
            Rect button = new Rect(x, portrait.y + 2f, PortraitButtonSize, PortraitButtonSize);
            try
            {
                PortraitButtons[i](pawn, button);
            }
            catch (Exception exception)
            {
                Drop(PortraitButtons, i, "portrait button", exception);
            }

            x -= 2f;
        }
    }

    internal static void AddItemMenuOptions(Pawn pawn, Thing thing, List<FloatMenuOption> options)
    {
        for (int i = ItemMenuOptions.Count - 1; i >= 0; i--)
        {
            try
            {
                options.AddRange(ItemMenuOptions[i](pawn, thing));
            }
            catch (Exception exception)
            {
                Drop(ItemMenuOptions, i, "item menu option", exception);
            }
        }
    }

    internal static Texture2D? Badge(Pawn pawn, Thing thing, int index)
    {
        try
        {
            return ItemBadges[index](pawn, thing);
        }
        catch (Exception exception)
        {
            Drop(ItemBadges, index, "item badge", exception);
            return null;
        }
    }

    internal static int BadgeCount => ItemBadges.Count;

    private static void Drop<T>(List<T> list, int index, string kind, Exception exception)
    {
        Log.Error($"[Vanilla UI+] Another mod's Gear tab {kind} failed and is turned off: {exception}");
        list.RemoveAt(index);
    }
}
