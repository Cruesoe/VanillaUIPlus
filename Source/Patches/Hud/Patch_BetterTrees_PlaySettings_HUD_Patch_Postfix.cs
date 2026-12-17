using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

// Better Trees draws its play-settings toggle as an icon plus a mark of its own, and handles clicks on the icon's place itself; both follow the icon being hidden.
[HarmonyPatch]
public static class Patch_BetterTrees_PlaySettings_HUD_Patch_Postfix
{
    private const string Target = "BetterTrees.PlaySettings_HUD_Patch";
    private static FieldInfo? toggleIconField;
    private static Texture2D? toggleIcon;

    public static bool Prepare()
    {
        if (!OtherMods.IsActive(OtherMods.BetterTrees) || AccessTools.TypeByName(Target) == null)
        {
            return false;
        }

        toggleIconField ??= AccessTools.Field("BetterTrees.TransparencyController:ToggleIcon");
        return true;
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
        if (ReflectionGuard.Found(Target + ".Postfix", "GUI.DrawTexture call", index < 0 ? null : list[index]))
        {
            list[index].operand = AccessTools.Method(typeof(PlayButtonFilter), nameof(PlayButtonFilter.DrawMark));
        }

        MethodInfo? isOver = AccessTools.Method(typeof(Mouse), nameof(Mouse.IsOver), new[] { typeof(Rect) });
        if (!ReflectionGuard.Found("BetterTrees.TransparencyController", "ToggleIcon", toggleIconField) || isOver == null)
        {
            return list;
        }

        MethodInfo overShown = AccessTools.Method(typeof(Patch_BetterTrees_PlaySettings_HUD_Patch_Postfix), nameof(IsOverShownToggle));
        int replaced = 0;
        foreach (CodeInstruction instruction in list)
        {
            if (instruction.Calls(isOver))
            {
                instruction.operand = overShown;
                replaced++;
            }
        }

        ReflectionGuard.Found(Target + ".Postfix", "Mouse.IsOver call", replaced > 0 ? (object)replaced : null);
        return list;
    }

    // Clicks on a hidden toggle's place belong to the icon drawn there instead.
    public static bool IsOverShownToggle(Rect rect)
    {
        toggleIcon ??= toggleIconField?.GetValue(null) as Texture2D;
        return Mouse.IsOver(rect) && !PlayButtonFilter.IsHidden(toggleIcon);
    }
}
