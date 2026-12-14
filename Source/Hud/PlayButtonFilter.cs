using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

// Marked so the lazily loaded settings icon's type initializes on the main thread.
[StaticConstructorOnStartup]
public static class PlayButtonFilter
{
    public static readonly List<PlayButtonEntry> MapButtons = new List<PlayButtonEntry>();
    public static readonly List<PlayButtonEntry> WorldButtons = new List<PlayButtonEntry>();
    private static readonly Dictionary<string, PlayButtonEntry> MapById = new Dictionary<string, PlayButtonEntry>();
    private static readonly Dictionary<string, PlayButtonEntry> WorldById = new Dictionary<string, PlayButtonEntry>();
    private static readonly Dictionary<Texture2D, string> MapIdByTex = new Dictionary<Texture2D, string>();
    private static readonly Dictionary<Texture2D, string> WorldIdByTex = new Dictionary<Texture2D, string>();

    public static bool Filtering;
    // Set while the collapse button draws, so the filter lets it through.
    public static bool DrawingOwn;
    public static int LastDrawnMap;
    public static int LastDrawnWorld;
    public static bool DidDrawMap;
    public static bool DidDrawWorld;

    private static readonly HashSet<Texture2D> RegisteredTextures = new HashSet<Texture2D>();
    private static bool worldView;
    private static bool fitting;
    private static bool lastHidden;
    private static int drawnThisPass;
    private static bool vanillaSeeded;
    public const string SettingsId = "VUIP_Settings";

    public static void Begin(bool world)
    {
        // Defensive: a previous pass cut short by an exception may have left this set.
        Filtering = true;
        fitting = true;
        worldView = world;
        lastHidden = false;
        drawnThisPass = 0;
        EnsureVanillaSeeded();
    }

    // Clears the filter without recording counts, for a draw cut short by an exception.
    public static void Abort()
    {
        Filtering = false;
        fitting = false;
    }

    // True while the play-settings row draws one of its registered icons.
    public static bool IsFitted(Texture2D? tex)
    {
        return fitting && tex != null && RegisteredTextures.Contains(tex);
    }

    public static void End()
    {
        if (worldView)
        {
            LastDrawnWorld = drawnThisPass;
            DidDrawWorld = true;
        }
        else
        {
            LastDrawnMap = drawnThisPass;
            DidDrawMap = true;
        }

        Filtering = false;
        fitting = false;
    }

    public static bool Allow(Texture2D? tex, string? tooltip)
    {
        lastHidden = false;
        if (tex == null)
        {
            return true;
        }

        string id = MakeId(tex);
        Register(id, tex, tooltip ?? string.Empty);
        if (Collapsed || !UiPlusMod.Settings.IsPlayButtonShown(id))
        {
            lastHidden = true;
            return false;
        }

        drawnThisPass++;
        return true;
    }

    // True while the play-settings row draws and the icon it was last asked to draw is hidden.
    public static bool LastIconHidden => Filtering && lastHidden;

    // True while the play-settings row draws and the given icon is hidden there.
    public static bool IsHidden(Texture2D? tex)
    {
        return Filtering && tex != null && (Collapsed || !UiPlusMod.Settings.IsPlayButtonShown(MakeId(tex)));
    }

    // For a mod that draws its toggle's mark itself: draws it only when its icon was drawn.
    public static void DrawMark(Rect position, Texture image)
    {
        if (!LastIconHidden)
        {
            GUI.DrawTexture(position, image);
        }
    }

    private static bool Collapsed => UiPlusMod.Settings.playButtonsCollapsed;

    // Hidden icons only skip drawing: the base game still checks their keybinds while drawing the row.
    public static void DrawCollapseButton(WidgetRow row)
    {
        bool collapsed = Collapsed;
        string tip = TextCache.Key(collapsed ? "VUIP.PlayButtonsExpand" : "VUIP.PlayButtonsCollapse");
        DrawingOwn = true;
        bool clicked;
        try
        {
            clicked = row.ButtonIcon(collapsed ? TexButton.Reveal : TexButton.Collapse, tip, doMouseoverSound: true);
        }
        finally
        {
            DrawingOwn = false;
        }

        drawnThisPass++;
        if (clicked)
        {
            UiPlusMod.Settings.playButtonsCollapsed = !collapsed;
            NotifyChanged();
            UiPlusMod.Instance?.WriteSettings();
        }
    }

    // The id of a toggle in the row being drawn, marking it as a toggle; Allow has registered it.
    public static string ToggleId(Texture2D tex)
    {
        string id = MakeId(tex);
        if ((worldView ? WorldById : MapById).TryGetValue(id, out PlayButtonEntry? entry))
        {
            entry.IsToggle = true;
        }

        return id;
    }

    public static int LastDrawn(bool world)
    {
        if (world)
        {
            return DidDrawWorld ? LastDrawnWorld : -1;
        }

        return DidDrawMap ? LastDrawnMap : -1;
    }

    public static int CountVisible(bool world)
    {
        EnsureVanillaSeeded();
        List<PlayButtonEntry> buttons = world ? WorldButtons : MapButtons;
        if (Collapsed)
        {
            return 1;
        }

        // The collapse button.
        int count = 1;
        for (int i = 0; i < buttons.Count; i++)
        {
            if (UiPlusMod.Settings.IsPlayButtonShown(buttons[i].Id))
            {
                count++;
            }
        }

        return count;
    }

    public static void NotifyChanged()
    {
        ReadoutDrawer.ResetPlaySettingsHeight();
    }

    public static void DrawSettingsButton(WidgetRow row, bool world)
    {
        EnsureVanillaSeeded();
        Texture2D tex = UiIcons.Cog;
        if (tex == null)
        {
            return;
        }

        worldView = world;
        string id = ButtonId(world);
        string settingsTip = TextCache.Key("VUIP.PlayButtonSettingsTip");
        Register(id, tex, settingsTip);
        if (Collapsed || !UiPlusMod.Settings.IsPlayButtonShown(id))
        {
            return;
        }

        bool filter = Filtering;
        Filtering = false;
        if (row.ButtonIcon(tex, settingsTip, doMouseoverSound: true))
        {
            Find.WindowStack.Add(new Dialog_ModSettings(UiPlusMod.Instance));
        }

        Filtering = filter;
        if (filter)
        {
            drawnThisPass++;
        }
    }

    private static string MakeId(Texture2D tex)
    {
        Dictionary<Texture2D, string> cache = worldView ? WorldIdByTex : MapIdByTex;
        if (cache.TryGetValue(tex, out string? id))
        {
            return id;
        }

        id = (worldView ? "world:" : "map:") + tex.name;
        cache[tex] = id;
        return id;
    }

    private static void Register(string id, Texture2D tex, string tooltip)
    {
        Dictionary<string, PlayButtonEntry> byId = worldView ? WorldById : MapById;
        RegisteredTextures.Add(tex);
        if (byId.TryGetValue(id, out PlayButtonEntry? existing))
        {
            existing.Texture = tex;
            if (!tooltip.NullOrEmpty() && tooltip != existing.Tooltip)
            {
                existing.Tooltip = tooltip;
                existing.TipText = null;
            }

            return;
        }

        PlayButtonEntry entry = new PlayButtonEntry
        {
            Id = id,
            Texture = tex,
            Tooltip = tooltip
        };
        byId[id] = entry;
        (worldView ? WorldButtons : MapButtons).Add(entry);
    }

    private static void EnsureVanillaSeeded()
    {
        if (vanillaSeeded)
        {
            return;
        }

        vanillaSeeded = true;
        worldView = false;
        Seed(false, TexButton.ShowLearningHelper, "ShowLearningHelperWhenEmptyToggleButton");
        Seed(false, TexButton.ShowZones, "ZoneVisibilityToggleButton");
        Seed(false, TexButton.ShowBeauty, "ShowBeautyToggleButton");
        Seed(false, TexButton.ShowRoomStats, "ShowRoomStatsToggleButton");
        Seed(false, TexButton.ShowColonistBar, "ShowColonistBarToggleButton");
        Seed(false, TexButton.ShowRoofOverlay, "ShowRoofOverlayToggleButton");
        Seed(false, TexButton.ShowFertilityOverlay, "ShowFertilityOverlayToggleButton");
        Seed(false, TexButton.ShowTerrainAffordanceOverlay, "ShowTerrainAffordanceOverlayToggleButton");
        Seed(false, TexButton.AutoHomeArea, "AutoHomeAreaToggleButton");
        Seed(false, TexButton.AutoRebuild, "AutoRebuildButton");
        Seed(false, TexButton.ShowTemperatureOverlay, "ShowTemperatureOverlayToggleButton");
        Seed(false, TexButton.CategorizedResourceReadout, "CategorizedResourceReadoutToggleButton");
        Seed(false, TexButton.ShowPollutionOverlay, "ShowPollutionOverlayToggleButton");
        Seed(false, TexButton.ShowVacuumOverlay, "ShowVacuumOverlayToggleButton");
        Seed(false, TexButton.SearchButton, "SearchTheMapDesc", toggle: false);
        Seed(false, TexButton.CodexButton, "EntityCodexGizmoTip", toggle: false);
        worldView = true;
        Seed(true, TexButton.ShowColonistBar, "ShowColonistBarToggleButton");
        Seed(true, TexButton.LockNorthUp, "LockNorthUpToggleButton");
        Seed(true, TexButton.ShowImportantLocations, "ShowImportantExpandingIconsToggleButton");
        Seed(true, TexButton.ShowOtherFactionBases, "ShowBasesExpandingIconsToggleButton");
        Seed(true, TexButton.ShowLandmarkIcons, "ShowExpandingLandmarksToggleButton");
        Seed(true, TexButton.UsePlanetDayNightSystem, "UsePlanetDayNightSystemToggleButton");
        Seed(true, TexButton.ShowWorldFeatures, "ShowWorldFeaturesToggleButton");
        Seed(true, TexButton.SearchButton, "SearchTheWorldDesc", toggle: false);
        SeedSettings(false);
        SeedSettings(true);
        worldView = false;
    }

    private static void SeedSettings(bool world)
    {
        Texture2D tex = UiIcons.Cog;
        if (tex == null)
        {
            return;
        }

        worldView = world;
        Register(ButtonId(world), tex, TextCache.Key("VUIP.PlayButtonSettingsTip"));
    }

    private static string ButtonId(bool world)
    {
        return (world ? "world:" : "map:") + SettingsId;
    }

    private static void Seed(bool world, Texture2D tex, string tooltipKey, bool toggle = true)
    {
        worldView = world;
        string id = MakeId(tex);
        Register(id, tex, tooltipKey.Translate());
        (world ? WorldById : MapById)[id].IsToggle = toggle;
    }
}
