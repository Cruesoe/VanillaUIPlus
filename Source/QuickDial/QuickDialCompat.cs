using System;
using System.Linq;
using HarmonyLib;
using Verse;

namespace VanillaUIPlus;

/// <summary>UI Rethemed - Architect's favorites dial and Dubs Mint Menus' wheel can each take the same right-click; while either is on, the quick dial steps aside.</summary>
public static class QuickDialCompat
{
    private const string RethemedDial = "UIRethemed.Architect.FavouritesDial";
    private const string DubsMod = "DubsMintMenus.DubsMintMenusMod";

    private static bool resolved;
    private static Func<bool>? rethemedDialOn;
    private static Mod? dubsMod;
    private static AccessTools.FieldRef<Mod, ModSettings>? modSettings;
    private static AccessTools.FieldRef<object, bool>? dubsWheelOnRightClick;
    private static ModMetaData? lastTaker;
    private static string? lastReason;

    /// <summary>The mod whose own right-click wheel is on, or null.</summary>
    public static ModMetaData? TakenBy()
    {
        Resolve();
        try
        {
            if (rethemedDialOn != null && rethemedDialOn())
            {
                return OtherMods.Find(OtherMods.UIRethemedArchitect);
            }

            if (dubsMod != null && modSettings!(dubsMod) is { } settings && dubsWheelOnRightClick!(settings))
            {
                return OtherMods.Find(OtherMods.DubsMintMenus);
            }
        }
        catch (Exception exception)
        {
            Log.ErrorOnce($"[Vanilla UI+] Reading another mod's right-click wheel setting failed: {exception}", 0x5C1D07);
            rethemedDialOn = null;
            dubsMod = null;
        }

        return null;
    }

    /// <summary>The settings tooltip while another mod's wheel has the right-click, or null.</summary>
    public static string? Reason()
    {
        ModMetaData? taker = TakenBy();
        if (taker != lastTaker)
        {
            lastTaker = taker;
            lastReason = taker == null ? null : "VUIP.QuickDialSteppedAside".Translate(taker.Name).Resolve();
        }

        return lastReason;
    }

    private static void Resolve()
    {
        if (resolved)
        {
            return;
        }

        resolved = true;
        if (OtherMods.IsActive(OtherMods.UIRethemedArchitect))
        {
            rethemedDialOn = ReflectionGuard.Delegate<Func<bool>>(RethemedDial, "On", AccessTools.PropertyGetter(RethemedDial + ":On"));
        }

        if (OtherMods.IsActive(OtherMods.DubsMintMenus))
        {
            Type? modType = AccessTools.TypeByName(DubsMod);
            Type? settingsType = AccessTools.TypeByName("DubsMintMenus.Settings");
            dubsMod = modType == null ? null : LoadedModManager.ModHandles.FirstOrDefault(mod => mod.GetType() == modType);
            modSettings = ReflectionGuard.FieldRef<Mod, ModSettings>(nameof(Mod), "modSettings", AccessTools.Field(typeof(Mod), "modSettings"));
            dubsWheelOnRightClick = settingsType == null ? null
                : ReflectionGuard.FieldRef<object, bool>("DubsMintMenus.Settings", "WheelOnRightClick", AccessTools.Field(settingsType, "WheelOnRightClick"));
            if (!ReflectionGuard.Found(DubsMod, "instance", dubsMod) || modSettings == null || dubsWheelOnRightClick == null)
            {
                dubsMod = null;
            }
        }
    }
}
