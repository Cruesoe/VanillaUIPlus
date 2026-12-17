using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace VanillaUIPlus;

// Marked so the lazily built fade texture's type initializes on the main thread.
[StaticConstructorOnStartup]
public static class LetterDrawer
{
    private const float MinRowHeight = 26f;
    private const float IconPad = 2f;
    private const float LabelGap = 3f;
    private static readonly List<Letter> BundledLetters = new List<Letter>();
    private static readonly List<Letter> VisibleScratch = new List<Letter>();
    // Per DrawLetters pass: labels (only with wrapping on) and row heights, by index in the stack and in VisibleScratch.
    private static readonly List<string?> LabelScratch = new List<string?>();
    private static readonly List<float> HeightScratch = new List<float>();
    private static readonly List<string?> VisibleLabels = new List<string?>();
    private static readonly List<float> VisibleHeights = new List<float>();

    private static readonly AccessTools.FieldRef<LetterStack, float>? LastTopY =
        ReflectionGuard.FieldRef<LetterStack, float>(nameof(LetterStack), "lastTopYInt", AccessTools.Field(typeof(LetterStack), "lastTopYInt"));

    // Both are protected virtual on Letter; the delegates call the override.
    private static readonly Func<Letter, string>? PostProcessedLabelOf =
        ReflectionGuard.Delegate<Func<Letter, string>>(nameof(Letter), "PostProcessedLabel", AccessTools.Method(typeof(Letter), "PostProcessedLabel"));
    private static readonly Func<Letter, string>? MouseoverTextOf =
        ReflectionGuard.Delegate<Func<Letter, string>>(nameof(Letter), "GetMouseoverText", AccessTools.Method(typeof(Letter), "GetMouseoverText"));
    private static Texture2D? fadeTexture;
    private static Rect mouseoverRect;
    private static string mouseoverText = string.Empty;
    private static readonly Action DrawMouseoverContents = delegate
    {
        Text.Font = GameFont.Small;
        Rect inner = mouseoverRect.AtZero().ContractedBy(10f);
        Widgets.BeginGroup(inner);
        Widgets.Label(new Rect(0f, 0f, inner.width, inner.height), mouseoverText);
        Widgets.EndGroup();
    };

    private static Texture2D? fadeRightTexture;

    // Strongest at the icon's side: the left, or the right with right-aligned HUD text.
    private static Texture2D FadeTexture => UiPlusMod.Settings.rightAlignHudText
        ? fadeRightTexture ??= BuildFade(fromRight: true)
        : fadeTexture ??= BuildFade(fromRight: false);

    private static Texture2D BuildFade(bool fromRight)
    {
        Texture2D texture = new Texture2D(128, 1, TextureFormat.ARGB32, mipChain: false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
#if RIMWORLD_1_6
        // 1.7 stubs hideFlags.
        texture.hideFlags = HideFlags.HideAndDontSave;
#endif
        for (int i = 0; i < 128; i++)
        {
            float t = (fromRight ? 127 - i : i) / 127f;
            texture.SetPixel(i, 0, new Color(1f, 1f, 1f, Mathf.Pow(1f - t, 1.75f)));
        }

        texture.Apply(updateMipmaps: false, makeNoLongerReadable: true);
        return texture;
    }

    public static float HudBaseY { get; private set; }

    public static void DrawLetters(LetterStack stack, float baseY)
    {
        HudBaseY = baseY;
        List<Letter> letters = stack.LettersListForReading;
        Text.Font = GameFont.Small;
        float rowHeight = Mathf.Max(Text.LineHeight, MinRowHeight);
        float alertsHeight = Find.Alerts.AlertsHeight;
        float available = baseY - alertsHeight;
        MeasureLetters(letters, rowHeight);
        int hideCount = CountHidden(letters.Count, available, rowHeight);

        bool reverse = UiPlusMod.Settings.reverseNotificationOrder;
        float drawBaseY = reverse ? baseY - alertsHeight : baseY;
        CollectVisible(letters, hideCount, reverse);
        float visibleHeight = VisibleHeight();
        float topY = drawBaseY - visibleHeight - (hideCount > 0 ? rowHeight : 0f);
        if (!DrawVisible(drawBaseY, rowHeight, mouseover: false))
        {
            SetLastTopY(stack, topY);
            ClearScratch();
            return;
        }

        if (hideCount > 0)
        {
            BundledLetters.Clear();
            int bundleLimit = Math.Min(hideCount, letters.Count);
            for (int i = 0; i < bundleLimit; i++)
            {
                BundledLetters.Add(letters[i]);
            }

            stack.BundleLetter.SetLetters(BundledLetters);
            DrawButton(stack.BundleLetter, null, topY, rowHeight, rowHeight);
            BundledLetters.Clear();
        }

        SetLastTopY(stack, topY);

        if (Event.current.type != EventType.Repaint)
        {
            ClearScratch();
            return;
        }

        DrawVisible(drawBaseY, rowHeight, mouseover: true);
        if (hideCount > 0)
        {
            DrawMouseover(stack.BundleLetter, topY, rowHeight);
        }

        ClearScratch();
    }

    private static void ClearScratch()
    {
        LabelScratch.Clear();
        HeightScratch.Clear();
        VisibleScratch.Clear();
        VisibleLabels.Clear();
        VisibleHeights.Clear();
    }

    private static void MeasureLetters(List<Letter> letters, float rowHeight)
    {
        LabelScratch.Clear();
        HeightScratch.Clear();
        bool wrap = UiPlusMod.Settings.wrapLetterText;
        float labelWidth = LabelWidth(rowHeight);
        for (int i = 0; i < letters.Count; i++)
        {
            if (!wrap)
            {
                LabelScratch.Add(null);
                HeightScratch.Add(rowHeight);
                continue;
            }

            string label = PostProcessedLabel(letters[i]);
            LabelScratch.Add(label);
            HeightScratch.Add(Mathf.Max(rowHeight, TextCache.WrappedHeight(label, labelWidth) + IconPad * 2f));
        }
    }

    // How many of the oldest letters go into the bundle row: the newest that fit are shown, up to the slot cap.
    private static int CountHidden(int count, float available, float rowHeight)
    {
        int hidden = CountHiddenForSpace(count, available, rowHeight);
        int maxSlots = UiPlusMod.Settings.maxLetterSlots;
        // The bundle row takes one of the slots
        if (maxSlots > 0 && count > maxSlots)
        {
            hidden = Math.Max(hidden, count - (maxSlots - 1));
        }

        return hidden;
    }

    private static int CountHiddenForSpace(int count, float available, float rowHeight)
    {
        float total = 0f;
        for (int i = 0; i < count; i++)
        {
            total += HeightScratch[i];
        }

        // Vanilla always shows at least one letter, even when there is less than a row free.
        if (total <= Mathf.Max(available, rowHeight))
        {
            return 0;
        }

        float budget = available - rowHeight;
        float used = 0f;
        int shown = 0;
        for (int i = count - 1; i >= 0; i--)
        {
            used += HeightScratch[i];
            if (used > budget)
            {
                break;
            }

            shown++;
        }

        return count - shown;
    }

    private static float VisibleHeight()
    {
        float height = 0f;
        for (int i = 0; i < VisibleHeights.Count; i++)
        {
            height += VisibleHeights[i];
        }

        return height;
    }

    // Uses the one-line icon size, so the label width doesn't depend on the wrapped height.
    private static float LabelWidth(float rowHeight)
    {
        float rightPad = UiPlusMod.Settings.rightAlignHudText ? AlertDrawer.RightAlignPad : AlertDrawer.HorizontalPad;
        return AlertDrawer.BarWidth - AlertDrawer.HorizontalPad - rightPad - IconSize(rowHeight) - LabelGap;
    }

    private static float IconSize(float rowHeight)
    {
        return rowHeight - IconPad * 2f;
    }

    private static void SetLastTopY(LetterStack stack, float value)
    {
        if (LastTopY == null)
        {
            return;
        }

        LastTopY(stack) = value;
    }


    private static void CollectVisible(List<Letter> letters, int hideCount, bool reverse)
    {
        VisibleScratch.Clear();
        VisibleLabels.Clear();
        VisibleHeights.Clear();
        int count = letters.Count;
        if (reverse)
        {
            for (int i = hideCount; i < count; i++)
            {
                AddVisible(letters, i);
            }
        }
        else
        {
            for (int i = count - 1; i >= hideCount; i--)
            {
                AddVisible(letters, i);
            }
        }
    }

    private static void AddVisible(List<Letter> letters, int index)
    {
        VisibleScratch.Add(letters[index]);
        VisibleLabels.Add(LabelScratch[index]);
        VisibleHeights.Add(HeightScratch[index]);
    }

    private static bool DrawVisible(float baseY, float rowHeight, bool mouseover)
    {
        float y = baseY;
        for (int i = 0; i < VisibleScratch.Count; i++)
        {
            Letter letter = VisibleScratch[i];
            float height = VisibleHeights[i];
            y -= height;
            if (mouseover)
            {
                DrawMouseover(letter, y, height);
                continue;
            }

            if (DrawButton(letter, VisibleLabels[i], y, height, rowHeight))
            {
                return false;
            }
        }

        return true;
    }

    // rowHeight is the one-line height; height is this letter's row, taller when it wraps. A null label is worked out here.
    private static bool DrawButton(Letter letter, string? label, float topY, float height, float rowHeight)
    {
        Rect rest = new Rect(UI.screenWidth - AlertDrawer.BarWidth, topY, AlertDrawer.BarWidth, height);
        Rect drawn = rest;
        Color fill = letter.def.color;
        bool still = UiPlusMod.Settings.staticLetters;
        float age = Time.time - letter.arrivalTime;
        if (age < 1f && !still)
        {
            drawn.y -= (1f - age) * 200f;
            fill.a = age;
        }
        else
        {
            fill.a = 1f;
        }

        if (!still && !Mouse.IsOver(rest) && letter.def.bounce && age > 15f && age % 5f < 1f)
        {
            float t = 2f * (age % 1f) - 1f;
            drawn.x -= UI.screenWidth * 0.06f * (1f - t * t);
        }

        if (Event.current.type == EventType.Repaint)
        {
            if (!still && letter.def.flashInterval > 0f)
            {
                float flashAge = Time.time - (letter.arrivalTime + 1f);
                if (flashAge > 0f && flashAge % letter.def.flashInterval < 1f)
                {
                    GenUI.DrawFlash(rest.x, topY, UI.screenWidth * 0.6f, Pulser.PulseBrightness(1f, 1f, flashAge) * 0.55f, letter.def.flashColor);
                }
            }

            UiWidgets.HudBarBackground(drawn);
            Color tint = AlertDrawer.LetterFillColor(letter.def.color);
            tint.a = fill.a;
            GUI.color = tint;
            GUI.DrawTexture(drawn, FadeTexture);

            bool rightAlign = UiPlusMod.Settings.rightAlignHudText;
            float iconSize = IconSize(rowHeight);
            float iconX = rightAlign ? drawn.xMax - AlertDrawer.RightAlignPad - iconSize : drawn.x + AlertDrawer.HorizontalPad;
            Rect iconRect = new Rect(iconX, drawn.y + (height - iconSize) / 2f, iconSize, iconSize);
            if (letter.def.Icon != null)
            {
                Color iconColor = letter.def.color;
                iconColor.a = fill.a;
                GUI.color = iconColor;
                Widgets.DrawTextureFitted(iconRect, letter.def.Icon, 1f);
            }

            GUI.color = Color.white;
            label ??= PostProcessedLabel(letter);
            float labelWidth = LabelWidth(rowHeight);
            float labelX = rightAlign ? iconRect.x - LabelGap - labelWidth : iconRect.xMax + LabelGap;
            bool wrap = UiPlusMod.Settings.wrapLetterText;
            Text.Font = GameFont.Small;
            Text.Anchor = rightAlign ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            bool oldWrap = Text.WordWrap;
            Text.WordWrap = wrap;
            Widgets.Label(new Rect(labelX, drawn.y, labelWidth, height), wrap ? label : TextCache.Truncate(label, labelWidth));
            Text.WordWrap = oldWrap;
            Text.Anchor = TextAnchor.UpperLeft;
        }

        if (Mouse.IsOver(drawn))
        {
            Widgets.DrawHighlight(drawn);
        }

        if (letter.CanDismissWithRightClick && Event.current.type == EventType.MouseDown && Event.current.button == 1 && Mouse.IsOver(drawn))
        {
            SoundDefOf.Click.PlayOneShotOnCamera();
            UiParts.Later(() => Find.LetterStack.RemoveLetter(letter));
            Event.current.Use();
            return true;
        }

        if (Widgets.ButtonInvisible(drawn))
        {
            letter.OpenLetter();
            Event.current.Use();
        }

        return false;
    }

    private static void DrawMouseover(Letter letter, float topY, float height)
    {
        Rect bar = new Rect(UI.screenWidth - AlertDrawer.BarWidth, topY, AlertDrawer.BarWidth, height);
        if (!Mouse.IsOver(bar))
        {
            return;
        }

        Find.LetterStack.Notify_LetterMouseover(letter);
        string? text = MouseoverTextOf?.Invoke(letter);
        if (text.NullOrEmpty())
        {
            return;
        }

        Text.Font = GameFont.Small;
        Text.Anchor = TextAnchor.UpperLeft;
        float infoHeight = TextCache.WrappedHeight(text, 310f) + 20f;
        float x = bar.x - 330f - 10f;
        float y = Mathf.Max(topY - infoHeight / 2f, 0f);
        mouseoverRect = new Rect(x, y, 330f, infoHeight);
        mouseoverText = text!;
        Find.WindowStack.ImmediateWindow(2768333, mouseoverRect, WindowLayer.Super, DrawMouseoverContents);
    }

    private static string PostProcessedLabel(Letter letter)
    {
        return PostProcessedLabelOf?.Invoke(letter) ?? letter.Label;
    }
}
