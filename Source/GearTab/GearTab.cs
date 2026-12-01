using Verse;

namespace VanillaUIPlus;

public static class GearTab
{
    public static bool Enabled => UiPlusMod.Settings.gearTabEnabled && !StepAside.Active(SteppedAsideFeature.GearTab) && GearTabAccess.Available;
}
