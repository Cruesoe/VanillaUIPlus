using System;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

[HarmonyPatch(typeof(MainButtonsRoot), "DoButtons")]
public static class Patch_MainButtonsRoot_DoButtons
{
    public static bool Prefix()
    {
        if (Current.ProgramState != ProgramState.Playing || UiParts.Off(UiPart.MainBar))
        {
            return true;
        }

        if (Event.current.type == EventType.Layout)
        {
            return false;
        }

        UiParts.Enter();
        try
        {
            MainButtonLayout.DrawBar();
            return false;
        }
        catch (Exception exception)
        {
            UiParts.Fail(UiPart.MainBar, exception);
            return true;
        }
        finally
        {
            UiParts.Exit();
        }
    }
}
