using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace VanillaUIPlus;

public static class MainButtonLayout
{
    public const string MoreId = "VUIP_More";
    public const string MenuPrefix = "VUIP_Menu_";
    private const string NewMenuIcon = "UI/Icons/MainButtons/folder-open";

    public static int DropdownClosedOnFrame = -1;
    public static string DropdownClosedMenu = string.Empty;

    private static readonly Dictionary<string, int> MenuCounts = new Dictionary<string, int>();
    private static readonly List<MainButtonLayoutEntry> BarSlots = new List<MainButtonLayoutEntry>();
    private static readonly List<bool> BarCompact = new List<bool>();
    private static readonly HashSet<string> KnownNames = new HashSet<string>();
    private static bool merged;
    private static int mergedDefCount;
    private static string? moreLabel;
    private static string? menuTip;

    // Shipped icon and look per button, applied only when its entry is first created; an empty path keeps the def's icon.
    private static readonly Dictionary<string, (string IconPath, MainButtonLook Look)> DefaultLooks =
        new Dictionary<string, (string, MainButtonLook)>
        {
            { "Architect", ("UI/Icons/MainButtons/bank", MainButtonLook.IconOnly) },
            { "Work", ("UI/Icons/MainButtons/hammer-screwdriver", MainButtonLook.TextAndIcon) },
            { "Schedule", ("UI/Icons/MainButtons/calendar-month", MainButtonLook.TextAndIcon) },
            { "Assign", ("UI/Icons/MainButtons/account-details", MainButtonLook.TextAndIcon) },
            { "Animals", ("UI/Icons/MainButtons/barn", MainButtonLook.TextAndIcon) },
            { "Mechs", ("UI/Icons/MainButtons/robot", MainButtonLook.TextAndIcon) },
            { "Wildlife", ("UI/Icons/MainButtons/paw", MainButtonLook.TextAndIcon) },
            { "Research", ("UI/Icons/MainButtons/flask-outline", MainButtonLook.TextAndIcon) },
            { "Quests", ("UI/Icons/MainButtons/chat-alert", MainButtonLook.TextAndIcon) },
            { "World", ("UI/Icons/MainButtons/earth", MainButtonLook.TextAndIcon) },
            { "History", ("UI/Icons/MainButtons/library", MainButtonLook.IconOnly) },
            { "Factions", ("UI/Icons/MainButtons/home-group", MainButtonLook.IconOnly) },
            { "Ideos", ("UI/Icons/MainButtons/head-lightbulb", MainButtonLook.IconOnly) },
            { "Menu", (string.Empty, MainButtonLook.IconOnly) },
            { MoreId, ("UI/Icons/MainButtons/apps", MainButtonLook.IconOnly) },
            { "WQ_CharactersMenu", ("UI/Icons/MainButtons/account-edit", MainButtonLook.TextAndIcon) },
        };

    // Buttons without a shipped default keep the def's icon and draw text and icon.
    private static void ApplyDefaults(MainButtonLayoutEntry entry)
    {
        if (DefaultLooks.TryGetValue(entry.defName, out (string IconPath, MainButtonLook Look) preset))
        {
            entry.iconPath = preset.IconPath;
            entry.look = preset.Look;
            return;
        }

        entry.look = MainButtonLook.TextAndIcon;
    }

    // Merges again when the def count changes: mods such as Character Editor add their tab after startup
    public static void EnsureInitialized()
    {
        int defCount = DefDatabase<MainButtonDef>.DefCount;
        if (defCount == 0 || merged && defCount == mergedDefCount)
        {
            return;
        }
        List<MainButtonLayoutEntry> entries = UiPlusMod.Settings.mainButtons;
        if (entries == null)
        {
            entries = new List<MainButtonLayoutEntry>();
            UiPlusMod.Settings.mainButtons = entries;
        }

        KnownNames.Clear();
        bool migrated = false;
        for (int i = entries.Count - 1; i >= 0; i--)
        {
            MainButtonLayoutEntry entry = entries[i];
            if (IsMenu(entry))
            {
                KnownNames.Add(entry.defName);
                continue;
            }

            MainButtonDef? def = DefDatabase<MainButtonDef>.GetNamedSilentFail(entry.defName);
            if (def == null || IsInspect(def))
            {
                entries.RemoveAt(i);
                continue;
            }

            entry.CachedDef = def;
            KnownNames.Add(entry.defName);
            if (entry.LegacyHidden)
            {
                entry.LegacyHidden = false;
                if (!def.buttonVisible)
                {
                    entry.placement = MainButtonPlacement.Dropdown;
                    entry.menu = string.Empty;
                    entry.followsMod = true;
                    migrated = true;
                }
            }
        }

        bool existingLayout = false;
        for (int i = 0; i < entries.Count; i++)
        {
            if (!IsMenu(entries[i]))
            {
                existingLayout = true;
                break;
            }
        }

        List<MainButtonDef> all = DefDatabase<MainButtonDef>.AllDefsListForReading;
        List<MainButtonDef> added = new List<MainButtonDef>();
        for (int i = 0; i < all.Count; i++)
        {
            MainButtonDef def = all[i];
            if (IsInspect(def) || KnownNames.Contains(def.defName))
            {
                continue;
            }

            added.Add(def);
        }

        added.Sort(CompareVanillaOrder);
        for (int i = 0; i < added.Count; i++)
        {
            MainButtonDef def = added[i];
            MainButtonLayoutEntry entry = new MainButtonLayoutEntry
            {
                defName = def.defName,
                placement = existingLayout ? MainButtonPlacement.Dropdown : MainButtonPlacement.Bar,
                followsMod = !def.buttonVisible,
                CachedDef = def
            };
            ApplyDefaults(entry);
            entries.Add(entry);
        }

        merged = true;
        mergedDefCount = defCount;
        EnsureMoreEntry();
        ClearMissingMenus();
        if (existingLayout && added.Count > 0 || migrated)
        {
            UiPlusMod.Instance.WriteSettings();
        }
    }

    public static void ResetToDefaults()
    {
        merged = false;
        UiPlusMod.Settings.mainButtons = new List<MainButtonLayoutEntry>();
        EnsureInitialized();
        CloseDropdown();
    }

    public static void DrawBar()
    {
        if (Event.current.type == EventType.Layout)
        {
            return;
        }

        float weight = CollectBarSlots(BarSlots, BarCompact);
        if (weight <= 0f)
        {
            return;
        }

        GUI.color = Color.white;
        int unit = (int)(UI.screenWidth / weight);
        int half = unit / 2;
        int x = 0;
        for (int i = 0; i < BarSlots.Count; i++)
        {
            bool last = i == BarSlots.Count - 1;
            MainButtonLayoutEntry slot = BarSlots[i];
            MainButtonDef? def = IsMenu(slot) ? null : DefOf(slot);
            int width = BarCompact[i] ? half : unit;
            if (last)
            {
                width = UI.screenWidth - x;
            }

            Rect rect = new Rect(x, UI.screenHeight - 35, width, 36f);
            if (IsMenu(slot))
            {
                DrawMenuButton(slot, rect);
            }
            else if (def != null)
            {
                MainButtonPainter.DrawTab(def, slot, rect);
            }

            x += width;
        }
    }

    /// <summary>Fills the bar's buttons in order with whether each is half width, and returns the bar's width in full-width buttons.</summary>
    public static float CollectBarSlots(List<MainButtonLayoutEntry> slots, List<bool> compact)
    {
        EnsureInitialized();
        CountMenuTabs();
        slots.Clear();
        compact.Clear();
        List<MainButtonLayoutEntry> entries = UiPlusMod.Settings.mainButtons;
        float weight = 0f;
        for (int i = 0; i < entries.Count; i++)
        {
            MainButtonLayoutEntry entry = entries[i];
            MainButtonDef? def = null;
            if (IsMenu(entry))
            {
                if (!MenuCounts.TryGetValue(entry.defName, out int tabs) || tabs == 0)
                {
                    continue;
                }
            }
            else if (entry.placement != MainButtonPlacement.Bar || (def = DefOf(entry)) == null || !ShownNow(def, entry))
            {
                continue;
            }

            bool half = MainButtonPainter.Compact(def, entry);
            slots.Add(entry);
            compact.Add(half);
            weight += half ? 0.5f : 1f;
        }

        return weight;
    }

    public static string Label(MainButtonLayoutEntry entry)
    {
        return IsMenu(entry) ? MenuLabel(entry) : DefOf(entry) is { } def ? MainButtonPainter.TabLabel(def, entry) : entry.defName;
    }

    /// <summary>Whether a tab is hidden only because its mod hides it; it appears in its place when the mod shows it.</summary>
    public static bool HiddenByMod(MainButtonLayoutEntry entry)
    {
        return !IsMenu(entry) && entry.followsMod && DefOf(entry) is { buttonVisible: false };
    }

    /// <summary>Puts a tab on the bar, in a menu or among the hidden tabs, before another entry or at the end of that place; menus only move along the bar.</summary>
    public static void Place(MainButtonLayoutEntry entry, MainButtonPlacement placement, string menuId, MainButtonLayoutEntry? before)
    {
        List<MainButtonLayoutEntry> entries = UiPlusMod.Settings.mainButtons;
        int from = entries.IndexOf(entry);
        if (from < 0)
        {
            return;
        }

        if (IsMenu(entry))
        {
            placement = MainButtonPlacement.Bar;
        }
        else
        {
            // Showing a tab its mod has hidden forces it on.
            if (entry.placement == MainButtonPlacement.Hidden && placement != MainButtonPlacement.Hidden && DefOf(entry) is { buttonVisible: false })
            {
                entry.followsMod = false;
            }

            entry.placement = placement;
            if (placement == MainButtonPlacement.Dropdown)
            {
                entry.menu = menuId == MoreId ? string.Empty : menuId;
            }
        }

        entries.RemoveAt(from);
        int at = ReferenceEquals(before, entry) ? from : before != null ? entries.IndexOf(before) : -1;
        if (at < 0)
        {
            at = EndOf(entries, placement, menuId);
        }

        entries.Insert(Mathf.Clamp(at, 0, entries.Count), entry);
        SoundDefOf.Tick_Tiny.PlayOneShotOnCamera();
        CloseDropdown();
        UiPlusMod.Instance.WriteSettings();
    }

    // The index just after the last entry in that place: bar buttons and menus, a menu's tabs (or the menu itself), or the hidden tabs.
    private static int EndOf(List<MainButtonLayoutEntry> entries, MainButtonPlacement placement, string menuId)
    {
        int last = -1;
        for (int i = 0; i < entries.Count; i++)
        {
            MainButtonLayoutEntry e = entries[i];
            bool inPlace = placement switch
            {
                MainButtonPlacement.Bar => IsMenu(e) || e.placement == MainButtonPlacement.Bar,
                MainButtonPlacement.Dropdown => IsMenu(e) ? e.defName == menuId : e.placement == MainButtonPlacement.Dropdown && MenuKey(e) == menuId,
                _ => !IsMenu(e) && e.placement == MainButtonPlacement.Hidden,
            };
            if (inPlace)
            {
                last = i;
            }
        }

        return last < 0 ? entries.Count : last + 1;
    }

    // Outside a game, a tab's worker can't be asked, so only its mod's own hiding counts.
    private static bool ShownNow(MainButtonDef def, MainButtonLayoutEntry entry)
    {
        return Current.ProgramState == ProgramState.Playing ? ShouldDraw(def, entry) : def.buttonVisible || !entry.followsMod;
    }

    private static void DrawMenuButton(MainButtonLayoutEntry entry, Rect rect)
    {
        MainButtonDropdownWindow? window = Find.WindowStack.WindowOfType<MainButtonDropdownWindow>();
        bool open = window != null && window.MenuId == entry.defName;
        if (open)
        {
            Widgets.DrawHighlight(rect);
        }

        bool wasOpen = open;
        MainButtonPainter.Draw(
            rect,
            entry,
            null,
            MenuLabel(entry),
            "▾",
            disabled: false,
            barPercent: 0f,
            () => ToggleMenu(entry, rect, wasOpen));
        if (!Mouse.IsOver(rect))
        {
            return;
        }

        menuTip ??= "VUIP.MainBarMoreTip".Translate();
        TooltipHandler.TipRegion(rect, menuTip);
    }

    private static void ToggleMenu(MainButtonLayoutEntry entry, Rect rect, bool open)
    {
        if (open || (DropdownClosedOnFrame == Time.frameCount && DropdownClosedMenu == entry.defName))
        {
            CloseDropdown();
            return;
        }

        OpenMenu(entry, rect);
    }

    private static void OpenMenu(MainButtonLayoutEntry menu, Rect rect)
    {
        CloseDropdown();
        // Opening a menu closes the open main button window or tab, as opening a tab does
        if (MainButtonPainter.AnyOpened())
        {
            MainButtonPainter.CloseOpened(doCloseSound: true);
        }

        if (Find.MainTabsRoot.OpenTab != null)
        {
            Find.MainTabsRoot.EscapeCurrentTab();
        }

        List<MainButtonLayoutEntry> tabs = new List<MainButtonLayoutEntry>();
        List<MainButtonLayoutEntry> entries = UiPlusMod.Settings.mainButtons;
        for (int i = 0; i < entries.Count; i++)
        {
            MainButtonLayoutEntry entry = entries[i];
            if (IsVisibleMenuTab(entry) && MenuKey(entry) == menu.defName)
            {
                tabs.Add(entry);
            }
        }

        Find.WindowStack.Add(new MainButtonDropdownWindow(menu.defName, tabs, rect));
    }

    // Visible tabs per menu id, so empty menus stay off the bar.
    private static void CountMenuTabs()
    {
        MenuCounts.Clear();
        List<MainButtonLayoutEntry> entries = UiPlusMod.Settings.mainButtons;
        for (int i = 0; i < entries.Count; i++)
        {
            MainButtonLayoutEntry entry = entries[i];
            if (!IsVisibleMenuTab(entry))
            {
                continue;
            }

            string key = MenuKey(entry);
            MenuCounts.TryGetValue(key, out int count);
            MenuCounts[key] = count + 1;
        }
    }

    private static bool IsVisibleMenuTab(MainButtonLayoutEntry entry)
    {
        if (IsMenu(entry) || entry.placement != MainButtonPlacement.Dropdown)
        {
            return false;
        }

        MainButtonDef? def = DefOf(entry);
        return def != null && ShouldDraw(def, entry);
    }

    public static string MenuKey(MainButtonLayoutEntry entry)
    {
        return entry.menu.NullOrEmpty() ? MoreId : entry.menu;
    }

    public static string MenuLabel(MainButtonLayoutEntry? menu)
    {
        if (menu != null && !menu.label.NullOrEmpty())
        {
            return menu.label;
        }

        moreLabel ??= "VUIP.MainBarMore".Translate();
        return moreLabel;
    }

    private static MainButtonLayoutEntry? FindMenu(string id)
    {
        List<MainButtonLayoutEntry> entries = UiPlusMod.Settings.mainButtons;
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i].defName == id && IsMenu(entries[i]))
            {
                return entries[i];
            }
        }

        return null;
    }

    public static void OpenMenuPicker(MainButtonLayoutEntry tab)
    {
        List<FloatMenuOption> options = new List<FloatMenuOption>();
        List<MainButtonLayoutEntry> entries = UiPlusMod.Settings.mainButtons;
        for (int i = 0; i < entries.Count; i++)
        {
            MainButtonLayoutEntry menu = entries[i];
            if (IsMenu(menu))
            {
                options.Add(new FloatMenuOption(MenuLabel(menu), () => SetMenu(tab, menu.defName)));
            }
        }

        options.Add(new FloatMenuOption("VUIP.MainBarNewMenu".Translate(), () => PromptNewMenu(tab)));
        Find.WindowStack.Add(new FloatMenu(options));
    }

    private static void SetMenu(MainButtonLayoutEntry tab, string menuId)
    {
        Place(tab, MainButtonPlacement.Dropdown, menuId, null);
    }

    // Names a new menu; made from a tab's row, the menu takes that tab's place and the tab moves into it.
    public static void PromptNewMenu(MainButtonLayoutEntry? tab, Action<MainButtonLayoutEntry>? created = null)
    {
        Find.WindowStack.Add(new Dialog_NameMainButton(UniqueMenuName(), "VUIP.MainBarMenuNamePrompt", name =>
        {
            List<MainButtonLayoutEntry> entries = UiPlusMod.Settings.mainButtons;
            MainButtonLayoutEntry menu = new MainButtonLayoutEntry
            {
                defName = UniqueMenuId(),
                placement = MainButtonPlacement.Bar,
                look = MainButtonLook.TextAndIcon,
                iconPath = NewMenuIcon,
                label = name
            };
            int at = tab == null ? -1 : entries.IndexOf(tab);
            entries.Insert(at < 0 ? entries.Count : at, menu);
            created?.Invoke(menu);
            if (tab != null)
            {
                SetMenu(tab, menu.defName);
                return;
            }

            SoundDefOf.Tick_Tiny.PlayOneShotOnCamera();
            UiPlusMod.Instance.WriteSettings();
        }));
    }

    // A new menu in the target tab's place, named after it, holding the target and then the moved tab.
    public static MainButtonLayoutEntry GroupIntoNewMenu(MainButtonLayoutEntry target, MainButtonLayoutEntry moved)
    {
        List<MainButtonLayoutEntry> entries = UiPlusMod.Settings.mainButtons;
        MainButtonLayoutEntry menu = new MainButtonLayoutEntry
        {
            defName = UniqueMenuId(),
            placement = MainButtonPlacement.Bar,
            look = MainButtonLook.TextAndIcon,
            iconPath = NewMenuIcon,
            label = Label(target)
        };
        entries.Insert(Mathf.Max(0, entries.IndexOf(target)), menu);
        Place(target, MainButtonPlacement.Dropdown, menu.defName, null);
        Place(moved, MainButtonPlacement.Dropdown, menu.defName, null);
        return menu;
    }

    public static void RenameMenu(MainButtonLayoutEntry menu, string name)
    {
        menu.label = name;
        UiPlusMod.Instance.WriteSettings();
    }

    // The tab's own label clears the custom name, so it follows language changes again
    public static void RenameTab(MainButtonDef def, MainButtonLayoutEntry tab, string name)
    {
        tab.label = name == def.LabelCap.ToString() ? string.Empty : name;
        MainButtonPainter.ForgetTip(def.defName);
        UiPlusMod.Instance.WriteSettings();
    }

    // Moves the menu's tabs into More.
    public static void DeleteMenu(MainButtonLayoutEntry menu)
    {
        List<MainButtonLayoutEntry> entries = UiPlusMod.Settings.mainButtons;
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i].menu == menu.defName)
            {
                entries[i].menu = string.Empty;
            }
        }

        entries.Remove(menu);
        SoundDefOf.Tick_Tiny.PlayOneShotOnCamera();
        CloseDropdown();
        UiPlusMod.Instance.WriteSettings();
    }

    private static string UniqueMenuId()
    {
        for (int i = 1; ; i++)
        {
            string id = MenuPrefix + i;
            if (FindMenu(id) == null)
            {
                return id;
            }
        }
    }

    private static string UniqueMenuName()
    {
        List<MainButtonLayoutEntry> entries = UiPlusMod.Settings.mainButtons;
        for (int i = 1; ; i++)
        {
            string name = "VUIP.MainBarMenuDefaultName".Translate(i);
            bool taken = false;
            for (int j = 0; j < entries.Count; j++)
            {
                if (IsMenu(entries[j]) && MenuLabel(entries[j]) == name)
                {
                    taken = true;
                    break;
                }
            }

            if (!taken)
            {
                return name;
            }
        }
    }

    // Tabs whose menu no longer exists fall back to More.
    private static void ClearMissingMenus()
    {
        List<MainButtonLayoutEntry> entries = UiPlusMod.Settings.mainButtons;
        for (int i = 0; i < entries.Count; i++)
        {
            MainButtonLayoutEntry entry = entries[i];
            if (!IsMenu(entry) && !entry.menu.NullOrEmpty() && FindMenu(entry.menu) == null)
            {
                entry.menu = string.Empty;
            }
        }
    }

    private static bool ShouldDraw(MainButtonDef def, MainButtonLayoutEntry entry)
    {
        if (def.Worker.Visible)
        {
            return true;
        }

        return !def.buttonVisible && !entry.followsMod && entry.placement != MainButtonPlacement.Hidden;
    }

    public static void SetLook(MainButtonLayoutEntry entry, MainButtonLook look)
    {
        if (entry.look == look)
        {
            return;
        }

        entry.look = look;
        SoundDefOf.Tick_Tiny.PlayOneShotOnCamera();
        CloseDropdown();
        UiPlusMod.Instance.WriteSettings();
    }

    public static MainButtonDef? DefOf(MainButtonLayoutEntry entry)
    {
        if (entry.CachedDef != null)
        {
            return entry.CachedDef;
        }

        entry.CachedDef = DefDatabase<MainButtonDef>.GetNamedSilentFail(entry.defName);
        return entry.CachedDef;
    }

    private static int InsertIndex(Rect block, float stride, int count)
    {
        if (count <= 0)
        {
            return 0;
        }

        int to = Mathf.RoundToInt((Event.current.mousePosition.y - block.y) / stride);
        return Mathf.Clamp(to, 0, count);
    }

    private static void Reorder(int from, int to)
    {
        List<MainButtonLayoutEntry> entries = UiPlusMod.Settings.mainButtons;
        if (from < 0 || from >= entries.Count || to < 0 || to > entries.Count || from == to || from + 1 == to)
        {
            return;
        }

        MainButtonLayoutEntry item = entries[from];
        entries.Insert(to, item);
        entries.RemoveAt(from < to ? from : from + 1);
        SoundDefOf.Tick_Tiny.PlayOneShotOnCamera();
        CloseDropdown();
        UiPlusMod.Instance.WriteSettings();
    }

    private static void EnsureMoreEntry()
    {
        List<MainButtonLayoutEntry> entries = UiPlusMod.Settings.mainButtons;
        if (entries == null)
        {
            return;
        }

        for (int i = 0; i < entries.Count; i++)
        {
            if (IsMore(entries[i]))
            {
                return;
            }
        }

        MainButtonLayoutEntry more = new MainButtonLayoutEntry
        {
            defName = MoreId,
            placement = MainButtonPlacement.Bar
        };
        ApplyDefaults(more);
        entries.Add(more);
    }

    public static bool IsMore(MainButtonLayoutEntry entry)
    {
        return entry.defName == MoreId;
    }

    public static bool IsMenu(MainButtonLayoutEntry entry)
    {
        return entry.defName == MoreId || entry.defName.StartsWith(MenuPrefix, System.StringComparison.Ordinal);
    }

    public static void CloseDropdown()
    {
        Find.WindowStack?.TryRemove(typeof(MainButtonDropdownWindow), doCloseSound: false);
    }

    private static bool IsInspect(MainButtonDef def)
    {
        return def.defName == "Inspect" || def.tabWindowClass == typeof(MainTabWindow_Inspect);
    }

    private static int CompareVanillaOrder(MainButtonDef a, MainButtonDef b)
    {
        int cmp = a.order.CompareTo(b.order);
        if (cmp != 0)
        {
            return cmp;
        }

        return string.CompareOrdinal(a.defName, b.defName);
    }
}
