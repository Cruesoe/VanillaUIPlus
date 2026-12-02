using System;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

/// <summary>Laptop Battery Status' line as a HUD bar; its own update, including its low-battery autosave, still runs first.</summary>
public static class LaptopBatteryReadout
{
    public const string PatchesType = "LaptopBatteryStatus.HarmonyPatches";
    private const string ModType = "LaptopBatteryStatus.LaptopBatteryStatusMod";
    private const string SettingsType = "LaptopBatteryStatus.LaptopBatteryStatusSettings";

    private static bool resolved;
    private static Action? updateValues;
    private static AccessTools.FieldRef<float>? percent;
    private static AccessTools.FieldRef<BatteryStatus>? status;
    private static AccessTools.FieldRef<object?>? settings;
    private static AccessTools.FieldRef<object, float>? warningOn;
    private static AccessTools.FieldRef<object, float>? criticalOn;
    private static AccessTools.FieldRef<object, bool>? greenCharging;
    private static AccessTools.FieldRef<object, bool>? grayFull;

    // Rebuilt when the shown percent, status or language changes.
    private static float lastPercent = float.NaN;
    private static BatteryStatus lastStatus;
    private static int lastGeneration = -1;
    private static string label = string.Empty;
    private static string tip = string.Empty;

    public static bool Resolve()
    {
        if (resolved)
        {
            return updateValues != null;
        }

        resolved = true;
        if (!OtherMods.IsActive(OtherMods.LaptopBatteryStatus))
        {
            return false;
        }

        Action? update = ReflectionGuard.Delegate<Action>(PatchesType, "UpdateValuesIfNeeded", AccessTools.Method(PatchesType + ":UpdateValuesIfNeeded"));
        percent = ReflectionGuard.StaticFieldRef<float>(PatchesType, "cachedBatteryPercent", AccessTools.Field(PatchesType + ":cachedBatteryPercent"));
        status = ReflectionGuard.StaticFieldRef<BatteryStatus>(PatchesType, "cachedBatteryStatus", AccessTools.Field(PatchesType + ":cachedBatteryStatus"));
        settings = ReflectionGuard.StaticFieldRef<object?>(ModType, "Settings", AccessTools.Field(ModType + ":Settings"));
        warningOn = ReflectionGuard.FieldRef<object, float>(SettingsType, "WarningOn", AccessTools.Field(SettingsType + ":WarningOn"));
        criticalOn = ReflectionGuard.FieldRef<object, float>(SettingsType, "CriticalOn", AccessTools.Field(SettingsType + ":CriticalOn"));
        greenCharging = ReflectionGuard.FieldRef<object, bool>(SettingsType, "GreenCharging", AccessTools.Field(SettingsType + ":GreenCharging"));
        grayFull = ReflectionGuard.FieldRef<object, bool>(SettingsType, "GrayFull", AccessTools.Field(SettingsType + ":GrayFull"));
        if (update == null || percent == null || status == null || settings == null
            || warningOn == null || criticalOn == null || greenCharging == null || grayFull == null)
        {
            return false;
        }

        updateValues = update;
        return true;
    }

    public static void Draw(ref float curBaseY)
    {
        object? current = settings!();
        if (current == null)
        {
            return;
        }

        updateValues!();
        float value = percent!();
        BatteryStatus state = status!();
        int generation = TextCache.Generation;
        if (value != lastPercent || state != lastStatus || generation != lastGeneration)
        {
            lastGeneration = generation;
            lastPercent = value;
            lastStatus = state;
            label = value < 0f ? "BS.NoBattery".Translate().Resolve() : "BS.CurrentPercent".Translate(value.ToStringPercent()).Resolve();
            tip = value < 0f || state == BatteryStatus.Unknown ? string.Empty : ("BS." + state).Translate().Resolve();
        }

        Text.Font = GameFont.Small;
        float lineHeight = Text.LineHeight;
        Rect bar = new Rect(UI.screenWidth - AlertDrawer.BarWidth, curBaseY - lineHeight, AlertDrawer.BarWidth, lineHeight);
        UiWidgets.HudBarBackground(bar);
        if (Mouse.IsOver(bar))
        {
            Widgets.DrawHighlight(bar);
            if (tip.Length > 0)
            {
                TooltipHandler.TipRegion(bar, tip);
            }
        }

        GUI.color = TextColor(current, value, state);
        Text.Anchor = TextAnchor.MiddleCenter;
        Widgets.Label(bar, label);
        Text.Anchor = TextAnchor.UpperLeft;
        GUI.color = Color.white;
        curBaseY -= lineHeight;
    }

    // Laptop Battery Status' own color rules: gray without a battery, yellow and red below its limits, green charging, gray full.
    private static Color TextColor(object settings, float value, BatteryStatus state)
    {
        if (value < 0f)
        {
            return UiStyle.Muted;
        }

        if (state == BatteryStatus.Charging && greenCharging!(settings))
        {
            return UiStyle.Good;
        }

        if (state == BatteryStatus.Full && grayFull!(settings))
        {
            return UiStyle.Muted;
        }

        if (value < criticalOn!(settings))
        {
            return UiStyle.Bad;
        }

        return value < warningOn!(settings) ? UiStyle.Warning : Color.white;
    }
}
