using UnityEngine;
using Verse;

namespace VanillaUIPlus;

/// <summary>Drawing pieces shared across the mod's panels; any that sets GUI.color, Text.Anchor or Text.Font resets it to the default, and Text.WordWrap is left as found.</summary>
public static class UiWidgets
{
    private const float ColumnGap = 8f;
    private static int rightColumnFrame = -1;
    private static float rightColumnLast;
    private static float rightColumnCurrent;

    // A menu option's label, marked when it is the current choice.
    public static string MarkCurrent(string label, bool current)
    {
        return current ? TextCache.Key("VUIP.PlayButtonCurrent", label) : label;
    }

    public static void LineHorizontal(float x, float y, float width, Color color)
    {
        GUI.color = color;
        Widgets.DrawLineHorizontal(x, y, width);
        GUI.color = Color.white;
    }

    public static void LineVertical(float x, float y, float height, Color color)
    {
        GUI.color = color;
        Widgets.DrawLineVertical(x, y, height);
        GUI.color = Color.white;
    }

    /// <summary>Where a dragged row will land: a line across width centered on y.</summary>
    public static void DropLine(float x, float y, float width)
    {
        Widgets.DrawBoxSolid(new Rect(x, y - 1f, width, 2f), UiStyle.DropLine);
    }

    /// <summary>A thin progress bar: the dark track with fill (0-1) of it in color.</summary>
    public static void Track(Rect bar, float fill, Color color)
    {
        Widgets.DrawBoxSolid(bar, UiStyle.BarTrack);
        Widgets.DrawBoxSolid(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(fill), bar.height), color);
    }

    /// <summary>A card's faint fill and border, with its corners cut by a pixel.</summary>
    public static void CardFrame(Rect card)
    {
        Widgets.DrawBoxSolid(new Rect(card.x + 2f, card.y, card.width - 4f, card.height), UiStyle.CardFill);
        Widgets.DrawBoxSolid(new Rect(card.x, card.y + 2f, 2f, card.height - 4f), UiStyle.CardFill);
        Widgets.DrawBoxSolid(new Rect(card.xMax - 2f, card.y + 2f, 2f, card.height - 4f), UiStyle.CardFill);
        Widgets.DrawBoxSolid(new Rect(card.x + 2f, card.y, card.width - 4f, 1f), UiStyle.CardBorder);
        Widgets.DrawBoxSolid(new Rect(card.x + 2f, card.yMax - 1f, card.width - 4f, 1f), UiStyle.CardBorder);
        Widgets.DrawBoxSolid(new Rect(card.x, card.y + 2f, 1f, card.height - 4f), UiStyle.CardBorder);
        Widgets.DrawBoxSolid(new Rect(card.xMax - 1f, card.y + 2f, 1f, card.height - 4f), UiStyle.CardBorder);
        Widgets.DrawBoxSolid(new Rect(card.x + 1f, card.y + 1f, 1f, 1f), UiStyle.CardBorder);
        Widgets.DrawBoxSolid(new Rect(card.xMax - 2f, card.y + 1f, 1f, 1f), UiStyle.CardBorder);
        Widgets.DrawBoxSolid(new Rect(card.x + 1f, card.yMax - 2f, 1f, 1f), UiStyle.CardBorder);
        Widgets.DrawBoxSolid(new Rect(card.xMax - 2f, card.yMax - 2f, 1f, 1f), UiStyle.CardBorder);
    }

    public static void HudBarBackground(Rect rect)
    {
        Color color = AlertDrawer.BarColor;
        if (color.a > 0.001f)
        {
            Widgets.DrawBoxSolid(rect, color);
        }
    }

    /// <summary>A HUD bar with centered text, or right-aligned in each part with that setting; with rightText it splits at leftWidth (half by default), and leftFill shades the left part. Right-aligned, a given leftWidth column moves to sit just before the right-hand text.</summary>
    public static void HudBar(Rect rect, string leftText, string rightText = "", float leftWidth = -1f, Color fill = default, Color leftFill = default)
    {
        bool rightAlign = UiPlusMod.Settings.rightAlignHudText;
        bool column = leftWidth >= 0f && !rightText.NullOrEmpty();
        if (leftWidth < 0f)
        {
            leftWidth = rightText.NullOrEmpty() ? rect.width : rect.width / 2f;
        }

        Rect left = new Rect(rect.x, rect.y, leftWidth, rect.height);
        Rect right = new Rect(rect.x + leftWidth, rect.y, rect.width - leftWidth, rect.height);
        if (rightAlign && column)
        {
            float rightWidth = Mathf.Clamp(RightColumnWidth(TextCache.Width(rightText)) + AlertDrawer.RightAlignPad + ColumnGap, 0f, rect.width - leftWidth);
            right = new Rect(rect.xMax - rightWidth, rect.y, rightWidth, rect.height);
            left = new Rect(right.x - leftWidth, rect.y, leftWidth, rect.height);
        }
        if (fill.a > 0.001f)
        {
            Widgets.DrawBoxSolid(rect, fill);
        }
        else
        {
            HudBarBackground(rect);
        }

        if (leftFill.a > 0.001f)
        {
            Widgets.DrawBoxSolid(left, leftFill);
        }

        if (Mouse.IsOver(rect))
        {
            Widgets.DrawHighlight(rect);
        }

        Text.Font = GameFont.Small;
        bool oldWrap = Text.WordWrap;
        Text.WordWrap = false;
        Text.Anchor = rightAlign ? TextAnchor.MiddleRight : TextAnchor.MiddleCenter;
        Rect leftLabel = rightAlign ? InsetRight(left) : left;
        Widgets.Label(leftLabel, TextCache.Truncate(leftText, leftLabel.width));
        if (!rightText.NullOrEmpty())
        {
            Rect rightLabel = rightAlign ? InsetRight(right) : right;
            Widgets.Label(rightLabel, TextCache.Truncate(rightText, rightLabel.width));
        }

        Text.WordWrap = oldWrap;
        Text.Anchor = TextAnchor.UpperLeft;
    }

    // The widest right-hand text of this and the previous frame's column bars, so their left columns line up.
    private static float RightColumnWidth(float width)
    {
        int frame = Time.frameCount;
        if (frame != rightColumnFrame)
        {
            rightColumnFrame = frame;
            rightColumnLast = rightColumnCurrent;
            rightColumnCurrent = 0f;
        }

        rightColumnCurrent = Mathf.Max(rightColumnCurrent, width);
        return Mathf.Max(rightColumnLast, rightColumnCurrent);
    }

    private static Rect InsetRight(Rect rect) => new Rect(rect.x, rect.y, rect.width - AlertDrawer.RightAlignPad, rect.height);
}
