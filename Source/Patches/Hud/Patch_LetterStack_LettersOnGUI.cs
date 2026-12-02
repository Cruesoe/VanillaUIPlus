using System;
using HarmonyLib;
using Verse;

namespace VanillaUIPlus;

[HarmonyPatch(typeof(LetterStack), nameof(LetterStack.LettersOnGUI))]
public static class Patch_LetterStack_LettersOnGUI
{
    public static bool Prefix(LetterStack __instance, float baseY)
    {
        if (!UiPlusMod.Enabled || UiParts.Off(UiPart.Letters))
        {
            return true;
        }

        UiParts.Enter();
        try
        {
            LetterDrawer.DrawLetters(__instance, baseY);
            return false;
        }
        catch (Exception exception)
        {
            UiParts.Fail(UiPart.Letters, exception);
            return true;
        }
        finally
        {
            UiParts.Exit();
        }
    }
}
