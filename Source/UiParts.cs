using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

public enum UiPart
{
    Hud,
    Alerts,
    Letters,
    PawnPane,
    GrowingZonePane,
    ObjectPane,
    GearTab,
    AnimalGroups,
    MainBar,
    ResourceReadout,
    SearchDialogs
}

/// <summary>A part that throws while drawing is turned off for the session and the base game draws it instead; the settings page can turn it back on.</summary>
public static class UiParts
{
    private static readonly string[] LabelKeys =
    {
        "VUIP.PartHud",
        "VUIP.PartAlerts",
        "VUIP.PartLetters",
        "VUIP.PartPawnPane",
        "VUIP.PartGrowingZonePane",
        "VUIP.PartObjectPane",
        "VUIP.PartGearTab",
        "VUIP.PartAnimalGroups",
        "VUIP.PartMainBar",
        "VUIP.PartResourceReadout",
        "VUIP.PartSearchDialogs"
    };

    private static readonly string?[] Failures = new string?[LabelKeys.Length];
    private static readonly List<Action> Pending = new List<Action>();
    private static int depth;

    public static int Count => LabelKeys.Length;

    public static bool Off(UiPart part) => Failures[(int)part] != null;

    public static string? Failure(UiPart part) => Failures[(int)part];

    public static string Label(UiPart part) => TextCache.Key(LabelKeys[(int)part]);

    public static void Restore(UiPart part) => Failures[(int)part] = null;

    // Pairs with Exit in a finally block around a part's drawing.
    public static void Enter() => depth++;

    public static void Exit()
    {
        if (--depth > 0)
        {
            return;
        }

        depth = 0;
        for (int i = 0; i < Pending.Count; i++)
        {
            try
            {
                Pending[i]();
            }
            catch (Exception exception)
            {
                Log.Error($"[Vanilla UI+] A deferred action failed: {exception}");
            }
        }

        Pending.Clear();
    }

    /// <summary>Runs the action once the outermost part has finished drawing, so lists being drawn aren't changed mid-draw.</summary>
    public static void Later(Action action)
    {
        if (depth > 0)
        {
            Pending.Add(action);
        }
        else
        {
            action();
        }
    }

    public static void Fail(UiPart part, Exception exception)
    {
        Text.Font = GameFont.Small;
        Text.Anchor = TextAnchor.UpperLeft;
        Text.WordWrap = true;
        GUI.color = Color.white;
        if (Failures[(int)part] != null)
        {
            return;
        }

        Failures[(int)part] = exception.Message;
        Log.Error($"[Vanilla UI+] {Label(part)} hit an error and is switched back to the base game's version for this session. It can be turned back on in the mod settings.\n{exception}");
    }
}
