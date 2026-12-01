using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

public static class UnforbidAllHotkey
{
    public static void HandleKeys()
    {
        if (!UiPlusMod.Settings.enableUnforbidAllHotkey || StepAside.Active(SteppedAsideFeature.UnforbidAllHotkey))
        {
            return;
        }

        Map? map = Find.CurrentMap;
        if (map == null || !WorldRendererUtility.DrawingMap || Event.current.type != EventType.KeyDown || !VUIPDefOf.VUIP_UnforbidAll.KeyDownEvent || HotkeyGuard.TypingInWindow)
        {
            return;
        }

        Event.current.Use();
        UnforbidAll(map);
    }

    private static void UnforbidAll(Map map)
    {
        int count = 0;
        foreach (Thing thing in map.listerThings.AllThings)
        {
            if (thing is not ThingWithComps thingWithComps || thing.def is not { EverHaulable: true } || map.fogGrid.IsFogged(thing.Position))
            {
                continue;
            }

            CompForbiddable? comp = thingWithComps.GetComp<CompForbiddable>();
            if (comp is not { Forbidden: true })
            {
                continue;
            }

            comp.Forbidden = false;
            count += thing.stackCount;
        }

        TaggedString message = count > 0
            ? "VUIP.UnforbidAllDone".Translate(count)
            : "VUIP.UnforbidAllNone".Translate();
        Messages.Message(message, MessageTypeDefOf.NeutralEvent, historical: false);
    }
}
