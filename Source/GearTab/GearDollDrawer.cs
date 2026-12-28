using System.Collections.Generic;
using System.Text;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace VanillaUIPlus;

/// <summary>The paper doll view: bars on the left, the portrait with its slots on the right, the inventory as a grid below.</summary>
[StaticConstructorOnStartup]
public static class GearDollDrawer
{
    public const float BaseWidth = 680f;
    private const float SlotSize = 64f;
    private const float SlotInset = 2f;
    private const float ColumnGap = 8f;
    private const float PortraitWidth = 144f;
    private const float PortraitHeight = 200f;
    private const float WeaponHeaderHeight = 22f;
    private const float DollHeight = SlotSize * 5f;
    private const float CellSize = 56f;
    private const int MinInventoryRows = 2;
    private const float RowHeight = 26f;
    private const float BarHeight = 8f;
    private const float Gap = 8f;
    private const float BadgeSize = 14f;
    // Celsius span of the comfort bar.
    private const float ScaleMin = -60f;
    private const float ScaleMax = 70f;

    private static readonly Texture2D LockedTex = ContentFinder<Texture2D>.Get("UI/Overlays/Locked");

    private static readonly StringBuilder Tip = new StringBuilder();

    // The hovered item's and covered slot's tips; the thing references are dropped with Forget.
    private static Thing? itemTipThing;
    private static bool itemTipLocked;
    private static bool itemTipForced;
    private static string? itemTipWarning;
    private static float itemTipTime = -1f;
    private static string itemTip = string.Empty;
    private static Thing? coveredTipThing;
    private static GearDollSlot coveredTipSlot;
    private static int coveredTipGeneration = -1;
    private static string coveredTip = string.Empty;

    public static void Forget()
    {
        itemTipThing = null;
        coveredTipThing = null;
    }

    // Lifetime: the tab; only one Gear tab is open at a time.
    private static Vector2 inventoryScroll;

    /// <summary>Space the doll view needs; the inventory scrolls past the tallest tab the screen allows.</summary>
    public static Vector2 WantedSize(GearSnapshot snapshot)
    {
        float width = BaseWidth + OverflowColumns(snapshot) * SlotSize;
        float inner = width - 20f;
        int columns = Mathf.Max(1, Mathf.FloorToInt(inner / CellSize));
        int rows = Mathf.Max(MinInventoryRows, (snapshot.InventoryRows.Count + columns - 1) / columns);
        float inventory = snapshot.ShowInventory ? RowHeight + rows * (inner / columns) : 0f;
        return new Vector2(width, 20f + 10f + DollHeight + Gap + inventory + 12f);
    }

    public static void Draw(ITab_Pawn_Gear tab, GearSnapshot snapshot, Rect inner)
    {
        float dollWidth = SlotSize * (2 + OverflowColumns(snapshot)) + PortraitWidth + ColumnGap * 2f;
        Rect doll = new Rect(inner.xMax - dollWidth, inner.y, dollWidth, DollHeight);
        Rect overview = new Rect(inner.x, inner.y, doll.x - Gap - inner.x, DollHeight);
        DrawOverview(snapshot, overview);
        DrawDoll(tab, snapshot, doll);
        if (snapshot.ShowInventory)
        {
            DrawInventory(tab, snapshot, new Rect(inner.x, doll.yMax + Gap, inner.width, inner.yMax - doll.yMax - Gap));
        }
    }

    private static int OverflowColumns(GearSnapshot snapshot) => (snapshot.Overflow.Count + 4) / 5;

    private static void DrawOverview(GearSnapshot snapshot, Rect rect)
    {
        float labelWidth = 0f;
        float valueWidth = 0f;
        Measure(snapshot, ref labelWidth, ref valueWidth);
        labelWidth = Mathf.Min(labelWidth + 6f, rect.width * 0.35f);
        valueWidth = Mathf.Min(valueWidth + 6f, rect.width * 0.35f);
        float y = rect.y;
        if (snapshot.ShowLoad)
        {
            float fraction = snapshot.LoadFraction;
            Track(Row(rect, ref y, labelWidth, valueWidth, TextCache.Key("MassCarriedSimple"), snapshot.LoadText, Color.white, snapshot.LoadTip), fraction, LoadColor(fraction));
        }

        if (snapshot.ShowBulk)
        {
            float fraction = snapshot.BulkFraction;
            Track(Row(rect, ref y, labelWidth, valueWidth, TextCache.Key("CE_Bulk"), snapshot.BulkText, Color.white, snapshot.BulkTip), fraction, LoadColor(fraction));
        }

        if (snapshot.ShowTemperature)
        {
            Rect comfort = Row(rect, ref y, labelWidth, valueWidth, TextCache.Key("VUIP.GearOverviewComfort"), snapshot.TemperatureText,
                snapshot.TemperatureOutside ? ColorLibrary.RedReadable : Color.white, snapshot.TemperatureTip);
            if (comfort.width > 0f)
            {
                ComfortBar(comfort, snapshot);
            }
        }

        if (snapshot.ShowArmor)
        {
            y += 4f;
            for (int i = 0; i < 3; i++)
            {
                Track(Row(rect, ref y, labelWidth, valueWidth, snapshot.ArmorLabels[i], snapshot.ArmorTexts[i], Color.white, snapshot.ArmorTips[i]),
                    snapshot.ArmorValues[i], UiStyle.GaugeBar);
            }
        }

        if (snapshot.ShowWeapon)
        {
            y += 4f;
            Track(Row(rect, ref y, labelWidth, valueWidth, TextCache.Key("VUIP.GearOverviewMelee"), snapshot.MeleeText, Color.white, snapshot.MeleeTip),
                snapshot.MeleeDps / 20f, UiStyle.GaugeBar);
            if (snapshot.ShowRanged)
            {
                string tip = snapshot.WeaponTip ?? string.Empty;
                Track(Row(rect, ref y, labelWidth, valueWidth, TextCache.Key("VUIP.GearOverviewRanged"), snapshot.RangedText,
                    snapshot.RangedDps < 0f ? UiStyle.Muted : Color.white, tip), snapshot.RangedDps / 20f, UiStyle.GaugeBar);
                Track(Row(rect, ref y, labelWidth, valueWidth, TextCache.Key("VUIP.GearOverviewRange"), snapshot.RangeText, Color.white, tip),
                    snapshot.Range / 50f, UiStyle.GaugeBar);
            }

            if (snapshot.ShowMagazine)
            {
                Track(Row(rect, ref y, labelWidth, valueWidth, TextCache.Key("VUIP.GearOverviewMagazine"), snapshot.MagazineText, Color.white, snapshot.MagazineTip),
                    snapshot.MagazineFraction, UiStyle.GaugeBar);
            }
        }
    }

    private static Color LoadColor(float fraction) => fraction > 1f ? UiStyle.LoadBarOver : fraction > 0.8f ? UiStyle.LoadBarHeavy : UiStyle.LoadBar;

    private static void Measure(GearSnapshot snapshot, ref float labelWidth, ref float valueWidth)
    {
        if (snapshot.ShowLoad)
        {
            Fit(TextCache.Key("MassCarriedSimple"), snapshot.LoadText, ref labelWidth, ref valueWidth);
        }

        if (snapshot.ShowBulk)
        {
            Fit(TextCache.Key("CE_Bulk"), snapshot.BulkText, ref labelWidth, ref valueWidth);
        }

        if (snapshot.ShowTemperature)
        {
            Fit(TextCache.Key("VUIP.GearOverviewComfort"), snapshot.TemperatureText, ref labelWidth, ref valueWidth);
        }

        if (snapshot.ShowArmor)
        {
            for (int i = 0; i < 3; i++)
            {
                Fit(snapshot.ArmorLabels[i], snapshot.ArmorTexts[i], ref labelWidth, ref valueWidth);
            }
        }

        if (snapshot.ShowWeapon)
        {
            Fit(TextCache.Key("VUIP.GearOverviewMelee"), snapshot.MeleeText, ref labelWidth, ref valueWidth);
            if (snapshot.ShowRanged)
            {
                Fit(TextCache.Key("VUIP.GearOverviewRanged"), snapshot.RangedText, ref labelWidth, ref valueWidth);
                Fit(TextCache.Key("VUIP.GearOverviewRange"), snapshot.RangeText, ref labelWidth, ref valueWidth);
            }

            if (snapshot.ShowMagazine)
            {
                Fit(TextCache.Key("VUIP.GearOverviewMagazine"), snapshot.MagazineText, ref labelWidth, ref valueWidth);
            }
        }
    }

    private static void Fit(string label, string value, ref float labelWidth, ref float valueWidth)
    {
        labelWidth = Mathf.Max(labelWidth, TextCache.Width(label));
        valueWidth = Mathf.Max(valueWidth, TextCache.Width(value));
    }

    private static void Track(Rect bar, float fraction, Color color)
    {
        if (bar.width > 0f)
        {
            UiWidgets.Track(bar, fraction, color);
        }
    }

    // Label on the left, value on the right, at fixed columns so the bars line up; returns the bar's rect between them, empty when there's no room or nothing to paint.
    private static Rect Row(Rect area, ref float y, float labelWidth, float valueWidth, string label, string value, Color valueColor, string tip)
    {
        Rect row = new Rect(area.x, y, area.width, RowHeight);
        y += RowHeight;
        Widgets.DrawHighlightIfMouseover(row);
        TooltipHandler.TipRegion(row, tip);
        Text.Anchor = TextAnchor.MiddleLeft;
        GUI.color = UiStyle.Muted;
        Widgets.Label(new Rect(row.x + 4f, row.y, labelWidth, row.height), TextCache.Truncate(label, labelWidth));
        Text.Anchor = TextAnchor.MiddleRight;
        GUI.color = valueColor;
        Widgets.Label(new Rect(row.xMax - valueWidth - 4f, row.y, valueWidth, row.height), value);
        GUI.color = Color.white;
        Text.Anchor = TextAnchor.UpperLeft;
        float barX = row.x + 4f + labelWidth + 6f;
        float barWidth = row.xMax - valueWidth - 10f - barX;
        return barWidth > 16f && Event.current.type == EventType.Repaint ? new Rect(barX, row.center.y - BarHeight / 2f, barWidth, BarHeight) : default;
    }

    // A temperature scale: cold and hot shaded either side of the comfortable span, with a tick at today's outdoor temperature.
    private static void ComfortBar(Rect bar, GearSnapshot snapshot)
    {
        float min = Position(bar, snapshot.ComfortMin);
        float max = Mathf.Max(min, Position(bar, snapshot.ComfortMax));
        Widgets.DrawBoxSolid(bar, UiStyle.BarTrack);
        Widgets.DrawBoxSolid(new Rect(bar.x, bar.y, min - bar.x, bar.height), Faded(UiStyle.ColdFill));
        Widgets.DrawBoxSolid(new Rect(min, bar.y, max - min, bar.height), UiStyle.ComfortFill);
        Widgets.DrawBoxSolid(new Rect(max, bar.y, bar.xMax - max, bar.height), Faded(UiStyle.HotFill));
        if (snapshot.Outdoor is float outdoor)
        {
            Widgets.DrawBoxSolid(new Rect(Position(bar, outdoor) - 1f, bar.y - 2f, 2f, bar.height + 4f), Color.white);
        }
    }

    private static float Position(Rect bar, float celsius)
    {
        return bar.x + bar.width * Mathf.InverseLerp(ScaleMin, ScaleMax, celsius);
    }

    private static Color Faded(Color color) => new Color(color.r, color.g, color.b, 0.4f);

    private static void DrawDoll(ITab_Pawn_Gear tab, GearSnapshot snapshot, Rect rect)
    {
        float left = rect.x;
        float portraitX = left + SlotSize + ColumnGap;
        float right = portraitX + PortraitWidth + ColumnGap;
        for (int row = 0; row < 5; row++)
        {
            DrawSlot(tab, snapshot, new Rect(left, rect.y + row * SlotSize, SlotSize, SlotSize), (GearDollSlot)row);
            DrawSlot(tab, snapshot, new Rect(right, rect.y + row * SlotSize, SlotSize, SlotSize), (GearDollSlot)(row + 5));
        }

        for (int i = 0; i < snapshot.Overflow.Count; i++)
        {
            Rect cell = new Rect(right + SlotSize * (1 + i / 5), rect.y + (i % 5) * SlotSize, SlotSize, SlotSize);
            DrawItem(tab, snapshot, cell.ContractedBy(SlotInset), snapshot.Overflow[i], false);
        }

        Rect portrait = new Rect(portraitX, rect.y + SlotInset, PortraitWidth, PortraitHeight);
        UiWidgets.CardFrame(portrait);
        if (Event.current.type == EventType.Repaint)
        {
            Vector2 size = new Vector2(portrait.width - 4f, portrait.height - 4f);
            GUI.DrawTexture(portrait.ContractedBy(2f), PortraitsCache.Get(snapshot.Pawn, size, Rot4.South, default, 1f));
        }

        GearDollHooks.DrawPortraitButtons(snapshot.Pawn, portrait);

        if (!snapshot.ShowEquipment)
        {
            return;
        }

        Thing? primary = snapshot.Primary;
        Rect header = new Rect(portraitX, portrait.yMax + 2f, PortraitWidth, WeaponHeaderHeight);
        string name = primary != null ? primary.LabelNoParenthesisCap : TextCache.Key("VUIP.GearUnarmed");
        Text.Anchor = TextAnchor.MiddleCenter;
        GUI.color = UiStyle.Muted;
        Widgets.Label(header, TextCache.Truncate(name, header.width));
        GUI.color = Color.white;
        Text.Anchor = TextAnchor.UpperLeft;
        Rect weapon = new Rect(portraitX, header.yMax, PortraitWidth, rect.yMax - header.yMax - SlotInset);
        if (primary != null)
        {
            DrawItem(tab, snapshot, weapon, primary, false);
        }
        else
        {
            EmptyBox(weapon, TextCache.Key("VUIP.GearSlotWeapon"), false);
        }
    }

    private static void DrawSlot(ITab_Pawn_Gear tab, GearSnapshot snapshot, Rect cell, GearDollSlot slot)
    {
        Rect box = cell.ContractedBy(SlotInset);
        int index = (int)slot;
        if (snapshot.DollItems[index] is { } item)
        {
            DrawItem(tab, snapshot, box, item, false);
            return;
        }

        string label = TextCache.Key(GearDoll.LabelKey(slot));
        if (snapshot.DollCovers[index] is { } cover)
        {
            Widgets.DrawBoxSolid(box, UiStyle.CardFill);
            Border(box, UiStyle.CardBorder);
            GUI.color = UiStyle.Faded;
            Widgets.ThingIcon(box.ContractedBy(8f), cover);
            GUI.color = Color.white;
            Widgets.DrawHighlightIfMouseover(box);
            if (Mouse.IsOver(box))
            {
                TooltipHandler.TipRegion(box, CoveredTip(slot, label, cover));
            }

            if (Clicked(box))
            {
                GearItemMenu.Open(tab, snapshot, cover, false);
            }

            return;
        }

        GearSlotState? state = snapshot.SlotState(slot);
        bool problem = state?.Problem != null;
        EmptyBox(box, label, problem);
        if (Mouse.IsOver(box))
        {
            TooltipHandler.TipRegion(box, state == null ? label : snapshot.CanAct ? state.ClickTip : state.Tip);
        }

        if (state != null && snapshot.CanAct && Widgets.ButtonInvisible(box))
        {
            SoundDefOf.Tick_High.PlayOneShotOnCamera();
            GearFillMenu.Open(snapshot.Pawn, state.Slot);
        }
    }

    private static void EmptyBox(Rect box, string label, bool problem)
    {
        Widgets.DrawBoxSolid(box, UiStyle.CardFill);
        Border(box, problem ? ColorLibrary.RedReadable : UiStyle.CardBorder);
        Text.Anchor = TextAnchor.MiddleCenter;
        GUI.color = problem ? ColorLibrary.RedReadable : UiStyle.Faded;
        Widgets.Label(box, TextCache.Truncate(label, box.width - 4f));
        GUI.color = Color.white;
        Text.Anchor = TextAnchor.UpperLeft;
        Widgets.DrawHighlightIfMouseover(box);
    }

    // One item: quality border, icon, a health bar down the right edge, the stack count and status badges.
    private static void DrawItem(ITab_Pawn_Gear tab, GearSnapshot snapshot, Rect box, Thing thing, bool inventory)
    {
        if (thing.Destroyed)
        {
            return;
        }

        Pawn pawn = snapshot.Pawn;
        Widgets.DrawBoxSolid(box, UiStyle.CellFill);
        Border(box, QualityColor(thing));
        bool health = thing.def.useHitPoints && thing.MaxHitPoints > 0 && (!inventory || thing.HitPoints < thing.MaxHitPoints);
        float side = Mathf.Min(box.width, box.height) - 12f;
        Widgets.ThingIcon(new Rect(box.center.x - side / 2f, box.center.y - side / 2f, side, side), thing);
        if (health)
        {
            float fraction = Mathf.Clamp01((float)thing.HitPoints / thing.MaxHitPoints);
            Rect track = new Rect(box.xMax - 5f, box.y + 4f, 3f, box.height - 8f);
            Widgets.DrawBoxSolid(track, UiStyle.BarTrack);
            Widgets.DrawBoxSolid(new Rect(track.x, track.yMax - track.height * fraction, track.width, track.height * fraction),
                fraction < ThoughtWorker_ApparelDamaged.MinForFrayed ? UiStyle.HitPointsLow : UiStyle.HitPoints);
        }

        if (thing.stackCount > 1)
        {
            Text.Anchor = TextAnchor.LowerRight;
            Widgets.Label(new Rect(box.x, box.y, box.width - (health ? 7f : 3f), box.height), thing.stackCount.ToStringCached());
            Text.Anchor = TextAnchor.UpperLeft;
        }

        float badgeX = box.x + 2f;
        bool locked = thing is Apparel lockable && pawn.apparel != null && pawn.apparel.IsLocked(lockable);
        bool forced = !inventory && thing is Apparel worn && pawn.outfits != null && pawn.outfits.forcedHandler.IsForced(worn);
        string? warning = snapshot.WarningFor(thing);
        if (locked)
        {
            Badge(ref badgeX, box.y + 2f, LockedTex);
        }

        if (forced)
        {
            Badge(ref badgeX, box.y + 2f, Widgets.CheckboxOnTex);
        }

        if (warning != null)
        {
            Badge(ref badgeX, box.y + 2f, WidgetsWork.WorkBoxOverlay_Warning);
        }

        for (int i = GearDollHooks.BadgeCount - 1; i >= 0; i--)
        {
            if (GearDollHooks.Badge(pawn, thing, i) is { } badge)
            {
                Badge(ref badgeX, box.y + 2f, badge);
            }
        }

        Widgets.DrawHighlightIfMouseover(box);
        if (Mouse.IsOver(box))
        {
            TooltipHandler.TipRegion(box, new TipSignal(ItemTip(pawn, thing, locked, forced, warning), thing.thingIDNumber));
        }

        if (Clicked(box))
        {
            GearItemMenu.Open(tab, snapshot, thing, inventory);
        }
    }

    private static void Badge(ref float x, float y, Texture2D texture)
    {
        GUI.DrawTexture(new Rect(x, y, BadgeSize, BadgeSize), texture);
        x += BadgeSize + 1f;
    }

    private static string CoveredTip(GearDollSlot slot, string label, Thing cover)
    {
        int generation = TextCache.Generation;
        if (cover != coveredTipThing || slot != coveredTipSlot || generation != coveredTipGeneration)
        {
            coveredTipThing = cover;
            coveredTipSlot = slot;
            coveredTipGeneration = generation;
            coveredTip = "VUIP.GearSlotCoveredBy".Translate(label, cover.LabelCap);
        }

        return coveredTip;
    }

    // Rebuilt at most twice a second while the same item is hovered.
    private static string ItemTip(Pawn pawn, Thing thing, bool locked, bool forced, string? warning)
    {
        float now = Time.realtimeSinceStartup;
        if (thing == itemTipThing && locked == itemTipLocked && forced == itemTipForced && warning == itemTipWarning
            && now - itemTipTime < 0.5f && now >= itemTipTime)
        {
            return itemTip;
        }

        itemTipThing = thing;
        itemTipLocked = locked;
        itemTipForced = forced;
        itemTipWarning = warning;
        itemTipTime = now;
        itemTip = BuildItemTip(pawn, thing, locked, forced, warning);
        return itemTip;
    }

    private static string BuildItemTip(Pawn pawn, Thing thing, bool locked, bool forced, string? warning)
    {
        Tip.Clear();
        Tip.Append(thing.GetTooltip().text);
        float mass = thing.GetStatValue(StatDefOf.Mass) * thing.stackCount;
        Tip.AppendLine().AppendLine();
        Tip.AppendLine(StatDefOf.Mass.LabelCap + ": " + StatDefOf.Mass.ValueToString(mass));
        if (CombatExtendedGear.Bulk(thing) is float bulk)
        {
            Tip.AppendLine(TextCache.Key("CE_Bulk") + ": " + bulk.ToString("0.##"));
        }

        if (CombatExtendedGear.TryGetMagazine(thing, out int loaded, out int size, out Def? ammo))
        {
            Tip.AppendLine(TextCache.Key("VUIP.GearOverviewMagazine") + ": " + loaded + " / " + size);
            if (ammo != null)
            {
                Tip.AppendLine("VUIP.GearAmmo".Translate(ammo.LabelCap));
            }
        }

        if (locked)
        {
            Tip.AppendLine("DropThingLocked".Translate());
        }

        if (forced)
        {
            Tip.AppendLine(TextCache.Key("VUIP.GearForceTip"));
        }

        if (pawn.inventory != null && pawn.inventory.innerContainer.Contains(thing) && CombatExtendedGear.IsHeld(pawn, thing))
        {
            Tip.AppendLine(TextCache.Key("VUIP.GearHeldTip"));
        }

        if (warning != null)
        {
            Tip.AppendLine(warning.Colorize(ColorLibrary.RedReadable));
        }

        Tip.AppendLine();
        Tip.Append(TextCache.Key("VUIP.GearItemClickTip").Colorize(ColoredText.SubtleGrayColor));
        return Tip.ToString();
    }

    private static void DrawInventory(ITab_Pawn_Gear tab, GearSnapshot snapshot, Rect rect)
    {
        Widgets.BeginGroup(rect);
        float y = 0f;
        Widgets.ListSeparator(ref y, rect.width, snapshot.InventoryHeader);
        Widgets.EndGroup();
        y += rect.y;
        Rect area = new Rect(rect.x, y, rect.width, rect.yMax - y);
        List<Thing> items = snapshot.InventoryRows;
        int columns = Mathf.Max(1, Mathf.FloorToInt(area.width / CellSize));
        float cell = area.width / columns;
        int rows = Mathf.Max(MinInventoryRows, (items.Count + columns - 1) / columns);
        bool scroll = rows * cell > area.height;
        if (scroll)
        {
            columns = Mathf.Max(1, Mathf.FloorToInt((area.width - 16f) / CellSize));
            cell = (area.width - 16f) / columns;
            rows = Mathf.Max(MinInventoryRows, (items.Count + columns - 1) / columns);
            Widgets.BeginScrollView(area, ref inventoryScroll, new Rect(0f, 0f, area.width - 16f, rows * cell));
        }
        else
        {
            inventoryScroll = Vector2.zero;
            Widgets.BeginGroup(area);
        }

        for (int i = 0; i < rows * columns; i++)
        {
            Rect box = new Rect(i % columns * cell, i / columns * cell, cell, cell).ContractedBy(SlotInset);
            if (i < items.Count)
            {
                DrawItem(tab, snapshot, box, items[i], true);
            }
            else
            {
                Widgets.DrawBoxSolid(box, UiStyle.CardFill);
                Border(box, UiStyle.DividerSoft);
            }
        }

        if (scroll)
        {
            Widgets.EndScrollView();
        }
        else
        {
            Widgets.EndGroup();
        }
    }

    private static Color QualityColor(Thing thing)
    {
        if (!thing.TryGetQuality(out QualityCategory quality))
        {
            return UiStyle.CardBorder;
        }

        return quality switch
        {
            QualityCategory.Awful => UiStyle.QualityAwful,
            QualityCategory.Poor => UiStyle.QualityPoor,
            QualityCategory.Good => UiStyle.QualityGood,
            QualityCategory.Excellent => UiStyle.QualityExcellent,
            QualityCategory.Masterwork => UiStyle.QualityMasterwork,
            QualityCategory.Legendary => UiStyle.QualityLegendary,
            _ => UiStyle.CardBorder,
        };
    }

    private static void Border(Rect box, Color color)
    {
        GUI.color = color;
        Widgets.DrawBox(box);
        GUI.color = Color.white;
    }

    // Left or right click: both open the item or slot menu.
    private static bool Clicked(Rect box)
    {
        Event current = Event.current;
        if (current.type != EventType.MouseDown || (current.button != 0 && current.button != 1) || !Mouse.IsOver(box))
        {
            return false;
        }

        current.Use();
        SoundDefOf.Tick_High.PlayOneShotOnCamera();
        return true;
    }
}
