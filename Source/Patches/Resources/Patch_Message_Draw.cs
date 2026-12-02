using HarmonyLib;
using Verse;

namespace VanillaUIPlus;

// Patched per message rather than in MessagesDoGUI, so it also works when another mod replaces that loop.
[HarmonyPatch(typeof(Message), nameof(Message.Draw))]
public static class Patch_Message_Draw
{
    public static void Prefix(ref int xOffset)
    {
        xOffset = ResourceReadoutTweaks.MessagesX(xOffset);
    }
}
