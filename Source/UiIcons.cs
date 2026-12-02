using RimWorld;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

/// <summary>Every texture the mod draws, loaded once at startup; icons from the shared icon folder keep their file names.</summary>
[StaticConstructorOnStartup]
public static class UiIcons
{
    // The main bar's icon picker lists this folder, and saved layouts store paths in it, so it keeps this path.
    public const string IconFolder = "UI/Icons/MainButtons";

    public static readonly Texture2D AccountDetails = Get(IconFolder + "/account-details");
    public static readonly Texture2D AccountMultiplePlus = Get(IconFolder + "/account-multiple-plus");
    public static readonly Texture2D AlertCircle = Get(IconFolder + "/alert-circle");
    public static readonly Texture2D Bank = Get(IconFolder + "/bank");
    public static readonly Texture2D Battery40 = Get(IconFolder + "/battery-40");
    public static readonly Texture2D Bed = Get(IconFolder + "/bed");
    public static readonly Texture2D CalendarMonth = Get(IconFolder + "/calendar-month");
    public static readonly Texture2D ClipboardPulse = Get(IconFolder + "/clipboard-pulse");
    public static readonly Texture2D ClockTimeFour = Get(IconFolder + "/clock-time-four");
    public static readonly Texture2D Cog = Get(IconFolder + "/cog");
    public static readonly Texture2D Coffin = Get(IconFolder + "/coffin");
    public static readonly Texture2D Compass = Get(IconFolder + "/compass");
    public static readonly Texture2D FileTree = Get(IconFolder + "/file-tree");
    public static readonly Texture2D Finance = Get(IconFolder + "/finance");
    public static readonly Texture2D FlagVariant = Get(IconFolder + "/flag-variant");
    public static readonly Texture2D Flash = Get(IconFolder + "/flash");
    public static readonly Texture2D Flask = Get(IconFolder + "/flask");
    public static readonly Texture2D FlaskOutline = Get(IconFolder + "/flask-outline");
    public static readonly Texture2D FolderOpen = Get(IconFolder + "/folder-open");
    public static readonly Texture2D GarageVariant = Get(IconFolder + "/garage-variant");
    public static readonly Texture2D Hammer = Get(IconFolder + "/hammer");
    public static readonly Texture2D HospitalBox = Get(IconFolder + "/hospital-box");
    public static readonly Texture2D Magnify = Get(IconFolder + "/magnify");
    public static readonly Texture2D Needle = Get(IconFolder + "/needle");
    public static readonly Texture2D Palette = Get(IconFolder + "/palette");
    public static readonly Texture2D Ruler = Get(IconFolder + "/ruler");
    public static readonly Texture2D RulerSquareCompass = Get(IconFolder + "/ruler-square-compass");
    public static readonly Texture2D ScaleBalance = Get(IconFolder + "/scale-balance");
    public static readonly Texture2D ScriptText = Get(IconFolder + "/script-text");
    public static readonly Texture2D Shield = Get(IconFolder + "/shield");
    public static readonly Texture2D ShieldCrown = Get(IconFolder + "/shield-crown");
    public static readonly Texture2D ShieldSword = Get(IconFolder + "/shield-sword");
    public static readonly Texture2D SilverwareForkKnife = Get(IconFolder + "/silverware-fork-knife");
    public static readonly Texture2D Tea = Get(IconFolder + "/tea");
    public static readonly Texture2D TreasureChest = Get(IconFolder + "/treasure-chest");
    public static readonly Texture2D ViewHeadline = Get(IconFolder + "/view-headline");
    public static readonly Texture2D Water = Get(IconFolder + "/water");

    public static readonly Texture2D AtmosphereHumidity = Get("UI/Icons/Hud/atmosphere-humidity");
    public static readonly Texture2D AtmospherePressure = Get("UI/Icons/Hud/atmosphere-pressure");
    public static readonly Texture2D AtmosphereSoil = Get("UI/Icons/Hud/atmosphere-soil");
    public static readonly Texture2D AtmosphereWind = Get("UI/Icons/Hud/atmosphere-wind");

    public static readonly Texture2D ArmorDurability = Get("UI/VanillaUIPlus/ArmorDurability");
    public static readonly Texture2D AutoHuntSettings = Get("UI/VanillaUIPlus/AutoHuntSettings");
    public static readonly Texture2D DropdownArrow = Get("UI/VanillaUIPlus/DropdownArrow");
    public static readonly Texture2D NeedsView = Get("UI/VanillaUIPlus/NeedsView");
    public static readonly Texture2D ReadoutAtlas = Get("UI/VanillaUIPlus/PawnReadoutIcons");
    public static readonly Texture2D SelfTend = Get("UI/VanillaUIPlus/SelfTend");
    public static readonly Texture2D SelfTendOff = Get("UI/VanillaUIPlus/SelfTendOff");
    public static readonly Texture2D Ultrafast = Get("UI/VanillaUIPlus/TimeSpeedButton_Ultrafast");

    public static readonly Texture2D ArrowLeft = Get("UI/Widgets/ArrowLeft");
    public static readonly Texture2D ArrowRight = Get("UI/Widgets/ArrowRight");
    public static readonly Texture2D DrugSchedule = Get("UI/Icons/DrugPolicy/Schedule");
    public static readonly Texture2D FertilityOverlay = Get("UI/Buttons/ShowFertilityOverlay");
    public static readonly Texture2D Harvest = Get("UI/Designators/Harvest");
    public static readonly Texture2D MakeDefault = ContentFinder<Texture2D>.Get("UI/Buttons/MakeDefault", reportFailure: false) ?? TexButton.Save;
    public static readonly Texture2D NoCare = Get("UI/Icons/Medical/NoCare");
    public static readonly Texture2D NoMeds = Get("UI/Icons/Medical/NoMeds");
    public static readonly Texture2D PlantToGrow = Get("UI/Commands/SetPlantToGrow");
    public static readonly Texture2D TempReset = Get("UI/Commands/TempReset");

    private static Texture2D Get(string path) => ContentFinder<Texture2D>.Get(path);
}
