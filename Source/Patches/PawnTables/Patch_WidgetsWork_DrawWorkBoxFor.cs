using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

[HarmonyPatch(typeof(WidgetsWork), nameof(WidgetsWork.DrawWorkBoxFor))]
public static class Patch_WidgetsWork_DrawWorkBoxFor
{
    private const int OutlineThickness = 2;

    public static void Postfix(float x, float y, Pawn p, WorkTypeDef wType)
    {
        if (!UiPlusMod.Settings.highlightCurrentWork || Event.current.type != EventType.Repaint
            || p.CurJob?.workGiverDef?.workType != wType || p.WorkTypeIsDisabled(wType))
        {
            return;
        }

        Color color = GUI.color;
        GUI.color = UiStyle.CurrentWork;
        Widgets.DrawBox(new Rect(x, y, WidgetsWork.WorkBoxSize, WidgetsWork.WorkBoxSize), OutlineThickness);
        GUI.color = color;
    }
}
