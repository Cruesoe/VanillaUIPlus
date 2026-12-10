using System;
using System.Collections.Generic;
using System.Text;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace VanillaUIPlus;

public class Alert_HostilesPresent : Alert_Critical
{
    private const int RecalcFrameInterval = 20;

    private readonly List<Thing> hostiles = new List<Thing>();
    private readonly StringBuilder explanation = new StringBuilder();
    private int scannedFrame = -1;
    private static int lastRecalcFrame = -1;

    private const string MoreNotificationsAlert = "MoreNotifications.Alerts.Alert_HostilesPresent";

    // More Notifications' hostiles alert, pinned in place of this one once it has taken over the alerts.
    private static Alert? external;
    private static Type? externalType;
    private static bool externalTypeResolved;

    public static Alert_HostilesPresent? Instance { get; private set; }

    public Alert_HostilesPresent()
    {
        Instance = this;
        defaultLabel = "VUIP.HostilesPresent".Translate();
    }

    public static void Forget()
    {
        Instance = null;
        external = null;
        lastRecalcFrame = -1;
    }

    public static bool ClaimExternal(Alert alert)
    {
        if (!StepAside.Active(SteppedAsideFeature.Alerts))
        {
            return false;
        }

        if (!externalTypeResolved)
        {
            externalTypeResolved = true;
            externalType = GenTypes.GetTypeInAnyAssembly(MoreNotificationsAlert);
        }

        if (externalType == null || alert.GetType() != externalType)
        {
            return false;
        }

        external = alert;
        return true;
    }

    protected override bool DoMessage => false;

    protected override Color BGColor => UiStyle.HostileFill;

    private List<Thing> Hostiles
    {
        get
        {
            if (scannedFrame == Time.frameCount)
            {
                return hostiles;
            }

            scannedFrame = Time.frameCount;
            hostiles.Clear();
            List<Map> maps = Find.Maps;
            for (int i = 0; i < maps.Count; i++)
            {
                Map map = maps[i];
                if (!MapHasPlayerPresence(map))
                {
                    continue;
                }

                foreach (IAttackTarget target in map.attackTargetsCache.TargetsHostileToColony)
                {
                    if (!GenHostility.IsActiveThreatToPlayer(target, canBeFogged: true))
                    {
                        continue;
                    }

                    Thing thing = target.Thing;
                    if (thing != null && !thing.Destroyed)
                    {
                        hostiles.Add(thing);
                    }
                }
            }

            return hostiles;
        }
    }

    public override TaggedString GetExplanation()
    {
        explanation.Length = 0;
        foreach (Thing thing in hostiles)
        {
            explanation.Append("  - ");
            explanation.AppendLine(thing.LabelCap);
        }

        return "VUIP.HostilesPresentDesc".Translate(explanation.ToString().TrimEndNewlines());
    }

    public override AlertReport GetReport()
    {
        // Answers only to its own setting; with the custom HUD off it sits in the normal alert stack.
        if (!UiPlusMod.Settings.showHostilesPresentAlert || StepAside.Active(SteppedAsideFeature.Alerts))
        {
            return false;
        }

        return AlertReport.CulpritsAre(Hostiles);
    }

    public static void DrawPinned(ref float curBaseY)
    {
        // A taken-over alert answers to More Notifications' own setting through its report.
        bool steppedAside = StepAside.Active(SteppedAsideFeature.Alerts);
        Alert? pinned = steppedAside ? external : Instance;
        if (!UiPlusMod.Enabled || pinned == null || (!steppedAside && !UiPlusMod.Settings.showHostilesPresentAlert))
        {
            return;
        }

        if (lastRecalcFrame < 0 || Time.frameCount - lastRecalcFrame >= RecalcFrameInterval)
        {
            lastRecalcFrame = Time.frameCount;
            pinned.Recalculate();
        }

        if (!pinned.Active || SnoozeTracker.IsSnoozed(pinned))
        {
            return;
        }

        float height = AlertDrawer.HeightFor(pinned);
        AlertDrawer.DrawAt(pinned, curBaseY - height);
        curBaseY -= height;
    }

    // A player home, or any map with a free colonist on it.
    internal static bool MapHasPlayerPresence(Map map)
    {
        if (map.IsPlayerHome)
        {
            return true;
        }

        return map.mapPawns.FreeColonistsSpawnedCount > 0;
    }
}
