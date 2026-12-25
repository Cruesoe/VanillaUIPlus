using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

public class UiPlusMod : Mod
{
    public const float DefaultBarOpacity = 0.78f;
    public const float MinHudWidth = 140f;
    public const float MaxHudWidth = 320f;
    public const int MaxLetterSlots = 20;

    public static UiPlusSettings Settings = null!;
    public static UiPlusMod Instance = null!;

    public static bool Enabled => Settings.enabled && !UiParts.Off(UiPart.Hud);

    private const float SectionHeaderHeight = 34f;
    private const float SectionIndent = 16f;
    private const float NestedIndent = 24f;
    private const float ResetWidth = 100f;
    private const float SwitchSize = 24f;

    private Vector2 scroll;
    private float viewHeight;
    // Lifetime: the game session; every section starts folded.
    private readonly bool[] open = new bool[Enum.GetValues(typeof(SettingsSection)).Length];
    private bool speedAdvancedExpanded;
    private bool readoutAdvancedExpanded;
    private bool filterSizeExpanded;
    // Stands in for the main switch of a section without one.
    private static bool noSwitch;

    // Text typed into the item filter tab size fields; null shows the saved value.
    private static string? filterTabWidthBuffer;
    private static string? filterTabHeightBuffer;

    private static readonly Listing_Standard SettingsList = new Listing_Standard { maxOneColumn = true };

    // Slider values by hundredths, shown as "0.##".
    private static readonly Dictionary<int, string> SpeedTexts = new Dictionary<int, string>();

    // Rebuilt when the temperature unit or language changes.
    private static string colorTemperatureTip = string.Empty;
    private static TemperatureDisplayMode colorTemperatureMode;
    private static int colorTemperatureGeneration = -1;

    // Readable key names, cleared when the language changes.
    private static readonly Dictionary<int, string> KeyNames = new Dictionary<int, string>();
    private static int keyNamesGeneration = -1;

    private static string? HudLocked => Settings.enabled ? null : SettingsWidgets.RequiresSetting("VUIP.Enabled");

    // In the order they appear on screen, top to bottom.
    private enum SettingsSection
    {
        Hud,
        Alerts,
        Inspect,
        PawnPane,
        GearTab,
        PawnTables,
        MapTools,
        Keys,
        MainBar,
        NewGame
    }

    public UiPlusMod(ModContentPack content) : base(content)
    {
        Instance = this;
        Settings = GetSettings<UiPlusSettings>();
    }

    public override string SettingsCategory()
    {
        return TextCache.Key("VUIP.SettingsCategory");
    }

    private static string ColorTemperatureTip()
    {
        int generation = TextCache.Generation;
        if (generation != colorTemperatureGeneration || Prefs.TemperatureMode != colorTemperatureMode)
        {
            colorTemperatureGeneration = generation;
            colorTemperatureMode = Prefs.TemperatureMode;
            colorTemperatureTip = "VUIP.ColorTemperatureTip".Translate(
                ReadoutDrawer.ComfortMinCelsius.ToStringTemperature("F0"), ReadoutDrawer.ComfortMaxCelsius.ToStringTemperature("F0")).Resolve();
        }

        return colorTemperatureTip;
    }

    private static string SpeedText(float value)
    {
        int hundredths = Mathf.RoundToInt(value * 100f);
        if (!SpeedTexts.TryGetValue(hundredths, out string? text))
        {
            text = (hundredths / 100f).ToString("0.##");
            SpeedTexts[hundredths] = text;
        }

        return text;
    }

    public override void DoSettingsWindowContents(Rect inRect)
    {
        Rect view = new Rect(0f, 0f, inRect.width - 16f, Mathf.Max(viewHeight, inRect.height));
        Widgets.BeginScrollView(inRect, ref scroll, view);
        Listing_Standard list = SettingsList;
        list.Begin(view);

        DrawFailedParts(list);
        Section(list, SettingsSection.Hud, "VUIP.SectionHud", "VUIP.SectionHudResetTip", ResetHud, DrawHud,
            true, ref Settings.enabled, "VUIP.EnabledTip", null);
        Section(list, SettingsSection.Alerts, "VUIP.SectionAlerts", "VUIP.SectionAlertsResetTip", ResetAlerts, DrawAlerts);
        Section(list, SettingsSection.Inspect, "VUIP.SectionInspect", "VUIP.SectionInspectResetTip", ResetInspect, DrawInspect);
        Section(list, SettingsSection.PawnPane, "VUIP.SectionPawnPane", "VUIP.SectionPawnPaneResetTip", ResetPawnPane, DrawPawnPane,
            true, ref Settings.pawnPaneEnabled, "VUIP.PawnPaneEnabledTip", StepAside.Reason(SteppedAsideFeature.PawnPane));
        Section(list, SettingsSection.GearTab, "VUIP.SectionGearTab", "VUIP.SectionGearTabResetTip", ResetGearTab, null,
            true, ref Settings.gearTabEnabled, "VUIP.GearTabEnabledTip", StepAside.Reason(SteppedAsideFeature.GearTab));
        Section(list, SettingsSection.PawnTables, "VUIP.SectionPawnTables", "VUIP.SectionPawnTablesResetTip", ResetPawnTables, DrawPawnTables);
        Section(list, SettingsSection.MapTools, "VUIP.SectionMapTools", "VUIP.SectionMapToolsResetTip", ResetMapTools, DrawMapTools);
        Section(list, SettingsSection.Keys, "VUIP.SectionKeys", "VUIP.SectionKeysResetTip", ResetKeys, DrawKeys);
        Section(list, SettingsSection.MainBar, "VUIP.SectionMainBar", "VUIP.SectionMainBarResetTip", MainButtonLayout.ResetToDefaults, DrawMainButtonSummary);
        Section(list, SettingsSection.NewGame, "VUIP.SectionNewGame", "VUIP.SectionNewGameResetTip", ResetNewGame, DrawNewGame);

        list.End();
        viewHeight = list.CurHeight + 12f;
        Widgets.EndScrollView();
    }

    private void Section(Listing_Standard list, SettingsSection section, string titleKey, string resetTipKey, Action reset, Action<Listing_Standard>? draw)
    {
        Section(list, section, titleKey, resetTipKey, reset, draw, false, ref noSwitch, null, null);
    }

    // A folding header with the section's main switch, if it has one, and its reset button.
    private void Section(Listing_Standard list, SettingsSection section, string titleKey, string resetTipKey, Action reset, Action<Listing_Standard>? draw,
        bool hasSwitch, ref bool mainSwitch, string? switchTipKey, string? switchLocked)
    {
        Rect row = list.GetRect(SectionHeaderHeight);
        Widgets.DrawLightHighlight(row);
        Rect resetRect = new Rect(row.xMax - ResetWidth - 4f, row.y + 3f, ResetWidth, row.height - 6f);
        float titleRight = resetRect.x - 8f;
        if (hasSwitch)
        {
            Rect switchRect = new Rect(resetRect.x - 12f - SwitchSize, row.y + (row.height - SwitchSize) / 2f, SwitchSize, SwitchSize);
            titleRight = switchRect.x - 8f;
            Color old = GUI.color;
            if (switchLocked != null)
            {
                GUI.color = Widgets.InactiveColor;
            }

            Widgets.Checkbox(switchRect.position, ref mainSwitch, SwitchSize, disabled: switchLocked != null);
            GUI.color = old;
            if (Mouse.IsOver(switchRect))
            {
                string tip = switchTipKey == null ? string.Empty : TextCache.Key(switchTipKey);
                TooltipHandler.TipRegion(switchRect, switchLocked == null ? tip : tip.Length == 0 ? switchLocked : TextCache.Joined(tip, switchLocked));
            }
        }

        Rect titleRect = new Rect(row.x + 6f, row.y, titleRight - row.x - 6f, row.height);
        bool isOpen = open[(int)section];
        if (draw != null)
        {
            Widgets.DrawHighlightIfMouseover(titleRect);
            GUI.DrawTexture(new Rect(titleRect.x, titleRect.y + (titleRect.height - 18f) / 2f, 18f, 18f), isOpen ? TexButton.Collapse : TexButton.Reveal);
            if (Widgets.ButtonInvisible(titleRect))
            {
                open[(int)section] = !isOpen;
            }
        }

        Text.Font = GameFont.Medium;
        Text.Anchor = TextAnchor.MiddleLeft;
        Widgets.Label(new Rect(titleRect.x + 26f, titleRect.y, titleRect.width - 26f, titleRect.height), TextCache.Key(titleKey));
        Text.Anchor = TextAnchor.UpperLeft;
        Text.Font = GameFont.Small;

        TooltipHandler.TipRegion(resetRect, TextCache.Key(resetTipKey));
        if (Widgets.ButtonText(resetRect, TextCache.Key("VUIP.ResetSection")))
        {
            Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                "VUIP.ResetSectionConfirm".Translate(TextCache.Key(titleKey), TextCache.Key(resetTipKey)), () =>
                {
                    reset();
                    Instance.WriteSettings();
                }, destructive: true));
        }

        if (isOpen && draw != null)
        {
            list.Gap(4f);
            list.Indent(SectionIndent);
            list.ColumnWidth -= SectionIndent;
            draw(list);
            list.ColumnWidth += SectionIndent;
            list.Outdent(SectionIndent);
        }

        list.Gap(8f);
    }

    // Options that depend on the one above them are drawn indented beneath it.
    private static void BeginNested(Listing_Standard list)
    {
        list.Indent(NestedIndent);
        list.ColumnWidth -= NestedIndent;
    }

    private static void EndNested(Listing_Standard list)
    {
        list.ColumnWidth += NestedIndent;
        list.Outdent(NestedIndent);
    }

    // Lists parts switched back to the base game's version after an error, with a button to turn each back on.
    private static void DrawFailedParts(Listing_Standard list)
    {
        bool any = false;
        for (int i = 0; i < UiParts.Count; i++)
        {
            UiPart part = (UiPart)i;
            if (UiParts.Failure(part) is not { } failure)
            {
                continue;
            }

            if (!any)
            {
                any = true;
                SettingsWidgets.Subheader(list, TextCache.Key("VUIP.PartsFailedSection"));
            }

            SettingsWidgets.StatusLabel(list, TextCache.Key("VUIP.PartFailed", UiParts.Label(part), failure));
            if (SettingsWidgets.Button(list, TextCache.Key("VUIP.PartRestore", UiParts.Label(part).UncapitalizeFirst())))
            {
                UiParts.Restore(part);
            }
        }

        if (any)
        {
            list.Gap(8f);
        }
    }

    private void DrawHud(Listing_Standard list)
    {
        string? hudLocked = HudLocked;
        SettingsWidgets.Subheader(list, TextCache.Key("VUIP.HudGeneral"));
        Settings.hudWidth = Mathf.Round(SettingsWidgets.Slider(list, TextCache.Key("VUIP.HudWidth", ((int)Settings.hudWidth).ToStringCached()),
            Settings.hudWidth, MinHudWidth, MaxHudWidth, TextCache.Key("VUIP.HudWidthTip"), hudLocked));
        int opacityPercent = Mathf.RoundToInt(Settings.barBackgroundOpacity * 100f);
        float opacity = SettingsWidgets.Slider(list, TextCache.Key("VUIP.BarOpacity", opacityPercent.ToStringCached()),
            Settings.barBackgroundOpacity, 0f, 1f, TextCache.Key("VUIP.BarOpacityTip"), hudLocked);
        Settings.barBackgroundOpacity = Mathf.Clamp01(Mathf.Round(opacity * 100f) / 100f);
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.ReverseOrder"), ref Settings.reverseNotificationOrder, TextCache.Key("VUIP.ReverseOrderTip"), hudLocked);
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.RightAlignHudText"), ref Settings.rightAlignHudText, TextCache.Key("VUIP.RightAlignHudTextTip"), hudLocked);

        SettingsWidgets.Subheader(list, TextCache.Key("VUIP.HudAlerts"));
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.StaticLetters"), ref Settings.staticLetters, TextCache.Key("VUIP.StaticLettersTip"), hudLocked);
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.WrapText"), ref Settings.wrapText, TextCache.Key("VUIP.WrapTextTip"), hudLocked);
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.WrapLetterText"), ref Settings.wrapLetterText, TextCache.Key("VUIP.WrapLetterTextTip"), hudLocked);
        // 0 means no limit.
        string slotsValue = Settings.maxLetterSlots == 0 ? TextCache.Key("VUIP.MaxLetterSlotsNone") : Settings.maxLetterSlots.ToStringCached();
        Settings.maxLetterSlots = Mathf.RoundToInt(SettingsWidgets.Slider(list, TextCache.Key("VUIP.MaxLetterSlots", slotsValue),
            Settings.maxLetterSlots, 0f, MaxLetterSlots, TextCache.Key("VUIP.MaxLetterSlotsTip"), hudLocked));

        SettingsWidgets.Subheader(list, TextCache.Key("VUIP.HudDateTemp"));
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.OutdoorTemperature"), ref Settings.outdoorTemperature, TextCache.Key("VUIP.OutdoorTemperatureTip"), hudLocked);
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.ColorTemperature"), ref Settings.colorTemperature, ColorTemperatureTip(), hudLocked);
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.ColorDayNight"), ref Settings.colorDayNight, TextCache.Key("VUIP.ColorDayNightTip"), hudLocked);
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.ShowPreciseTime"), ref Settings.showPreciseTime, TextCache.Key("VUIP.ShowPreciseTimeTip"), hudLocked);
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.ShowColonyDay"), ref Settings.showColonyDay, TextCache.Key("VUIP.ShowColonyDayTip"), hudLocked);
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.ShowColonyWealth"), ref Settings.showColonyWealth, TextCache.Key("VUIP.ShowColonyWealthTip"), hudLocked);

        SettingsWidgets.Subheader(list, TextCache.Key("VUIP.HudTimeSpeed"));
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.HideSpeedButtons"), ref Settings.hideSpeedButtons, TextCache.Key("VUIP.HideSpeedButtonsTip"), hudLocked);
        bool ultrafastWasDisabled = Settings.disableUltrafast;
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.DisableUltrafast"), ref Settings.disableUltrafast, TextCache.Key("VUIP.DisableUltrafastTip"), hudLocked);
        if (Settings.disableUltrafast && !ultrafastWasDisabled)
        {
            TimeSpeedControls.DropUltrafastIfDisabled();
        }

        string eventLabel = TextCache.Key("VUIP.EventSpeedSetting", TimeSpeedControls.EventSpeedLabel(Settings.eventSpeedMode));
        if (hudLocked != null)
        {
            SettingsWidgets.Button(list, eventLabel, hudLocked);
        }
        else
        {
            Rect eventRect = list.GetRect(30f);
            if (Widgets.ButtonText(eventRect, eventLabel))
            {
                TimeSpeedControls.ShowEventSpeedMenu();
            }

            TooltipHandler.TipRegion(eventRect, TextCache.Key("VUIP.EventSpeedTip"));
            list.Gap(list.verticalSpacing);
        }

        SettingsWidgets.AdvancedToggle(list, ref speedAdvancedExpanded, hudLocked);
        if (speedAdvancedExpanded)
        {
            BeginNested(list);
            Settings.speedNormal = DrawSpeedSlider(list, "VUIP.SpeedNormal", Settings.speedNormal, 0.1f, 3f, hudLocked);
            Settings.speedFast = DrawSpeedSlider(list, "VUIP.SpeedFast", Settings.speedFast, 0.1f, 6f, hudLocked);
            Settings.speedSuperfast = DrawSpeedSlider(list, "VUIP.SpeedSuperfast", Settings.speedSuperfast, 0.1f, 15f, hudLocked);
            // With ultrafast hidden its key only works in development mode.
            string? ultrafastLocked = hudLocked ?? (Settings.disableUltrafast && !Prefs.DevMode
                ? TextCache.Key("VUIP.RequiresSettingOff", TextCache.Key("VUIP.DisableUltrafast"))
                : null);
            Settings.speedUltrafast = DrawSpeedSlider(list, "VUIP.SpeedUltrafast", Settings.speedUltrafast, 0.1f, 150f, ultrafastLocked);
            EndNested(list);
        }

        SettingsWidgets.Subheader(list, TextCache.Key("VUIP.HudPlayButtons"));
        DrawPlayButtonSummary(list, hudLocked);
    }

    private static void DrawAlerts(Listing_Standard list)
    {
        string? hudLocked = HudLocked;
        string? alertsLocked = StepAside.Reason(SteppedAsideFeature.Alerts);
        SettingsWidgets.Subheader(list, TextCache.Key("VUIP.NotificationsAdded"));
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.ShowBleedingOutAlert"), ref Settings.showBleedingOutAlert, TextCache.Key("VUIP.ShowBleedingOutAlertTip"), alertsLocked);
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.ShowHostilesPresentAlert"), ref Settings.showHostilesPresentAlert, TextCache.Key("VUIP.ShowHostilesPresentAlertTip"), alertsLocked);
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.ShowTraderPresentAlert"), ref Settings.showTraderPresentAlert, TextCache.Key("VUIP.ShowTraderPresentAlertTip"), alertsLocked);
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.ShowBatteriesLowAlert"), ref Settings.showBatteriesLowAlert, TextCache.Key("VUIP.ShowBatteriesLowAlertTip"), alertsLocked);
        string? batteryLocked = alertsLocked ?? (Settings.showBatteriesLowAlert ? null : SettingsWidgets.RequiresSetting("VUIP.ShowBatteriesLowAlert"));
        BeginNested(list);
        Settings.batteryLowPercent = Mathf.Round(SettingsWidgets.Slider(list,
            TextCache.Key("VUIP.BatteryLowPercent", ((int)Settings.batteryLowPercent).ToStringCached()),
            Settings.batteryLowPercent, 1f, 99f, TextCache.Key("VUIP.BatteryLowPercentTip"), batteryLocked));
        Settings.batteryLowHours = Mathf.Round(SettingsWidgets.Slider(list,
            TextCache.Key("VUIP.BatteryLowHours", ((int)Settings.batteryLowHours).ToStringCached()),
            Settings.batteryLowHours, 1f, 24f, TextCache.Key("VUIP.BatteryLowHoursTip"), batteryLocked));
        EndNested(list);

        SettingsWidgets.Subheader(list, TextCache.Key("VUIP.NotificationsVanilla"));
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.HideLockedResearchBenchAlert"), ref Settings.hideLockedResearchBenchAlert, TextCache.Key("VUIP.HideLockedResearchBenchAlertTip"), alertsLocked);

        // Saved snoozes apply with the custom HUD off, so only the days slider, used by the HUD's right-click, needs it.
        SettingsWidgets.Subheader(list, TextCache.Key("VUIP.NotificationsSnooze"));
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.EnableSnooze"), ref Settings.enableSnooze, TextCache.Key("VUIP.EnableSnoozeTip"));
        BeginNested(list);
        Settings.snoozeDays = Mathf.Clamp(Mathf.RoundToInt(SettingsWidgets.Slider(list,
            TextCache.Key("VUIP.SnoozeDays", Settings.snoozeDays.ToStringCached()), Settings.snoozeDays, 1f, 15f, TextCache.Key("VUIP.SnoozeDaysTip"),
            hudLocked ?? (Settings.enableSnooze ? null : SettingsWidgets.RequiresSetting("VUIP.EnableSnooze")))), 1, 15);
        EndNested(list);
        if (SettingsWidgets.Button(list, TextCache.Key("VUIP.ClearSnoozes")))
        {
            if (Current.ProgramState == ProgramState.Playing && SnoozeTracker.Current() is SnoozeTracker tracker)
            {
                int count = tracker.ClearAll();
                Messages.Message("VUIP.ClearSnoozesDone".Translate(count), MessageTypeDefOf.PositiveEvent, historical: false);
            }
            else
            {
                Messages.Message("VUIP.ClearSnoozesNeedGame".Translate(), MessageTypeDefOf.RejectInput, historical: false);
            }
        }

        // Changes the letters themselves, so it works with or without the custom HUD.
        SettingsWidgets.Subheader(list, TextCache.Key("VUIP.LettersSection"));
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.RaidLetterStrategy"), ref Settings.raidLetterStrategy, TextCache.Key("VUIP.RaidLetterStrategyTip"));
        string? threatPointsLocked = StepAside.Reason(SteppedAsideFeature.ThreatPoints);
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.ThreatPointsInText"), ref Settings.threatPointsInText, TextCache.Key("VUIP.ThreatPointsInTextTip"), threatPointsLocked);
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.ThreatPointsInLabel"), ref Settings.threatPointsInLabel, TextCache.Key("VUIP.ThreatPointsInLabelTip"), threatPointsLocked);
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.ThreatPointsFriendly"), ref Settings.threatPointsFriendly, TextCache.Key("VUIP.ThreatPointsFriendlyTip"), threatPointsLocked);
    }

    private static void DrawInspect(Listing_Standard list)
    {
        SettingsWidgets.Subheader(list, TextCache.Key("VUIP.InspectLayoutSection"));
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.InspectListView"), ref Settings.inspectListView, TextCache.Key("VUIP.InspectListViewTip"));
        string? sizeLocked = Settings.inspectListView ? null : SettingsWidgets.RequiresSetting("VUIP.InspectListView");
        BeginNested(list);
        Settings.inspectTextSize = Mathf.RoundToInt(SettingsWidgets.Slider(list,
            TextCache.Key("VUIP.InspectTextSize", Settings.inspectTextSize.ToStringCached(), ReadoutFont.BaseSize.ToStringCached()),
            Settings.inspectTextSize, ReadoutFont.MinSize, ReadoutFont.MaxSize, TextCache.Key("VUIP.InspectTextSizeTip"), sizeLocked));
        EndNested(list);

        SettingsWidgets.Subheader(list, TextCache.Key("VUIP.ObjectPaneSection"));
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.WorkbenchPaneEnabled"), ref Settings.workbenchPaneEnabled, TextCache.Key("VUIP.WorkbenchPaneEnabledTip"));
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.PowerPaneEnabled"), ref Settings.powerPaneEnabled, TextCache.Key("VUIP.PowerPaneEnabledTip"));
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.StoragePaneEnabled"), ref Settings.storagePaneEnabled, TextCache.Key("VUIP.StoragePaneEnabledTip"));
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.BuildingPaneEnabled"), ref Settings.buildingPaneEnabled, TextCache.Key("VUIP.BuildingPaneEnabledTip"));
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.ItemPaneEnabled"), ref Settings.itemPaneEnabled, TextCache.Key("VUIP.ItemPaneEnabledTip"));
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.PlantPaneEnabled"), ref Settings.plantPaneEnabled, TextCache.Key("VUIP.PlantPaneEnabledTip"));
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.GrowingZonePaneEnabled"), ref Settings.growingZonePaneEnabled, TextCache.Key("VUIP.GrowingZonePaneEnabledTip"));
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.WorldPaneEnabled"), ref Settings.worldPaneEnabled, TextCache.Key("VUIP.WorldPaneEnabledTip"));
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.ShowWildAnimalYields"), ref Settings.showWildAnimalYields, TextCache.Key("VUIP.ShowWildAnimalYieldsTip"));
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.ShowRecreationType"), ref Settings.showRecreationType, TextCache.Key("VUIP.ShowRecreationTypeTip"));
    }

    private static void DrawPawnPane(Listing_Standard list)
    {
        string? locked = StepAside.Reason(SteppedAsideFeature.PawnPane) ?? (Settings.pawnPaneEnabled ? null : SettingsWidgets.RequiresSetting("VUIP.PawnPaneEnabled"));
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.PawnPaneOtherPawns"), ref Settings.pawnPaneOtherPawns, TextCache.Key("VUIP.PawnPaneOtherPawnsTip"), locked);

        SettingsWidgets.Subheader(list, TextCache.Key("VUIP.PawnPaneContentSection"));
        string? armorLocked = locked ?? (PawnReadout.ArmorUnavailable ? TextCache.Key("VUIP.PawnPaneArmorCombatExtended") : null);
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.PawnPaneShowArmor"), ref Settings.pawnPaneShowArmor, TextCache.Key("VUIP.PawnPaneShowArmorTip"), armorLocked);
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.PawnPaneShowSpeed"), ref Settings.pawnPaneShowSpeed, TextCache.Key("VUIP.PawnPaneShowSpeedTip"), locked);
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.PawnPaneShowDps"), ref Settings.pawnPaneShowDps, TextCache.Key("VUIP.PawnPaneShowDpsTip"), locked);
        Settings.pawnPaneNeedThreshold = Mathf.Round(SettingsWidgets.Slider(list,
            TextCache.Key("VUIP.PawnPaneNeedThreshold", ((int)Settings.pawnPaneNeedThreshold).ToStringCached()),
            Settings.pawnPaneNeedThreshold, 0f, 100f, TextCache.Key("VUIP.PawnPaneNeedThresholdTip"), locked));
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.PawnPaneShowSkills"), ref Settings.pawnPaneShowSkills, TextCache.Key("VUIP.PawnPaneShowSkillsTip"), locked);
        string? skillsLocked = locked ?? (Settings.pawnPaneShowSkills ? null : SettingsWidgets.RequiresSetting("VUIP.PawnPaneShowSkills"));
        BeginNested(list);
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.PawnPaneSkillStats"), ref Settings.pawnPaneSkillStats, TextCache.Key("VUIP.PawnPaneSkillStatsTip"), skillsLocked);
        string? expertiseLocked = skillsLocked ?? (SkillTooltip.SkillsExpandedActive ? null : TextCache.Key("VUIP.PawnPaneSkillExpertiseMissing"));
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.PawnPaneSkillExpertise"), ref Settings.pawnPaneSkillExpertise, TextCache.Key("VUIP.PawnPaneSkillExpertiseTip"), expertiseLocked);
        Settings.pawnPaneWidth = Mathf.Round(SettingsWidgets.Slider(list,
            TextCache.Key("VUIP.PawnPaneWidth", ((int)Settings.pawnPaneWidth).ToStringCached()),
            Settings.pawnPaneWidth, PawnReadout.MinPaneWidth, PawnReadout.MaxPaneWidth, TextCache.Key("VUIP.PawnPaneWidthTip"), skillsLocked));
        EndNested(list);
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.PawnPaneColorHealthBar"), ref Settings.pawnPaneColorHealthBar, TextCache.Key("VUIP.PawnPaneColorHealthBarTip"), locked);
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.PawnPaneColorMoodBar"), ref Settings.pawnPaneColorMoodBar, TextCache.Key("VUIP.PawnPaneColorMoodBarTip"), locked);

        SettingsWidgets.Subheader(list, TextCache.Key("VUIP.PawnPaneButtonsSection"));
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.PawnPaneShowSelfTend"), ref Settings.pawnPaneShowSelfTend, TextCache.Key("VUIP.PawnPaneShowSelfTendTip"), locked);
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.PawnPaneShowIdentity"), ref Settings.pawnPaneShowIdentity, TextCache.Key("VUIP.PawnPaneShowIdentityTip"), locked);
    }

    private static void DrawPawnTables(Listing_Standard list)
    {
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.ShowShiftScheduleArrows"), ref Settings.showShiftScheduleArrows, TextCache.Key("VUIP.ShowShiftScheduleArrowsTip"));
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.ShowScheduleTimeLine"), ref Settings.showScheduleTimeLine, TextCache.Key("VUIP.ShowScheduleTimeLineTip"),
            StepAside.Reason(SteppedAsideFeature.ScheduleTimeLine));
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.ShiftClickAssignAreaToAll"), ref Settings.shiftClickAssignAreaToAll, TextCache.Key("VUIP.ShiftClickAssignAreaToAllTip"));
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.GroupAnimalsBySpecies"), ref Settings.groupAnimalsBySpecies, TextCache.Key("VUIP.GroupAnimalsBySpeciesTip"),
            GroupedPawnsListsCompat.Handles(PawnTableDefOf.Animals) ? GroupedPawnsListsCompat.Reason : null);
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.GroupWildlifeBySpecies"), ref Settings.groupWildlifeBySpecies, TextCache.Key("VUIP.GroupWildlifeBySpeciesTip"),
            GroupedPawnsListsCompat.Handles(PawnTableDefOf.Wildlife) ? GroupedPawnsListsCompat.Reason : null);
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.ShowMeatColumn"), ref Settings.showMeatColumn, TextCache.Key("VUIP.ShowMeatColumnTip"));
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.ShowLeatherColumn"), ref Settings.showLeatherColumn, TextCache.Key("VUIP.ShowLeatherColumnTip"));
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.HighlightCurrentWork"), ref Settings.highlightCurrentWork, TextCache.Key("VUIP.HighlightCurrentWorkTip"));

        SettingsWidgets.Subheader(list, TextCache.Key("VUIP.DefaultPawnSettingsSection"));
        DrawDefaultSetting(list, "VUIP.ApplyDefaultSchedule", ref Settings.applyDefaultSchedule,
            DefaultSchedule.IsSet(false), DefaultSchedule.IsSet(true), "VUIP.ClearDefaultSchedule", "VUIP.ClearDefaultScheduleSlave", "VUIP.DefaultScheduleNone", DefaultSchedule.Clear);
        DrawDefaultSetting(list, "VUIP.ApplyDefaultWorkPriorities", ref Settings.applyDefaultWorkPriorities,
            DefaultWorkPriorities.IsSet(false), DefaultWorkPriorities.IsSet(true), "VUIP.ClearDefaultWorkPriorities", "VUIP.ClearDefaultWorkPrioritiesSlave", "VUIP.DefaultWorkPrioritiesNone", DefaultWorkPriorities.Clear);
        DrawDefaultSetting(list, "VUIP.ApplyDefaultAssignments", ref Settings.applyDefaultAssignments,
            DefaultAssignments.IsSet(false), DefaultAssignments.IsSet(true), "VUIP.ClearDefaultAssignments", "VUIP.ClearDefaultAssignmentsSlave", "VUIP.DefaultAssignmentsNone", DefaultAssignments.Clear);
    }

    private void DrawMapTools(Listing_Standard list)
    {
        SettingsWidgets.Subheader(list, TextCache.Key("VUIP.ResourceReadoutSection"));
        DrawResourceReadout(list);

        SettingsWidgets.Subheader(list, TextCache.Key("VUIP.StorageFilterSection"));
        DrawStorageFilter(list);

        SettingsWidgets.Subheader(list, TextCache.Key("VUIP.OverlaysSection"));
        bool fertilityWasOn = Settings.autoGrowingZoneFertility;
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.AutoGrowingZoneFertility"), ref Settings.autoGrowingZoneFertility, TextCache.Key("VUIP.AutoGrowingZoneFertilityTip"));
        if (fertilityWasOn && !Settings.autoGrowingZoneFertility)
        {
            DesignatorOverlay.GrowingZoneFertility.Restore();
        }

        bool terrainWasOn = Settings.autoBuildTerrainAffordance;
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.AutoBuildTerrainAffordance"), ref Settings.autoBuildTerrainAffordance, TextCache.Key("VUIP.AutoBuildTerrainAffordanceTip"));
        if (terrainWasOn && !Settings.autoBuildTerrainAffordance)
        {
            DesignatorOverlay.BuildTerrainAffordance.Restore();
        }

        SettingsWidgets.Subheader(list, TextCache.Key("VUIP.MaterialMenuSection"));
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.DimShortMaterials"), ref Settings.dimShortMaterials, TextCache.Key("VUIP.DimShortMaterialsTip"));

        SettingsWidgets.Subheader(list, TextCache.Key("VUIP.QuickDialSection"));
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.QuickDialEnabled"), ref Settings.quickDial, TextCache.Key("VUIP.QuickDialEnabledTip"), QuickDialCompat.Reason());
        BeginNested(list);
        SettingsWidgets.StatusLabel(list, TextCache.Key("VUIP.QuickDialSummary", Settings.quickDialFavorites.Count.ToStringCached()));
        if (SettingsWidgets.Button(list, TextCache.Key("VUIP.QuickDialFavorites"), Settings.quickDial ? null : SettingsWidgets.RequiresSetting("VUIP.QuickDialEnabled")))
        {
            Find.WindowStack.Add(new Dialog_QuickDialFavorites());
        }

        EndNested(list);

        SettingsWidgets.Subheader(list, TextCache.Key("VUIP.SearchSection"));
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.GroupSearchResults"), ref Settings.groupSearchResults, TextCache.Key("VUIP.GroupSearchResultsTip"));
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.WorldSearchHighlight"), ref Settings.worldSearchHighlight, TextCache.Key("VUIP.WorldSearchHighlightTip"));
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.WorldSearchAllTiles"), ref Settings.worldSearchAllTiles, TextCache.Key("VUIP.WorldSearchAllTilesTip"));
        BeginNested(list);
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.WorldSearchAdvanced"), ref Settings.worldSearchAdvanced, TextCache.Key("VUIP.WorldSearchAdvancedTip"),
            Settings.worldSearchAllTiles ? null : SettingsWidgets.RequiresSetting("VUIP.WorldSearchAllTiles"));
        EndNested(list);
    }

    private void DrawResourceReadout(Listing_Standard list)
    {
        if (ResourceReadoutTweaks.HandedOver)
        {
            SettingsWidgets.StatusLabel(list, StepAside.Reason(SteppedAsideFeature.ResourceReadout) ?? string.Empty);
            return;
        }

        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.EditResourceReadout"), ref Settings.editResourceReadout, TextCache.Key("VUIP.EditResourceReadoutTip"));
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.ShowZeroResources"), ref Settings.showZeroResources, TextCache.Key("VUIP.ShowZeroResourcesTip"));
        bool countHidden = Settings.countHiddenInTotals;
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.CountHiddenInTotals"), ref Settings.countHiddenInTotals, TextCache.Key("VUIP.CountHiddenInTotalsTip"));
        if (countHidden != Settings.countHiddenInTotals)
        {
            ResourceReadoutTweaks.NotifyChanged();
        }

        SettingsWidgets.AdvancedToggle(list, ref readoutAdvancedExpanded);
        if (!readoutAdvancedExpanded)
        {
            return;
        }

        BeginNested(list);
        if (!ResourceReadoutTweaks.HasCustomOrder && Settings.resourceHidden.Count == 0 && Settings.resourceCountAll.Count == 0)
        {
            SettingsWidgets.StatusLabel(list, TextCache.Key("VUIP.ResourceReadoutUnchanged"));
        }

        if (ResourceReadoutTweaks.HasCustomOrder && SettingsWidgets.Button(list, TextCache.Key("VUIP.ResetResourceOrder")))
        {
            ResourceReadoutTweaks.ResetOrder();
        }

        if (Settings.resourceHidden.Count > 0
            && SettingsWidgets.Button(list, TextCache.Key("VUIP.ShowHiddenResourcesCount", Settings.resourceHidden.Count.ToStringCached())))
        {
            ResourceReadoutTweaks.ShowAllHidden();
        }

        if (Settings.resourceCountAll.Count > 0
            && SettingsWidgets.Button(list, TextCache.Key("VUIP.ClearResourceCountAll", Settings.resourceCountAll.Count.ToStringCached())))
        {
            ResourceReadoutTweaks.ClearCountAll();
        }

        EndNested(list);
    }

    private void DrawStorageFilter(Listing_Standard list)
    {
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.CollapseFilterCategories"), ref Settings.collapseFilterCategoriesByDefault, TextCache.Key("VUIP.CollapseFilterCategoriesTip"));
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.FocusStorageSearch"), ref Settings.focusStorageSearch, TextCache.Key("VUIP.FocusStorageSearchTip"));
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.ResizeFilterTab"), ref Settings.resizeFilterTab, TextCache.Key("VUIP.ResizeFilterTabTip"));
        string? locked = Settings.resizeFilterTab ? null : SettingsWidgets.RequiresSetting("VUIP.ResizeFilterTab");
        BeginNested(list);
        SettingsWidgets.AdvancedToggle(list, ref filterSizeExpanded, locked);
        if (filterSizeExpanded)
        {
            Rect row = list.GetRect(28f);
            Rect left = row.LeftHalf().ContractedBy(4f, 0f);
            Rect right = row.RightHalf().ContractedBy(4f, 0f);
            DrawSizeField(left, "VUIP.FilterTabWidth", ref Settings.filterTabWidth, ref filterTabWidthBuffer, 300f, 1200f, locked);
            DrawSizeField(right, "VUIP.FilterTabHeight", ref Settings.filterTabHeight, ref filterTabHeightBuffer, 300f, 1600f, locked);
            list.Gap(6f);
        }

        EndNested(list);
    }

    // Applies typed text only on Enter or losing focus, so partly typed numbers aren't clamped.
    private static void DrawSizeField(Rect rect, string labelKey, ref float value, ref string? buffer, float min, float max, string? lockedReason)
    {
        Rect labelRect = rect.LeftHalf();
        Rect fieldRect = rect.RightHalf();
        Color old = GUI.color;
        if (lockedReason != null)
        {
            GUI.color = Widgets.InactiveColor;
        }

        Text.Anchor = TextAnchor.MiddleLeft;
        Widgets.Label(labelRect, TextCache.Key(labelKey));
        if (lockedReason != null)
        {
            Widgets.DrawBox(fieldRect);
            Widgets.Label(fieldRect.ContractedBy(4f, 0f), ((int)value).ToStringCached());
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = old;
            TooltipHandler.TipRegion(rect, lockedReason);
            buffer = null;
            return;
        }

        Text.Anchor = TextAnchor.UpperLeft;
        buffer ??= ((int)value).ToStringCached();
        GUI.SetNextControlName(labelKey);
        buffer = Widgets.TextField(fieldRect, buffer);

        bool focused = GUI.GetNameOfFocusedControl() == labelKey;
        bool committed = focused && Event.current.type == EventType.KeyDown
            && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter);
        if (focused && !committed)
        {
            return;
        }

        if (float.TryParse(buffer, out float parsed))
        {
            float clamped = Mathf.Round(Mathf.Clamp(parsed, min, max));
            if (clamped == parsed && clamped == value)
            {
                return;
            }

            value = clamped;
        }

        buffer = ((int)value).ToStringCached();
    }

    private static void DrawKeys(Listing_Standard list)
    {
        SettingsWidgets.Subheader(list, TextCache.Key("VUIP.KeybindsSection"));
        SettingsWidgets.Checkbox(list, KeybindLabel("VUIP.EnableUnforbidAllHotkey", VUIPDefOf.VUIP_UnforbidAll), ref Settings.enableUnforbidAllHotkey,
            TextCache.Key("VUIP.EnableUnforbidAllHotkeyTip"), StepAside.Reason(SteppedAsideFeature.UnforbidAllHotkey));
        SettingsWidgets.Checkbox(list, KeybindLabel("VUIP.EnableTemperatureOverlayHotkey", VUIPDefOf.VUIP_ToggleTemperatureOverlay), ref Settings.enableTemperatureOverlayHotkey,
            TextCache.Key("VUIP.EnableTemperatureOverlayHotkeyTip"));
        SettingsWidgets.Checkbox(list, KeybindLabel("VUIP.EnableDevModeHotkey", VUIPDefOf.VUIP_ToggleDevMode), ref Settings.enableDevModeHotkey,
            TextCache.Key("VUIP.EnableDevModeHotkeyTip"));

        SettingsWidgets.Subheader(list, TextCache.Key("VUIP.ColonistBarSection"));
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.ShiftColonistBarInDevMode"), ref Settings.shiftColonistBarInDevMode, TextCache.Key("VUIP.ShiftColonistBarInDevModeTip"));
        BeginNested(list);
        Settings.colonistBarDevOffset = Mathf.Round(SettingsWidgets.Slider(list,
            TextCache.Key("VUIP.ColonistBarDevOffset", ((int)Settings.colonistBarDevOffset).ToStringCached()),
            Settings.colonistBarDevOffset, 0f, 48f, TextCache.Key("VUIP.ColonistBarDevOffsetTip"),
            Settings.shiftColonistBarInDevMode ? null : SettingsWidgets.RequiresSetting("VUIP.ShiftColonistBarInDevMode")));
        EndNested(list);
    }

    // The option's label with the key it is bound to, as set in the game's keyboard options.
    private static string KeybindLabel(string labelKey, KeyBindingDef def)
    {
        int generation = TextCache.Generation;
        if (generation != keyNamesGeneration)
        {
            keyNamesGeneration = generation;
            KeyNames.Clear();
        }

        KeyCode code = KeyPrefs.KeyPrefsData.GetBoundKeyCode(def, KeyPrefs.BindingSlot.A);
        if (!KeyNames.TryGetValue((int)code, out string? key))
        {
            key = code.ToStringReadable();
            KeyNames[(int)code] = key;
        }

        return TextCache.Key("VUIP.KeybindWithAssignedKey", TextCache.Key(labelKey), key);
    }

    private static void DrawMainButtonSummary(Listing_Standard list)
    {
        MainButtonLayout.EnsureInitialized();
        int dropdown = 0;
        int hidden = 0;
        foreach (MainButtonLayoutEntry entry in Settings.mainButtons)
        {
            if (MainButtonLayout.IsMenu(entry) || MainButtonLayout.DefOf(entry) == null)
            {
                continue;
            }

            if (entry.placement == MainButtonPlacement.Dropdown)
            {
                dropdown++;
            }
            else if (entry.placement == MainButtonPlacement.Hidden)
            {
                hidden++;
            }
        }

        SettingsWidgets.StatusLabel(list, TextCache.Key("VUIP.MainBarSummary", dropdown.ToStringCached(), hidden.ToStringCached()));
        if (SettingsWidgets.Button(list, TextCache.Key("VUIP.ConfigureMainBar")))
        {
            Find.WindowStack.Add(new Dialog_MainButtonSettings());
        }
    }

    private static void DrawNewGame(Listing_Standard list)
    {
        SettingsWidgets.Subheader(list, TextCache.Key("VUIP.TitleScreenSection"));
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.ShowContinueButton"), ref Settings.showContinueButton, TextCache.Key("VUIP.ShowContinueButtonTip"));
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.HideTutorialButton"), ref Settings.hideTutorialButton, TextCache.Key("VUIP.HideTutorialButtonTip"));

        SettingsWidgets.Subheader(list, TextCache.Key("VUIP.ScenarioSection"));
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.SortScenarioListByTechLevel"), ref Settings.sortScenarioListByTechLevel, TextCache.Key("VUIP.SortScenarioListByTechLevelTip"));
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.ColorScenarioListByTechLevel"), ref Settings.colorScenarioListByTechLevel, TextCache.Key("VUIP.ColorScenarioListByTechLevelTip"));

        SettingsWidgets.Subheader(list, TextCache.Key("VUIP.DefaultNewGameSettingsSection"));
        string? newGameSteppedAside = StepAside.Reason(SteppedAsideFeature.NewGameDefaults);
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.EnableNewGameDefaults"), ref Settings.enableNewGameDefaults, TextCache.Key("VUIP.EnableNewGameDefaultsTip"), newGameSteppedAside);
        string? newGameLocked = newGameSteppedAside ?? (Settings.enableNewGameDefaults ? null : SettingsWidgets.RequiresSetting("VUIP.EnableNewGameDefaults"));
        BeginNested(list);
        SettingsWidgets.Checkbox(list, TextCache.Key("VUIP.RememberStoryteller"), ref Settings.rememberStoryteller, TextCache.Key("VUIP.RememberStorytellerTip"), newGameLocked);
        if (Settings.storytellerDefaults != null && SettingsWidgets.Button(list, TextCache.Key("VUIP.ClearStorytellerDefault"), newGameLocked))
        {
            Settings.storytellerDefaults = null;
            Instance.WriteSettings();
        }

        if (Settings.worldDefaults != null && SettingsWidgets.Button(list, TextCache.Key("VUIP.ClearWorldDefault"), newGameLocked))
        {
            Settings.worldDefaults = null;
            Instance.WriteSettings();
        }

        EndNested(list);

        SettingsWidgets.Subheader(list, TextCache.Key("VUIP.DefaultQuestRewardSettingsSection"));
        if (!QuestRewardDefaults.IsSet)
        {
            SettingsWidgets.StatusLabel(list, TextCache.Key("VUIP.QuestRewardDefaultsNone"));
        }
        else if (SettingsWidgets.Button(list, TextCache.Key("VUIP.ClearQuestRewardDefaults"), newGameSteppedAside))
        {
            QuestRewardDefaults.Clear();
        }
    }

    private static void DrawPlayButtonSummary(Listing_Standard list, string? lockedReason)
    {
        int mapVisible = PlayButtonFilter.CountVisible(world: false);
        int worldVisible = PlayButtonFilter.CountVisible(world: true);
        int mapHidden = Mathf.Max(0, PlayButtonFilter.MapButtons.Count - mapVisible);
        int worldHidden = Mathf.Max(0, PlayButtonFilter.WorldButtons.Count - worldVisible);
        SettingsWidgets.StatusLabel(list, TextCache.Key("VUIP.PlayButtonsSummary", mapHidden.ToStringCached(), worldHidden.ToStringCached()));
        if (SettingsWidgets.Button(list, TextCache.Key("VUIP.ConfigurePlayButtons"), lockedReason))
        {
            Find.WindowStack.Add(new Dialog_PlayButtonSettings());
        }
    }

    // The label key's "Tip" variant is the tooltip; the clear action takes true for the slave default.
    private static void DrawDefaultSetting(Listing_Standard list, string labelKey, ref bool enabled, bool isSet, bool isSlaveSet, string clearKey, string clearSlaveKey, string noneKey, Action<bool> clear)
    {
        string? steppedAside = StepAside.Reason(SteppedAsideFeature.ColonistDefaults);
        SettingsWidgets.Checkbox(list, TextCache.Key(labelKey), ref enabled, TextCache.Tip(labelKey), steppedAside);
        string? locked = steppedAside ?? (enabled ? null : SettingsWidgets.RequiresSetting(labelKey));
        BeginNested(list);
        if (!isSet && !isSlaveSet)
        {
            SettingsWidgets.StatusLabel(list, TextCache.Key(noneKey));
        }

        if (isSet && SettingsWidgets.Button(list, TextCache.Key(clearKey), locked))
        {
            clear(false);
        }

        if (isSlaveSet && SettingsWidgets.Button(list, TextCache.Key(clearSlaveKey), locked))
        {
            clear(true);
        }

        EndNested(list);
    }

    // The label key's "Tip" variant is the slider tooltip.
    private static float DrawSpeedSlider(Listing_Standard list, string labelKey, float value, float min, float max, string? lockedReason)
    {
        value = SettingsWidgets.Slider(list, TextCache.Key(labelKey, SpeedText(value)), value, min, max, TextCache.Tip(labelKey), lockedReason);
        return (float)Math.Round(value, 2);
    }

    private static void ResetHud()
    {
        Settings.enabled = true;
        Settings.hudWidth = AlertDrawer.DefaultBarWidth;
        Settings.barBackgroundOpacity = DefaultBarOpacity;
        Settings.reverseNotificationOrder = false;
        Settings.rightAlignHudText = false;
        Settings.staticLetters = false;
        Settings.wrapText = false;
        Settings.wrapLetterText = false;
        Settings.maxLetterSlots = 0;
        Settings.outdoorTemperature = true;
        Settings.colorTemperature = true;
        Settings.colorDayNight = true;
        Settings.showPreciseTime = true;
        Settings.showColonyDay = true;
        Settings.showColonyWealth = true;
        Settings.hideSpeedButtons = false;
        Settings.disableUltrafast = false;
        Settings.eventSpeedMode = EventSpeedMode.Normal;
        Settings.speedNormal = TimeSpeedControls.DefaultSpeedNormal;
        Settings.speedFast = TimeSpeedControls.DefaultSpeedFast;
        Settings.speedSuperfast = TimeSpeedControls.DefaultSpeedSuperfast;
        Settings.speedUltrafast = TimeSpeedControls.DefaultSpeedUltrafast;
        Settings.showPlayButtons.Clear();
        Settings.playButtonDefaults.Clear();
        Settings.playButtonsCollapsed = false;
        PlayButtonFilter.NotifyChanged();
    }

    private static void ResetAlerts()
    {
        Settings.showBleedingOutAlert = true;
        Settings.showHostilesPresentAlert = true;
        Settings.showTraderPresentAlert = true;
        Settings.showBatteriesLowAlert = true;
        Settings.batteryLowPercent = 20f;
        Settings.batteryLowHours = 6f;
        Settings.hideLockedResearchBenchAlert = true;
        Settings.enableSnooze = true;
        Settings.snoozeDays = 3;
        Settings.raidLetterStrategy = true;
        Settings.threatPointsInText = true;
        Settings.threatPointsInLabel = false;
        Settings.threatPointsFriendly = false;
    }

    private static void ResetInspect()
    {
        Settings.inspectListView = true;
        Settings.inspectTextSize = ReadoutFont.DefaultSize;
        Settings.workbenchPaneEnabled = true;
        Settings.powerPaneEnabled = true;
        Settings.storagePaneEnabled = true;
        Settings.buildingPaneEnabled = true;
        Settings.itemPaneEnabled = true;
        Settings.plantPaneEnabled = true;
        Settings.growingZonePaneEnabled = true;
        Settings.worldPaneEnabled = true;
        Settings.showWildAnimalYields = true;
        Settings.showRecreationType = true;
    }

    private static void ResetPawnPane()
    {
        Settings.pawnPaneEnabled = true;
        Settings.pawnPaneOtherPawns = true;
        Settings.pawnPaneShowArmor = true;
        Settings.pawnPaneShowSpeed = true;
        Settings.pawnPaneShowDps = true;
        Settings.pawnPaneNeedThreshold = 30f;
        Settings.pawnPaneShowSkills = true;
        Settings.pawnPaneSkillStats = true;
        Settings.pawnPaneSkillExpertise = true;
        Settings.pawnPaneWidth = PawnReadout.DefaultPaneWidth;
        Settings.pawnPaneColorHealthBar = true;
        Settings.pawnPaneColorMoodBar = true;
        Settings.pawnPaneShowSelfTend = true;
        Settings.pawnPaneShowIdentity = true;
        Settings.pawnPaneNeedsView = false;
    }

    private static void ResetGearTab()
    {
        Settings.gearTabEnabled = true;
        Settings.gearTabListView = false;
    }

    private static void ResetPawnTables()
    {
        Settings.showShiftScheduleArrows = true;
        Settings.showScheduleTimeLine = true;
        Settings.shiftClickAssignAreaToAll = true;
        Settings.groupAnimalsBySpecies = true;
        Settings.groupWildlifeBySpecies = true;
        Settings.showMeatColumn = true;
        Settings.showLeatherColumn = true;
        Settings.highlightCurrentWork = true;
        Settings.applyDefaultSchedule = true;
        Settings.defaultSchedule = null;
        Settings.defaultScheduleSlave = null;
        Settings.applyDefaultWorkPriorities = true;
        Settings.defaultWorkPriorities = null;
        Settings.defaultWorkPrioritiesSlave = null;
        Settings.applyDefaultAssignments = true;
        Settings.defaultAssignments = null;
        Settings.defaultAssignmentsSlave = null;
    }

    private static void ResetMapTools()
    {
        Settings.editResourceReadout = true;
        Settings.showZeroResources = false;
        Settings.countHiddenInTotals = true;
        Settings.resourceOrderSimple.Clear();
        Settings.resourceOrderCategorized.Clear();
        Settings.resourceCountAll.Clear();
        Settings.resourceParents.Clear();
        Settings.resourceHidden.Clear();
        ResourceReadoutTweaks.NotifyChanged();
        Settings.collapseFilterCategoriesByDefault = true;
        Settings.focusStorageSearch = false;
        Settings.resizeFilterTab = true;
        Settings.filterTabWidth = 460f;
        Settings.filterTabHeight = 560f;
        filterTabWidthBuffer = null;
        filterTabHeightBuffer = null;
        Settings.autoGrowingZoneFertility = true;
        Settings.autoBuildTerrainAffordance = true;
        Settings.dimShortMaterials = true;
        Settings.quickDial = true;
        Settings.groupSearchResults = true;
        Settings.worldSearchAllTiles = true;
        Settings.worldSearchAdvanced = true;
        Settings.worldSearchHighlight = true;
        Settings.worldSearchLimitRange = true;
        WorldSearchText.ResetSources();
    }

    private static void ResetKeys()
    {
        Settings.enableUnforbidAllHotkey = true;
        Settings.enableTemperatureOverlayHotkey = true;
        Settings.enableDevModeHotkey = true;
        Settings.shiftColonistBarInDevMode = true;
        Settings.colonistBarDevOffset = 12f;
    }

    private static void ResetNewGame()
    {
        Settings.hideTutorialButton = true;
        Settings.showContinueButton = true;
        Settings.sortScenarioListByTechLevel = true;
        Settings.colorScenarioListByTechLevel = true;
        Settings.enableNewGameDefaults = true;
        Settings.rememberStoryteller = true;
        Settings.storytellerDefaults = null;
        Settings.worldDefaults = null;
        QuestRewardDefaults.Clear();
    }
}
