using HarmonyLib;
using RimWorld;

namespace VanillaUIPlus;

// Butcher yields are recalculated each time a pawn table tab opens.
[HarmonyPatch(typeof(MainTabWindow_PawnTable), nameof(MainTabWindow_PawnTable.PostOpen))]
public static class Patch_MainTabWindow_PawnTable_PostOpen
{
    public static void Prefix()
    {
        ButcherYields.Forget();
    }
}
