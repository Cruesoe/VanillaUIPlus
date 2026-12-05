using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;

namespace VanillaUIPlus;

// Widens the readout for names: its width constants (124 categorized at x 2, 110 simple at x 7) pass through ReadoutWidth.
[HarmonyPatch(typeof(ResourceReadout), nameof(ResourceReadout.ResourceReadoutOnGUI))]
public static class Patch_ResourceReadout_ResourceReadoutOnGUI
{
    private static readonly (float Width, float X)[] Widths = { (124f, 2f), (110f, 7f) };

    public static void Prefix()
    {
        ResourceReadoutTweaks.CheckInspectTabs();
    }

    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        List<CodeInstruction> codes = instructions.ToList();
        MethodInfo widen = AccessTools.Method(typeof(ResourceReadoutTweaks), nameof(ResourceReadoutTweaks.ReadoutWidth));
        int[] found = Widths.Select(w => codes.FindIndex(i => i.opcode == OpCodes.Ldc_R4 && i.operand is float value && value == w.Width)).ToArray();
        if (found.Any(index => index < 0) || found.Distinct().Count() != found.Length)
        {
            ReflectionGuard.Found(nameof(ResourceReadout) + ".ResourceReadoutOnGUI", "readout width", null);
            return codes;
        }

        foreach (int index in found.OrderByDescending(i => i))
        {
            float x = Widths[System.Array.IndexOf(found, index)].X;
            codes.InsertRange(index + 1, new[] { new CodeInstruction(OpCodes.Ldc_R4, x), new CodeInstruction(OpCodes.Call, widen) });
        }

        return codes;
    }
}
