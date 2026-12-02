using RimWorld;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

/// <summary>Takes the points from the incident's parms when its letter is sent and writes them into the letter, so they are saved with it.</summary>
public static class ThreatPoints
{
    private static IncidentDef? pendingDef;
    private static IncidentParms? pendingParms;

    // Remembers the incident whose letter is about to be received.
    public static void Begin(IncidentDef? def, IncidentParms? parms)
    {
        pendingDef = def;
        pendingParms = parms;
    }

    public static void End()
    {
        pendingDef = null;
        pendingParms = null;
    }

    // Writes the pending incident's points into the first letter received after Begin.
    public static void Apply(Letter letter)
    {
        IncidentDef? def = pendingDef;
        IncidentParms? parms = pendingParms;
        End();
        if (def == null || parms == null || letter is not ChoiceLetter choice || StepAside.Active(SteppedAsideFeature.ThreatPoints) || parms.points <= 0f
            || !UiPlusMod.Settings.threatPointsInText || !Shown(def))
        {
            return;
        }

        choice.Text = choice.Text + "\n\n" + "VUIP.ThreatPoints".Translate(Mathf.RoundToInt(parms.points));
    }

    // Hostile threats only; friendly raids are left alone.
    private static bool Shown(IncidentDef def)
    {
        return def.Worker is not IncidentWorker_RaidFriendly
            && (def.category == IncidentCategoryDefOf.ThreatBig || def.category == IncidentCategoryDefOf.ThreatSmall);
    }
}
