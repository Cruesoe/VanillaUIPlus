using System;
using System.Collections.Generic;
using System.Text;
using RimWorld;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

public static partial class ResourceReadoutTweaks
{
    // Width added to the base game's readout for names.
    private const float NameRoom = 100f;
    private const float NameGap = 5f;
    private const float MessageGap = 10f;
    private const float ClickSlop = 5f;
    // The count's left edge within a row: the 28px icon and the base game's 6px gap.
    private const float CountOffset = 34f;
    // The base game's category background: 80px wide, inset 3px top and bottom, in this color (Listing_ResourceReadout.SolidCategoryBG).
    private const float VanillaCategoryBackWidth = 80f;
    private const float CategoryBackPad = 6f;
    private static Texture2D? categoryBack;
    private static int categoryBackFrame = -1;
    private static float categoryBackLast;
    private static float categoryBackCurrent;
    private static Texture2D CategoryBack => categoryBack ??= SolidColorMaterials.NewSolidColorTexture(new Color(0.1f, 0.1f, 0.1f, 0.6f));

    private static readonly Dictionary<ThingDef, Func<string>> TipGetters = new Dictionary<ThingDef, Func<string>>();
    private static readonly StringBuilder TipText = new StringBuilder();
    private static ThingDef? tipDef;
    private static float tipTime = -1f;
    private static string tip = string.Empty;

    private static int drawnFrame = -10;
    private static float drawnRight;

    private static ThingDef? pressed;
    private static Vector2 pressedAt;

    /// <summary>Names, fuller tooltips and click to jump, all part of editing the readout.</summary>
    public static bool Improved => Settings.editResourceReadout && !UiParts.Off(UiPart.ResourceReadout);

    /// <summary>The readout's width, widened for names; x is its left edge.</summary>
    public static float ReadoutWidth(float vanilla, float x)
    {
        if (!Improved)
        {
            return vanilla;
        }

        drawnFrame = Time.frameCount;
        drawnRight = x + vanilla + NameRoom;
        return vanilla + NameRoom;
    }

    // Starts top-left messages to the right of the widened readout drawn this frame or the last.
    public static int MessagesX(int usual)
    {
        return Time.frameCount - drawnFrame <= 1 ? Mathf.Max(usual, Mathf.CeilToInt(drawnRight + MessageGap)) : usual;
    }

    // Draws the name after the count the base game drew at row.x + CountOffset, in the same anchor.
    private static void DrawName(Rect row, string countText, string name)
    {
        float x = row.x + CountOffset + TextCache.Width(countText) + NameGap;
        float width = row.xMax - x;
        if (width < 12f || Event.current.type != EventType.Repaint)
        {
            return;
        }

        GUI.color = UiStyle.Muted;
        Widgets.Label(new Rect(x, row.y, width, row.height), TextCache.Truncate(name, width));
        GUI.color = Color.white;
    }

    private static void DrawThingName(Rect row, ThingDef def)
    {
        if (Improved && Find.CurrentMap is { } map)
        {
            DrawName(row, Count(map.resourceCounter, def).ToStringCached(), def.LabelCap);
        }
    }

    /// <summary>The simple list's name, after the count it draws 2px down.</summary>
    public static void DrawSimpleName(Rect row, ThingDef def, int count)
    {
        if (Improved)
        {
            DrawName(new Rect(row.x, row.y + 2f, row.width, row.height), count.ToStringCached(), def.LabelCap);
        }
    }

    /// <summary>Carries the base game's 80px category background on under the name, ending just past the longest category name shown.</summary>
    public static void CategoryBackground(Listing_ResourceReadout listing, TreeNode_ThingCategory node, int nestLevel)
    {
        if (!Improved || Event.current.type != EventType.Repaint || Find.CurrentMap is not { } map)
        {
            return;
        }

        int count = CountIn(map.resourceCounter, node.catDef);
        if (!ShowCategory(count, node))
        {
            return;
        }

        Rect row = TreeRowRect(listing, nestLevel);
        float nameEnd = row.x + CountOffset + TextCache.Width(count.ToStringCached()) + NameGap + TextCache.Width(node.catDef.LabelCap) + CategoryBackPad;
        float right = Mathf.Min(CategoryBackRight(nameEnd), row.xMax);
        Rect rest = new Rect(row.x + VanillaCategoryBackWidth, row.y + 3f, right - row.x - VanillaCategoryBackWidth, row.height - 6f);
        if (rest.width > 0f)
        {
            GUI.DrawTexture(rest, CategoryBack);
        }
    }

    // The furthest name end of this and the previous repaint's category rows, so every bar ends at the same place.
    private static float CategoryBackRight(float nameEnd)
    {
        int frame = Time.frameCount;
        if (frame != categoryBackFrame)
        {
            categoryBackFrame = frame;
            categoryBackLast = categoryBackCurrent;
            categoryBackCurrent = 0f;
        }

        categoryBackCurrent = Mathf.Max(categoryBackCurrent, nameEnd);
        return Mathf.Max(categoryBackLast, categoryBackCurrent);
    }

    private static void DrawCategoryName(Rect row, ThingCategoryDef category)
    {
        if (Improved && Find.CurrentMap is { } map)
        {
            DrawName(row, CountIn(map.resourceCounter, category).ToStringCached(), category.LabelCap);
        }
    }

    /// <summary>Replaces the base game's name-and-description tooltip on a resource row while improved.</summary>
    public static void ThingTip(Rect rect, TipSignal vanilla, ThingDef def)
    {
        TooltipHandler.TipRegion(rect, Improved ? new TipSignal(TipGetter(def), def.shortHash) : vanilla);
    }

    private static Func<string> TipGetter(ThingDef def)
    {
        if (!TipGetters.TryGetValue(def, out Func<string>? getter))
        {
            getter = () => Tip(def);
            TipGetters[def] = getter;
        }

        return getter;
    }

    // Rebuilt at most twice a second while the same row is hovered.
    private static string Tip(ThingDef def)
    {
        float now = Time.realtimeSinceStartup;
        if (def != tipDef || now - tipTime >= 0.5f || now < tipTime)
        {
            tipDef = def;
            tipTime = now;
            tip = BuildTip(def);
        }

        return tip;
    }

    private static string BuildTip(ThingDef def)
    {
        TipText.Clear();
        TipText.AppendLine(def.LabelCap.AsTipTitle());
        if (!def.description.NullOrEmpty())
        {
            TipText.AppendLine(def.description.CapitalizeFirst());
        }

        if (Find.CurrentMap is { } map)
        {
            int count = Count(map.resourceCounter, def);
            bool all = IsCountedAll(def);
            TipText.AppendLine();
            TipText.AppendLine((all ? "VUIP.ResourceTipOnMap" : "VUIP.ResourceTipInStorage").Translate(count.ToStringCached()));
            int outside = all ? 0 : OutsideStorage(map, def);
            if (outside > 0)
            {
                TipText.AppendLine("VUIP.ResourceTipOutsideStorage".Translate(outside.ToStringCached()));
            }

            if (count > 0)
            {
                TipText.AppendLine("VUIP.ResourceTipValue".Translate((count * def.BaseMarketValue).ToStringMoney()));
            }
        }

        TipText.AppendLine();
        TipText.Append(TextCache.Key("VUIP.ResourceTipHelp").Colorize(ColoredText.SubtleGrayColor));
        return TipText.ToString();
    }

    // Set for each mouse event before the readout draws: a long readout runs under the inspect pane's tabs, drawn later.
    private static bool overInspectTabs;

    public static void CheckInspectTabs()
    {
        Event current = Event.current;
        overInspectTabs = Improved && current.isMouse && OverInspectTabs(current.mousePosition);
    }

    private static bool OverInspectTabs(Vector2 mouse)
    {
        if (Find.WindowStack.WindowOfType<MainTabWindow_Inspect>() is not { AnythingSelected: true, CurTabs: { } tabs } pane)
        {
            return false;
        }

        float top = pane.PaneTopY - InspectPaneUtility.TabHeight;
        if (mouse.y < top || mouse.y >= pane.PaneTopY)
        {
            return false;
        }

        int shown = 0;
        foreach (InspectTabBase tab in tabs)
        {
            if (tab.IsVisible && !tab.Hidden)
            {
                shown++;
            }
        }

        float right = InspectPaneUtility.PaneWidthFor(pane);
        return mouse.x < right && mouse.x >= right - shown * InspectPaneUtility.TabWidth;
    }

    private static bool OverRow(Rect rect)
    {
        return !overInspectTabs && Mouse.IsOver(rect);
    }

    // A left click that ends on the row it started on, without dragging, jumps to the resource.
    private static void HandleClick(Rect rect, ThingDef def)
    {
        Event current = Event.current;
        if (current.button != 0)
        {
            return;
        }

        if (current.type == EventType.MouseDown && OverRow(rect))
        {
            pressed = def;
            pressedAt = GUIUtility.GUIToScreenPoint(current.mousePosition);
        }
        else if (current.type == EventType.MouseUp && pressed == def)
        {
            pressed = null;
            if (OverRow(rect) && !ReorderableWidget.Dragging
                && Vector2.Distance(pressedAt, GUIUtility.GUIToScreenPoint(current.mousePosition)) <= ClickSlop
                && Find.CurrentMap is { } map)
            {
                ResourceJump.Next(map, def);
                current.Use();
            }
        }
    }
}
