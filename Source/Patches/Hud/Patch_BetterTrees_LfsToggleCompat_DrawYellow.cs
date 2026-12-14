using System.Reflection;
using HarmonyLib;

namespace VanillaUIPlus;

// With UI Rethemed's toggle grid, Better Trees highlights its toggle after drawing it; no highlight while the toggle is hidden.
[HarmonyPatch]
public static class Patch_BetterTrees_LfsToggleCompat_DrawYellow
{
    private const string Target = "BetterTrees.LfsToggleCompat";

    public static bool Prepare()
    {
        return OtherMods.IsActive(OtherMods.BetterTrees) && AccessTools.TypeByName(Target) != null;
    }

    public static MethodBase? TargetMethod()
    {
        return AccessTools.Method(Target + ":DrawYellow");
    }

    public static bool Prefix()
    {
        return !PlayButtonFilter.LastIconHidden;
    }
}
