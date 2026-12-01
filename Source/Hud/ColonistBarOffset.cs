using Verse;

namespace VanillaUIPlus;

/// <summary>Shifts the colonist bar's calculated positions below the dev-mode toolbar, so clicks still line up.</summary>
public static class ColonistBarOffset
{
    private const float DevModeOffset = 12f;

    private static float appliedOffset = float.NaN;

    public static float CurrentOffset => Prefs.DevMode ? DevModeOffset : 0f;

    // Marks the bar's cached positions dirty when the offset changes, such as on toggling dev mode.
    public static void RefreshIfChanged()
    {
        float offset = CurrentOffset;
        if (offset == appliedOffset)
        {
            return;
        }

        appliedOffset = offset;
        Find.ColonistBar?.MarkColonistsDirty();
    }
}
