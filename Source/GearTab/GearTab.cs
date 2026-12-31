using Verse;

namespace VanillaUIPlus;

public static class GearTab
{
    public static bool Enabled => UiPlusMod.Settings.gearTabEnabled && !GearTabCompat.SteppedAside && !UiParts.Off(UiPart.GearTab) && GearTabAccess.Available;
}
