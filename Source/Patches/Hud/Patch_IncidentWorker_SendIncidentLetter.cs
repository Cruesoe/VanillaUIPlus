using System;
using HarmonyLib;
using RimWorld;

namespace VanillaUIPlus;

// Standard incident letters go through here with the parms that carry their final points.
[HarmonyPatch(typeof(IncidentWorker), nameof(IncidentWorker.SendIncidentLetter))]
public static class Patch_IncidentWorker_SendIncidentLetter
{
    public static void Prefix(IncidentParms parms, IncidentDef def)
    {
        ThreatPoints.Begin(def, parms);
    }

    // Also runs when no letter was received, so the incident isn't carried over to a later letter.
    public static Exception? Finalizer(Exception? __exception)
    {
        ThreatPoints.End();
        return __exception;
    }
}
