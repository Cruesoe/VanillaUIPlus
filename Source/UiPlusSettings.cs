using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

public class UiPlusSettings : ModSettings
{
    public bool enabled = true;
    public int snoozeDays = 3;
    public bool enableSnooze = true;
    public bool wrapText;
    public bool wrapLetterText;
    public int maxLetterSlots;
    public bool raidLetterStrategy = true;
    public bool threatPointsInText = true;
    public bool threatPointsInLabel;
    public bool threatPointsFriendly;
    public bool reverseNotificationOrder;
    public bool rightAlignHudText;
    public bool staticLetters;
    public float barBackgroundOpacity = UiPlusMod.DefaultBarOpacity;
    public float hudWidth = AlertDrawer.DefaultBarWidth;
    public bool colorTemperature = true;
    public bool outdoorTemperature = true;
    public bool colorDayNight = true;
    public bool showPreciseTime = true;
    public bool showColonyDay = true;
    public bool showColonyWealth = true;
    public bool showBleedingOutAlert = true;
    public bool showHostilesPresentAlert = true;
    public bool showTraderPresentAlert = true;
    public bool showBatteriesLowAlert = true;
    public bool hideLockedResearchBenchAlert = true;
    public bool shiftColonistBarInDevMode = true;
    public float colonistBarDevOffset = 12f;
    public bool showMeatColumn = true;
    public bool showLeatherColumn = true;
    public bool highlightCurrentWork = true;
    public bool showWildAnimalYields = true;
    public bool showRecreationType = true;
    public bool growingZonePaneEnabled = true;
    public bool workbenchPaneEnabled = true;
    public bool powerPaneEnabled = true;
    public bool itemPaneEnabled = true;
    public bool storagePaneEnabled = true;
    public bool buildingPaneEnabled = true;
    public bool plantPaneEnabled = true;
    public bool worldPaneEnabled = true;
    public bool inspectListView = true;
    public int inspectTextSize = ReadoutFont.DefaultSize;
    public bool pawnPaneEnabled = true;
    public bool pawnPaneShowArmor = true;
    public bool pawnPaneOtherPawns = true;
    public bool pawnPaneShowSpeed = true;
    public bool pawnPaneShowDps = true;
    public bool pawnPaneShowSkills = true;
    public bool pawnPaneSkillStats = true;
    public bool pawnPaneSkillExpertise = true;
    public bool pawnPaneShowSelfTend = true;
    public bool pawnPaneShowRename = true;
    public bool pawnPaneShowIdentity = true;
    public bool pawnPaneColorHealthBar = true;
    public bool pawnPaneColorMoodBar = true;
    public float pawnPaneNeedThreshold = 30f;
    // Set from the pawn pane's own button, not the settings page.
    public bool pawnPaneNeedsView;
    public float pawnPaneWidth = PawnReadout.DefaultPaneWidth;
    public bool gearTabEnabled = true;
    // Set from the Gear tab's own button, not the settings page.
    public bool gearTabListView;
    public bool collapseFilterCategoriesByDefault = true;
    public bool focusStorageSearch;
    public bool resizeFilterTab = true;
    public float filterTabWidth = 460f;
    public float filterTabHeight = 560f;
    public float batteryLowHours = 6f;
    public float batteryLowPercent = 20f;
    public bool editResourceReadout = true;
    public bool showZeroResources;
    public bool countHiddenInTotals = true;
    public List<string> resourceOrderSimple = new List<string>();
    public List<string> resourceOrderCategorized = new List<string>();
    public List<string> resourceCountAll = new List<string>();
    public List<string> resourceHidden = new List<string>();
    public Dictionary<string, string> resourceParents = new Dictionary<string, string>();
    public List<string> resourceOpenCategories = new List<string>();
    public bool shiftClickAssignAreaToAll = true;
    public bool showShiftScheduleArrows = true;
    public bool showScheduleTimeLine = true;
    public bool groupAnimalsBySpecies = true;
    public bool groupWildlifeBySpecies = true;
    public bool quickDial = true;
    public List<string> quickDialFavorites = new List<string>();
    public bool applyDefaultSchedule = true;
    public List<string>? defaultSchedule;
    public bool applyDefaultWorkPriorities = true;
    public Dictionary<string, int>? defaultWorkPriorities;
    public bool applyDefaultAssignments = true;
    public AssignDefaults? defaultAssignments;
    public List<string>? defaultScheduleSlave;
    public Dictionary<string, int>? defaultWorkPrioritiesSlave;
    public AssignDefaults? defaultAssignmentsSlave;
    public bool colorScenarioListByTechLevel = true;
    public bool sortScenarioListByTechLevel = true;
    public bool enableNewGameDefaults = true;
    public bool rememberStoryteller = true;
    public StorytellerDefaults? storytellerDefaults;
    public WorldDefaults? worldDefaults;
    public Dictionary<string, bool> defaultGoodwillRewards = new Dictionary<string, bool>();
    public Dictionary<string, bool> defaultRoyalFavorRewards = new Dictionary<string, bool>();
    public bool enableUnforbidAllHotkey = true;
    public bool enableTemperatureOverlayHotkey = true;
    public bool autoGrowingZoneFertility = true;
    public bool autoBuildTerrainAffordance = true;
    public bool enableDevModeHotkey = true;
    public bool hideSpeedButtons;
    public bool disableUltrafast;
    public EventSpeedMode eventSpeedMode = EventSpeedMode.Normal;
    public float speedNormal = TimeSpeedControls.DefaultSpeedNormal;
    public float speedFast = TimeSpeedControls.DefaultSpeedFast;
    public float speedSuperfast = TimeSpeedControls.DefaultSpeedSuperfast;
    public float speedUltrafast = TimeSpeedControls.DefaultSpeedUltrafast;
    public Dictionary<string, bool> showPlayButtons = new Dictionary<string, bool>();
    // Set from the play-settings row's own collapse button.
    public bool playButtonsCollapsed;
    public Dictionary<string, bool> playButtonDefaults = new Dictionary<string, bool>();
    public bool hideTutorialButton = true;
    public bool showContinueButton = true;
    public List<MainButtonLayoutEntry> mainButtons = new List<MainButtonLayoutEntry>();
    public bool groupSearchResults = true;
    public bool worldSearchAllTiles = true;
    public bool worldSearchAdvanced = true;
    public bool worldSearchHighlight = true;
    // The options below are set from the world search window, not the settings page.
    public bool worldSearchLimitRange = true;
    public bool worldSearchPlaces = true;
    public bool worldSearchLandmarks = true;
    public bool worldSearchFeatures = true;
    public bool worldSearchBiomes = true;
    public bool worldSearchTerrain;
    public bool worldSearchRoadsRivers = true;
    public bool worldSearchStone = true;
    public List<SavedWorldSearch> savedWorldSearches = new List<SavedWorldSearch>();

    public bool IsPlayButtonShown(string id)
    {
        return !showPlayButtons.TryGetValue(id, out bool shown) || shown;
    }

    public void SetPlayButtonShown(string id, bool shown)
    {
        showPlayButtons[id] = shown;
        PlayButtonFilter.NotifyChanged();
        UiPlusMod.Instance?.WriteSettings();
    }

    public override void ExposeData()
    {
        Scribe_Values.Look(ref enabled, "enabled", true);
        Scribe_Values.Look(ref snoozeDays, "snoozeDays", 3);
        Scribe_Values.Look(ref enableSnooze, "enableSnooze", true);
        Scribe_Values.Look(ref wrapText, "wrapText", false);
        Scribe_Values.Look(ref wrapLetterText, "wrapLetterText", false);
        Scribe_Values.Look(ref maxLetterSlots, "maxLetterSlots", 0);
        Scribe_Values.Look(ref raidLetterStrategy, "raidLetterStrategy", true);
        Scribe_Values.Look(ref threatPointsInText, "threatPointsInText", true);
        Scribe_Values.Look(ref threatPointsInLabel, "threatPointsInLabel", false);
        Scribe_Values.Look(ref threatPointsFriendly, "threatPointsFriendly", false);
        Scribe_Values.Look(ref reverseNotificationOrder, "reverseNotificationOrder", false);
        Scribe_Values.Look(ref rightAlignHudText, "rightAlignHudText", false);
        Scribe_Values.Look(ref staticLetters, "staticLetters", false);
        Scribe_Values.Look(ref colorTemperature, "colorTemperature", true);
        Scribe_Values.Look(ref outdoorTemperature, "outdoorTemperature", true);
        Scribe_Values.Look(ref colorDayNight, "colorDayNight", true);
        Scribe_Values.Look(ref showPreciseTime, "showPreciseTime", true);
        Scribe_Values.Look(ref showColonyDay, "showColonyDay", true);
        Scribe_Values.Look(ref showColonyWealth, "showColonyWealth", true);
        Scribe_Values.Look(ref showBleedingOutAlert, "showBleedingOutAlert", true);
        Scribe_Values.Look(ref showHostilesPresentAlert, "showHostilesPresentAlert", true);
        Scribe_Values.Look(ref showTraderPresentAlert, "showTraderPresentAlert", true);
        Scribe_Values.Look(ref showBatteriesLowAlert, "showBatteriesLowAlert", true);
        Scribe_Values.Look(ref hideLockedResearchBenchAlert, "hideLockedResearchBenchAlert", true);
        Scribe_Values.Look(ref shiftColonistBarInDevMode, "shiftColonistBarInDevMode", true);
        Scribe_Values.Look(ref colonistBarDevOffset, "colonistBarDevOffset", 12f);
        Scribe_Values.Look(ref showMeatColumn, "showMeatColumn", true);
        Scribe_Values.Look(ref showLeatherColumn, "showLeatherColumn", true);
        Scribe_Values.Look(ref highlightCurrentWork, "highlightCurrentWork", true);
        Scribe_Values.Look(ref showWildAnimalYields, "showWildAnimalYields", true);
        Scribe_Values.Look(ref showRecreationType, "showRecreationType", true);
        Scribe_Values.Look(ref growingZonePaneEnabled, "growingZonePaneEnabled", true);
        Scribe_Values.Look(ref workbenchPaneEnabled, "workbenchPaneEnabled", true);
        Scribe_Values.Look(ref powerPaneEnabled, "powerPaneEnabled", true);
        Scribe_Values.Look(ref itemPaneEnabled, "itemPaneEnabled", true);
        Scribe_Values.Look(ref storagePaneEnabled, "storagePaneEnabled", true);
        Scribe_Values.Look(ref buildingPaneEnabled, "buildingPaneEnabled", true);
        Scribe_Values.Look(ref plantPaneEnabled, "plantPaneEnabled", true);
        Scribe_Values.Look(ref worldPaneEnabled, "worldPaneEnabled", true);
        Scribe_Values.Look(ref inspectListView, "inspectListView", true);
        Scribe_Values.Look(ref inspectTextSize, "inspectTextSize", ReadoutFont.DefaultSize);
        Scribe_Values.Look(ref pawnPaneEnabled, "pawnPaneEnabled", true);
        Scribe_Values.Look(ref pawnPaneShowArmor, "pawnPaneShowArmor", true);
        Scribe_Values.Look(ref pawnPaneOtherPawns, "pawnPaneOtherPawns", true);
        Scribe_Values.Look(ref pawnPaneShowSpeed, "pawnPaneShowSpeed", true);
        Scribe_Values.Look(ref pawnPaneShowDps, "pawnPaneShowDps", true);
        Scribe_Values.Look(ref pawnPaneShowSkills, "pawnPaneShowSkills", true);
        Scribe_Values.Look(ref pawnPaneSkillStats, "pawnPaneSkillStats", true);
        Scribe_Values.Look(ref pawnPaneSkillExpertise, "pawnPaneSkillExpertise", true);
        Scribe_Values.Look(ref pawnPaneShowSelfTend, "pawnPaneShowSelfTend", true);
        Scribe_Values.Look(ref pawnPaneShowRename, "pawnPaneShowRename", true);
        Scribe_Values.Look(ref pawnPaneShowIdentity, "pawnPaneShowIdentity", true);
        Scribe_Values.Look(ref pawnPaneColorHealthBar, "pawnPaneColorHealthBar", true);
        Scribe_Values.Look(ref pawnPaneColorMoodBar, "pawnPaneColorMoodBar", true);
        Scribe_Values.Look(ref pawnPaneNeedThreshold, "pawnPaneNeedThreshold", 30f);
        Scribe_Values.Look(ref pawnPaneNeedsView, "pawnPaneNeedsView");
        Scribe_Values.Look(ref pawnPaneWidth, "pawnPaneWidth", PawnReadout.DefaultPaneWidth);
        Scribe_Values.Look(ref gearTabEnabled, "gearTabEnabled", true);
        Scribe_Values.Look(ref gearTabListView, "gearTabListView", false);
        Scribe_Values.Look(ref collapseFilterCategoriesByDefault, "collapseFilterCategoriesByDefault", true);
        Scribe_Values.Look(ref focusStorageSearch, "focusStorageSearch", false);
        Scribe_Values.Look(ref resizeFilterTab, "resizeFilterTab", true);
        Scribe_Values.Look(ref filterTabWidth, "filterTabWidth", 460f);
        Scribe_Values.Look(ref filterTabHeight, "filterTabHeight", 560f);
        Scribe_Values.Look(ref batteryLowHours, "batteryLowHours", 6f);
        Scribe_Values.Look(ref batteryLowPercent, "batteryLowPercent", 20f);
        // Replaces the separate "dragToReorderResources" and "resourceRightClickMenu" switches; either one on keeps editing on.
        bool oldDrag = true;
        bool oldRightClick = true;
        if (Scribe.mode == LoadSaveMode.LoadingVars)
        {
            Scribe_Values.Look(ref oldDrag, "dragToReorderResources", true);
            Scribe_Values.Look(ref oldRightClick, "resourceRightClickMenu", true);
        }

        Scribe_Values.Look(ref editResourceReadout, "editResourceReadout", oldDrag || oldRightClick);
        Scribe_Values.Look(ref showZeroResources, "showZeroResources", false);
        Scribe_Values.Look(ref countHiddenInTotals, "countHiddenInTotals", true);
        Scribe_Collections.Look(ref resourceOrderSimple, "resourceOrderSimple", LookMode.Value);
        Scribe_Collections.Look(ref resourceOrderCategorized, "resourceOrderCategorized", LookMode.Value);
        Scribe_Collections.Look(ref resourceCountAll, "resourceCountAll", LookMode.Value);
        resourceOrderSimple ??= new List<string>();
        resourceOrderCategorized ??= new List<string>();
        resourceCountAll ??= new List<string>();
        Scribe_Collections.Look(ref resourceHidden, "resourceHidden", LookMode.Value);
        resourceHidden ??= new List<string>();
        Scribe_Collections.Look(ref resourceParents, "resourceParents", LookMode.Value, LookMode.Value);
        resourceParents ??= new Dictionary<string, string>();
        Scribe_Collections.Look(ref resourceOpenCategories, "resourceOpenCategories", LookMode.Value);
        resourceOpenCategories ??= new List<string>();
        Scribe_Values.Look(ref shiftClickAssignAreaToAll, "shiftClickAssignAreaToAll", true);
        Scribe_Values.Look(ref showShiftScheduleArrows, "showShiftScheduleArrows", true);
        Scribe_Values.Look(ref showScheduleTimeLine, "showScheduleTimeLine", true);
        Scribe_Values.Look(ref groupAnimalsBySpecies, "groupAnimalsBySpecies", true);
        Scribe_Values.Look(ref groupWildlifeBySpecies, "groupWildlifeBySpecies", true);
        Scribe_Values.Look(ref quickDial, "quickDial", true);
        Scribe_Collections.Look(ref quickDialFavorites, "quickDialFavorites", LookMode.Value);
        quickDialFavorites ??= new List<string>();
        Scribe_Values.Look(ref applyDefaultSchedule, "applyDefaultSchedule", true);
        Scribe_Collections.Look(ref defaultSchedule, "defaultSchedule", LookMode.Value);
        Scribe_Values.Look(ref applyDefaultWorkPriorities, "applyDefaultWorkPriorities", true);
        Scribe_Collections.Look(ref defaultWorkPriorities, "defaultWorkPriorities", LookMode.Value, LookMode.Value);
        Scribe_Values.Look(ref applyDefaultAssignments, "applyDefaultAssignments", true);
        Scribe_Deep.Look(ref defaultAssignments, "defaultAssignments");
        Scribe_Collections.Look(ref defaultScheduleSlave, "defaultScheduleSlave", LookMode.Value);
        Scribe_Collections.Look(ref defaultWorkPrioritiesSlave, "defaultWorkPrioritiesSlave", LookMode.Value, LookMode.Value);
        Scribe_Deep.Look(ref defaultAssignmentsSlave, "defaultAssignmentsSlave");
        Scribe_Values.Look(ref colorScenarioListByTechLevel, "colorScenarioListByTechLevel", true);
        Scribe_Values.Look(ref sortScenarioListByTechLevel, "sortScenarioListByTechLevel", true);
        Scribe_Values.Look(ref enableNewGameDefaults, "enableNewGameDefaults", true);
        Scribe_Values.Look(ref rememberStoryteller, "rememberStoryteller", true);
        Scribe_Deep.Look(ref storytellerDefaults, "storytellerDefaults");
        Scribe_Deep.Look(ref worldDefaults, "worldDefaults");
        Scribe_Collections.Look(ref defaultGoodwillRewards, "defaultGoodwillRewards", LookMode.Value, LookMode.Value);
        defaultGoodwillRewards ??= new Dictionary<string, bool>();
        Scribe_Collections.Look(ref defaultRoyalFavorRewards, "defaultRoyalFavorRewards", LookMode.Value, LookMode.Value);
        defaultRoyalFavorRewards ??= new Dictionary<string, bool>();
        Scribe_Values.Look(ref enableUnforbidAllHotkey, "enableUnforbidAllHotkey", true);
        Scribe_Values.Look(ref enableTemperatureOverlayHotkey, "enableTemperatureOverlayHotkey", true);
        Scribe_Values.Look(ref autoGrowingZoneFertility, "autoGrowingZoneFertility", true);
        Scribe_Values.Look(ref autoBuildTerrainAffordance, "autoBuildTerrainAffordance", true);
        Scribe_Values.Look(ref enableDevModeHotkey, "enableDevModeHotkey", true);
        Scribe_Values.Look(ref hideSpeedButtons, "hideSpeedButtons", false);
        Scribe_Values.Look(ref disableUltrafast, "disableUltrafast", false);
        Scribe_Values.Look(ref eventSpeedMode, "eventSpeedMode", EventSpeedMode.Normal);
        Scribe_Values.Look(ref speedNormal, "speedNormal", TimeSpeedControls.DefaultSpeedNormal);
        Scribe_Values.Look(ref speedFast, "speedFast", TimeSpeedControls.DefaultSpeedFast);
        Scribe_Values.Look(ref speedSuperfast, "speedSuperfast", TimeSpeedControls.DefaultSpeedSuperfast);
        Scribe_Values.Look(ref speedUltrafast, "speedUltrafast", TimeSpeedControls.DefaultSpeedUltrafast);
        Scribe_Collections.Look(ref showPlayButtons, "showPlayButtons", LookMode.Value, LookMode.Value);
        Scribe_Values.Look(ref playButtonsCollapsed, "playButtonsCollapsed", false);
        showPlayButtons ??= new Dictionary<string, bool>();
        Scribe_Collections.Look(ref playButtonDefaults, "playButtonDefaults", LookMode.Value, LookMode.Value);
        playButtonDefaults ??= new Dictionary<string, bool>();
        Scribe_Values.Look(ref hideTutorialButton, "hideTutorialButton", true);
        Scribe_Values.Look(ref showContinueButton, "showContinueButton", true);
        Scribe_Collections.Look(ref mainButtons, "mainButtons", LookMode.Deep);
        mainButtons ??= new List<MainButtonLayoutEntry>();
        Scribe_Values.Look(ref hudWidth, "hudWidth", AlertDrawer.DefaultBarWidth);
        Scribe_Values.Look(ref groupSearchResults, "groupSearchResults", true);
        Scribe_Values.Look(ref worldSearchAllTiles, "worldSearchAllTiles", true);
        Scribe_Values.Look(ref worldSearchAdvanced, "worldSearchAdvanced", true);
        Scribe_Values.Look(ref worldSearchHighlight, "worldSearchHighlight", true);
        Scribe_Values.Look(ref worldSearchLimitRange, "worldSearchLimitRange", true);
        Scribe_Values.Look(ref worldSearchPlaces, "worldSearchPlaces", true);
        Scribe_Values.Look(ref worldSearchLandmarks, "worldSearchLandmarks", true);
        Scribe_Values.Look(ref worldSearchFeatures, "worldSearchFeatures", true);
        Scribe_Values.Look(ref worldSearchBiomes, "worldSearchBiomes", true);
        Scribe_Values.Look(ref worldSearchTerrain, "worldSearchTerrain", false);
        Scribe_Values.Look(ref worldSearchRoadsRivers, "worldSearchRoadsRivers", true);
        Scribe_Values.Look(ref worldSearchStone, "worldSearchStone", true);
        Scribe_Collections.Look(ref savedWorldSearches, "savedWorldSearches", LookMode.Deep);
        savedWorldSearches ??= new List<SavedWorldSearch>();
        savedWorldSearches.RemoveAll(s => s == null);

        // Older settings stored an on/off "showBarBackgrounds"; read only while loading values, as the deep-saved world searches make the game call ExposeData again.
        if (Scribe.mode == LoadSaveMode.Saving)
        {
            Scribe_Values.Look(ref barBackgroundOpacity, "barBackgroundOpacity", UiPlusMod.DefaultBarOpacity);
        }
        else if (Scribe.mode == LoadSaveMode.LoadingVars)
        {
            bool showBarBackgrounds = true;
            Scribe_Values.Look(ref showBarBackgrounds, "showBarBackgrounds", true);
            float opacity = -1f;
            Scribe_Values.Look(ref opacity, "barBackgroundOpacity", -1f);
            barBackgroundOpacity = opacity >= 0f
                ? Mathf.Clamp01(opacity)
                : (showBarBackgrounds ? UiPlusMod.DefaultBarOpacity : 0f);
        }

        snoozeDays = Mathf.Clamp(snoozeDays, 1, 15);
        maxLetterSlots = Mathf.Clamp(maxLetterSlots, 0, UiPlusMod.MaxLetterSlots);
        barBackgroundOpacity = Mathf.Clamp01(barBackgroundOpacity);
        speedNormal = Mathf.Clamp(speedNormal, 0.1f, 3f);
        speedFast = Mathf.Clamp(speedFast, 0.1f, 6f);
        speedSuperfast = Mathf.Clamp(speedSuperfast, 0.1f, 15f);
        speedUltrafast = Mathf.Clamp(speedUltrafast, 0.1f, 150f);
        filterTabWidth = Mathf.Clamp(filterTabWidth, 300f, 1200f);
        filterTabHeight = Mathf.Clamp(filterTabHeight, 300f, 1600f);
        hudWidth = Mathf.Clamp(hudWidth, UiPlusMod.MinHudWidth, UiPlusMod.MaxHudWidth);
        pawnPaneNeedThreshold = Mathf.Clamp(pawnPaneNeedThreshold, 0f, 100f);
        pawnPaneWidth = Mathf.Clamp(pawnPaneWidth, PawnReadout.MinPaneWidth, PawnReadout.MaxPaneWidth);
        inspectTextSize = Mathf.Clamp(inspectTextSize, ReadoutFont.MinSize, ReadoutFont.MaxSize);
    }
}
