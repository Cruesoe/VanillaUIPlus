using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

[HarmonyPatch(typeof(Listing_ResourceReadout), "DoThingDef")]
public static class Patch_Listing_ResourceReadout_DoThingDef
{
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        List<CodeInstruction> codes = ResourceRowTranspiler.Apply(
            instructions,
            nameof(Listing_ResourceReadout) + ".DoThingDef",
            AccessTools.Method(typeof(ResourceCounter), nameof(ResourceCounter.GetCount), new[] { typeof(ThingDef) }),
            AccessTools.Method(typeof(ResourceReadoutTweaks), nameof(ResourceReadoutTweaks.Count)),
            AccessTools.Method(typeof(ResourceReadoutTweaks), nameof(ResourceReadoutTweaks.ShowThing)),
            AccessTools.Method(typeof(ResourceReadoutTweaks), nameof(ResourceReadoutTweaks.ThingRow)),
            OpCodes.Ldarg_1, OpCodes.Ldarg_2).ToList();

        // The base game's tooltip goes through ThingTip with the row's def, which swaps in the fuller one.
        MethodInfo? tipRegion = AccessTools.Method(typeof(TooltipHandler), nameof(TooltipHandler.TipRegion), new[] { typeof(Rect), typeof(TipSignal) });
        int tipIndex = tipRegion == null ? -1 : codes.FindIndex(i => i.Calls(tipRegion));
        if (tipIndex < 0)
        {
            ReflectionGuard.Found(nameof(Listing_ResourceReadout) + ".DoThingDef", "tooltip", null);
            return codes;
        }

        codes[tipIndex].operand = AccessTools.Method(typeof(ResourceReadoutTweaks), nameof(ResourceReadoutTweaks.ThingTip));
        codes.Insert(tipIndex, new CodeInstruction(OpCodes.Ldarg_1));
        return codes;
    }
}
