using UnityEngine;

namespace VanillaUIPlus;

/// <summary>Every color the mod draws with, matched to the base game's look.</summary>
public static class UiStyle
{
    public static readonly Color Muted = new Color(0.72f, 0.72f, 0.72f);
    public static readonly Color Good = new Color(0.57f, 0.76f, 0.48f);
    public static readonly Color Warning = new Color(1f, 0.8f, 0.35f);
    public static readonly Color Bad = new Color(0.9f, 0.37f, 0.43f);
    public static readonly Color IconTint = new Color(0.8f, 0.8f, 0.8f);

    // White at reduced strength, multiplied into GUI.color for icons and text that are off, hidden or secondary.
    public static readonly Color Faded = new Color(1f, 1f, 1f, 0.4f);
    public static readonly Color Disabled = new Color(1f, 1f, 1f, 0.5f);
    public static readonly Color Soft = new Color(1f, 1f, 1f, 0.6f);

    public static readonly Color Divider = new Color(1f, 1f, 1f, 0.15f);
    public static readonly Color DividerSoft = new Color(1f, 1f, 1f, 0.1f);
    public static readonly Color Border = new Color(1f, 1f, 1f, 0.2f);
    public static readonly Color CardBorder = new Color(0.36f, 0.42f, 0.45f, 0.8f);
    public static readonly Color CardFill = new Color(1f, 1f, 1f, 0.025f);
    public static readonly Color CellFill = new Color(1f, 1f, 1f, 0.05f);
    public static readonly Color RowAlt = new Color(1f, 1f, 1f, 0.04f);
    public static readonly Color BarTrack = new Color(0.06f, 0.08f, 0.08f);
    public static readonly Color LoadBar = new Color(0.35f, 0.45f, 0.55f);
    public static readonly Color LoadBarHeavy = new Color(0.75f, 0.6f, 0.2f);
    public static readonly Color LoadBarOver = new Color(0.75f, 0.25f, 0.2f);
    public static readonly Color HitPoints = new Color(0.55f, 0.55f, 0.55f, 0.8f);
    public static readonly Color GaugeBar = new Color(0.45f, 0.55f, 0.6f);
    public static readonly Color HitPointsLow = new Color(0.8f, 0.3f, 0.25f, 0.9f);

    // Gear slot borders by quality; normal quality uses CardBorder.
    public static readonly Color QualityAwful = new Color(0.55f, 0.32f, 0.28f);
    public static readonly Color QualityPoor = new Color(0.5f, 0.5f, 0.5f);
    public static readonly Color QualityGood = new Color(0.42f, 0.7f, 0.38f);
    public static readonly Color QualityExcellent = new Color(0.35f, 0.58f, 0.88f);
    public static readonly Color QualityMasterwork = new Color(0.68f, 0.45f, 0.88f);
    public static readonly Color QualityLegendary = new Color(0.95f, 0.66f, 0.22f);

    public static readonly Color Selected = new Color(0.22f, 0.50f, 0.82f, 0.95f);
    public static readonly Color DropLine = new Color(0.45f, 0.78f, 1f, 1f);
    public static readonly Color DialBackdrop = new Color(0.05f, 0.06f, 0.07f, 0.8f);
    public static readonly Color DialPlate = new Color(0.14f, 0.16f, 0.18f, 0.96f);
    public static readonly Color DialPlateHover = new Color(0.2f, 0.27f, 0.33f, 1f);
    public static readonly Color DragSource = new Color(0.45f, 0.78f, 1f, 0.18f);
    public static readonly Color RemoveTint = new Color(1f, 0.3f, 0.3f, 0.12f);
    public static readonly Color TimeLine = new Color(1f, 1f, 1f, 0.8f);
    public static readonly Color CurrentWork = new Color(0.3f, 0.9f, 0.3f);

    public static readonly Color HudBar = new Color(0.08f, 0.08f, 0.08f, 1f);
    public static readonly Color HostileFill = new Color(0.42f, 0.08f, 0.08f, 0.85f);
    public static readonly Color NightFill = Color.HSVToRGB(0.63f, 0.62f, 0.36f);
    public static readonly Color DayFill = Color.HSVToRGB(0.11f, 0.70f, 0.42f);
    public static readonly Color ColdFill = new Color(0.16f, 0.34f, 0.78f);
    public static readonly Color ComfortFill = new Color(0.12f, 0.50f, 0.18f);
    public static readonly Color HotFill = new Color(0.78f, 0.14f, 0.12f);
}
