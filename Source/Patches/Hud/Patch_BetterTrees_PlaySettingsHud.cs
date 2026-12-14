using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace VanillaUIPlus;

// Better Trees draws its play-settings toggle as an icon plus a mark of its own; the mark is hidden with the icon.
[HarmonyPatch]
public static class Patch_BetterTrees_PlaySettingsHud
{
    private const string Target = "BetterTrees.PlaySettings_HUD_Patch";

    public static bool Prepare()
    {
        return OtherMods.IsActive(OtherMods.BetterTrees) && AccessTools.TypeByName(Target) != null;
    }

    public static MethodBase? TargetMethod()
    {
        return AccessTools.Method(Target + ":Postfix");
    }

    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        List<CodeInstruction> list = instructions.ToList();
        MethodInfo? drawTexture = AccessTools.Method(typeof(GUI), nameof(GUI.DrawTexture), new[] { typeof(Rect), typeof(Texture) });
        int index = drawTexture == null ? -1 : list.FindIndex(i => i.Calls(drawTexture));
        if (!ReflectionGuard.Found("Better Trees", "toggle mark", index < 0 ? null : list[index]))
        {
            return list;
        }

        list[index].operand = AccessTools.Method(typeof(PlayButtonFilter), nameof(PlayButtonFilter.DrawMark));
        return list;
    }
}
