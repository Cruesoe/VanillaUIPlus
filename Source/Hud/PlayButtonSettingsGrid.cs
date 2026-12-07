using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace VanillaUIPlus;

/// <summary>One grid per view: whether each button shows in the bar and, for toggles, its state in new games.</summary>
public static class PlayButtonSettingsGrid
{
    private const int Cols = 6;
    private const float Size = 32f;
    private const float Gap = 6f;
    private const float ButtonHeight = 26f;

    public static void Draw(Listing_Standard list)
    {
        Text.Font = GameFont.Small;
        GUI.color = UiStyle.Muted;
        list.Label(TextCache.Key("VUIP.PlayButtonsTip"));
        GUI.color = Color.white;
        list.Gap(8f);

        float gridHeight = Mathf.Max(GridHeight(PlayButtonFilter.MapButtons), GridHeight(PlayButtonFilter.WorldButtons));
        Rect row = list.GetRect(Text.LineHeight + 6f + gridHeight + 10f + ButtonHeight * 2f + 4f);
        DrawColumn(row.LeftHalf().ContractedBy(4f, 0f), "VUIP.PlayButtonsMap", PlayButtonFilter.MapButtons);
        DrawColumn(row.RightHalf().ContractedBy(4f, 0f), "VUIP.PlayButtonsWorld", PlayButtonFilter.WorldButtons);
        list.Gap(6f);
    }

    private static void DrawColumn(Rect rect, string titleKey, List<PlayButtonEntry> buttons)
    {
        Text.Anchor = TextAnchor.MiddleCenter;
        Widgets.Label(new Rect(rect.x, rect.y, rect.width, Text.LineHeight), TextCache.Key(titleKey));
        Text.Anchor = TextAnchor.UpperLeft;
        float y = rect.y + Text.LineHeight + 6f;
        DrawGrid(new Rect(rect.x, y, rect.width, GridHeight(buttons)), buttons);

        y = rect.yMax - ButtonHeight * 2f - 4f;
        float half = (rect.width - 4f) / 2f;
        if (Widgets.ButtonText(new Rect(rect.x, y, half, ButtonHeight), TextCache.Key("VUIP.PlayButtonsShowAll")))
        {
            SetAllShown(buttons, true);
        }

        if (Widgets.ButtonText(new Rect(rect.x + half + 4f, y, half, ButtonHeight), TextCache.Key("VUIP.PlayButtonsHideAll")))
        {
            SetAllShown(buttons, false);
        }

        y += ButtonHeight + 4f;
        Rect current = new Rect(rect.x, y, half, ButtonHeight);
        if (Current.ProgramState == ProgramState.Playing && PlayButtonDefaults.AnyCurrent(buttons))
        {
            TooltipHandler.TipRegion(current, TextCache.Key("VUIP.PlayButtonDefaultsUseCurrentTip"));
            if (Widgets.ButtonText(current, TextCache.Key("VUIP.PlayButtonDefaultsUseCurrent")))
            {
                PlayButtonDefaults.UseCurrent(buttons);
                Changed();
            }
        }
        else
        {
            GUI.color = UiStyle.Faded;
            Widgets.ButtonText(current, TextCache.Key("VUIP.PlayButtonDefaultsUseCurrent"), active: false);
            GUI.color = Color.white;
            TooltipHandler.TipRegion(current, TextCache.Key("VUIP.PlayButtonDefaultsNoGame"));
        }

        Rect clear = new Rect(current.xMax + 4f, y, half, ButtonHeight);
        TooltipHandler.TipRegion(clear, TextCache.Key("VUIP.PlayButtonDefaultsClearTip"));
        if (Widgets.ButtonText(clear, TextCache.Key("VUIP.PlayButtonDefaultsClear")))
        {
            for (int i = 0; i < buttons.Count; i++)
            {
                UiPlusMod.Settings.playButtonDefaults.Remove(buttons[i].Id);
            }

            Changed();
        }
    }

    private static void DrawGrid(Rect grid, List<PlayButtonEntry> buttons)
    {
        float gridWidth = Cols * Size + (Cols - 1) * Gap;
        float x0 = grid.x + Mathf.Max(0f, (grid.width - gridWidth) / 2f);
        Dictionary<string, bool> defaults = UiPlusMod.Settings.playButtonDefaults;
        for (int i = 0; i < buttons.Count; i++)
        {
            PlayButtonEntry entry = buttons[i];
            Rect cell = new Rect(x0 + i % Cols * (Size + Gap), grid.y + i / Cols * (Size + Gap), Size, Size);
            bool shown = UiPlusMod.Settings.IsPlayButtonShown(entry.Id);
            bool set = defaults.TryGetValue(entry.Id, out bool on) && !PlayButtonDefaults.TakenOver(entry.Id);
            if (!shown)
            {
                Widgets.DrawBoxSolid(cell, UiStyle.BarTrack);
                GUI.color = UiStyle.Faded;
            }

            if (entry.Texture != null)
            {
                IconFit.Draw(cell.ContractedBy(3f), entry.Texture);
            }

            GUI.color = Color.white;
            if (!shown)
            {
                Widgets.DrawBox(cell);
            }

            if (entry.IsToggle && set)
            {
                GUI.DrawTexture(new Rect(cell.xMax - 13f, cell.yMax - 13f, 14f, 14f), on ? Widgets.CheckboxOnTex : Widgets.CheckboxOffTex);
            }

            Widgets.DrawHighlightIfMouseover(cell);
            if (Mouse.IsOver(cell))
            {
                TooltipHandler.TipRegion(cell, Tip(entry, shown, set, on));
            }

            if (Widgets.ButtonInvisible(cell, doMouseoverSound: false))
            {
                if (Event.current.button == 1)
                {
                    OpenMenu(entry, shown, set, on);
                }
                else
                {
                    Cycle(entry, shown, set, on);
                }
            }
        }
    }

    // Toggles cycle shown and on, shown and off, hidden and off, hidden and on; other buttons only show or hide.
    private static void Cycle(PlayButtonEntry entry, bool shown, bool set, bool on)
    {
        if (!entry.IsToggle || PlayButtonDefaults.TakenOver(entry.Id))
        {
            SetShown(entry, !shown);
            return;
        }

        Dictionary<string, bool> defaults = UiPlusMod.Settings.playButtonDefaults;
        if (!set)
        {
            defaults[entry.Id] = true;
            SetShown(entry, true);
        }
        else if (shown && on)
        {
            defaults[entry.Id] = false;
            Changed();
        }
        else if (shown)
        {
            SetShown(entry, false);
        }
        else if (!on)
        {
            defaults[entry.Id] = true;
            Changed();
        }
        else
        {
            SetShown(entry, true);
        }
    }

    private static void OpenMenu(PlayButtonEntry entry, bool shown, bool set, bool on)
    {
        List<FloatMenuOption> options = new List<FloatMenuOption>
        {
            new FloatMenuOption(Mark(TextCache.Key("VUIP.PlayButtonShow"), shown), () => SetShown(entry, true)),
            new FloatMenuOption(Mark(TextCache.Key("VUIP.PlayButtonHide"), !shown), () => SetShown(entry, false))
        };
        if (entry.IsToggle && PlayButtonDefaults.TakenOver(entry.Id))
        {
            string reason = " (" + StepAside.Reason(SteppedAsideFeature.NewGameDefaults) + ")";
            options.Add(new FloatMenuOption(TextCache.Key("VUIP.PlayButtonDefaultOn") + reason, null));
            options.Add(new FloatMenuOption(TextCache.Key("VUIP.PlayButtonDefaultOff") + reason, null));
        }
        else if (entry.IsToggle)
        {
            options.Add(new FloatMenuOption(Mark(TextCache.Key("VUIP.PlayButtonDefaultOn"), set && on), () => SetDefault(entry, true)));
            options.Add(new FloatMenuOption(Mark(TextCache.Key("VUIP.PlayButtonDefaultOff"), set && !on), () => SetDefault(entry, false)));
            options.Add(new FloatMenuOption(Mark(TextCache.Key("VUIP.PlayButtonDefaultNone"), !set), () => SetDefault(entry, null)));
        }

        Find.WindowStack.Add(new FloatMenu(options));
    }

    private static string Mark(string label, bool current)
    {
        return current ? "VUIP.PlayButtonCurrent".Translate(label).ToString() : label;
    }

    private static void SetShown(PlayButtonEntry entry, bool shown)
    {
        UiPlusMod.Settings.SetPlayButtonShown(entry.Id, shown);
        SoundDefOf.Tick_Tiny.PlayOneShotOnCamera();
    }

    private static void SetDefault(PlayButtonEntry entry, bool? on)
    {
        if (on is bool value)
        {
            UiPlusMod.Settings.playButtonDefaults[entry.Id] = value;
        }
        else
        {
            UiPlusMod.Settings.playButtonDefaults.Remove(entry.Id);
        }

        Changed();
    }

    private static void SetAllShown(List<PlayButtonEntry> buttons, bool shown)
    {
        for (int i = 0; i < buttons.Count; i++)
        {
            UiPlusMod.Settings.showPlayButtons[buttons[i].Id] = shown;
        }

        PlayButtonFilter.NotifyChanged();
        Changed();
    }

    private static void Changed()
    {
        UiPlusMod.Instance.WriteSettings();
        SoundDefOf.Tick_Tiny.PlayOneShotOnCamera();
    }

    // Built when the button's state changes, not every frame it is hovered.
    private static string Tip(PlayButtonEntry entry, bool shown, bool set, bool on)
    {
        int state = (shown ? 4 : 0) + (set ? on ? 1 : 2 : 0);
        if (state == entry.TipState && entry.TipText != null)
        {
            return entry.TipText;
        }

        string text = TextCache.Key(shown ? "VUIP.PlayButtonShown" : "VUIP.PlayButtonHidden");
        if (entry.IsToggle && PlayButtonDefaults.TakenOver(entry.Id))
        {
            text += "\n" + StepAside.Reason(SteppedAsideFeature.NewGameDefaults);
        }
        else if (entry.IsToggle)
        {
            text += "\n" + TextCache.Key(set ? on ? "VUIP.PlayButtonDefaultOn" : "VUIP.PlayButtonDefaultOff" : "VUIP.PlayButtonDefaultNone");
        }

        text += "\n\n" + TextCache.Key("VUIP.PlayButtonCellHint");
        if (!entry.Tooltip.NullOrEmpty())
        {
            text = entry.Tooltip + "\n\n" + text;
        }

        entry.TipState = state;
        entry.TipText = text;
        return text;
    }

    private static float GridHeight(List<PlayButtonEntry> buttons)
    {
        int rows = Mathf.Max(1, Mathf.CeilToInt(buttons.Count / (float)Cols));
        return rows * Size + (rows - 1) * Gap;
    }
}
