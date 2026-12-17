using HarmonyLib;
using RimWorld;
using Verse;

namespace VanillaUIPlus;

[HarmonyPatch(typeof(PlaySettings), nameof(PlaySettings.DoPlaySettingsGlobalControls))]
public static class Patch_PlaySettings_DoPlaySettingsGlobalControls
{
    // Runs before every other mod's prefix so the collapse button always takes the bottom-right slot.
    [HarmonyPriority(int.MaxValue)]
    public static void Prefix(WidgetRow row, bool worldView)
    {
        if (!UiPlusMod.Enabled)
        {
            return;
        }

        PlayButtonFilter.Begin(worldView);
        PlayButtonFilter.DrawCollapseButton(row);
    }

    // Runs after every other mod's postfix so their buttons are filtered too.
    [HarmonyPriority(Priority.Last)]
    public static void Postfix(WidgetRow row, bool worldView)
    {
        PlayButtonFilter.DrawSettingsButton(row, worldView);
        if (PlayButtonFilter.Filtering)
        {
            PlayButtonFilter.End();
        }
    }

    // Clears the filter if the original throws, or icons would stay hidden across the UI.
    public static void Finalizer()
    {
        PlayButtonFilter.Abort();
    }
}
