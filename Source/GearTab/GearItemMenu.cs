using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.Sound;

namespace VanillaUIPlus;

/// <summary>The doll's click menu for an item: the base game's info, consume and drop, and the tab's own moves.</summary>
public static class GearItemMenu
{
    public static void Open(ITab_Pawn_Gear tab, GearSnapshot snapshot, Thing thing, bool inventory)
    {
        Pawn pawn = snapshot.Pawn;
        List<FloatMenuOption> options = new List<FloatMenuOption>
        {
            new FloatMenuOption("VUIP.GearMenuInfo".Translate(), () => Find.WindowStack.Add(new Dialog_InfoCard(thing)))
        };

        if (snapshot.ActionFor(thing) is { } action)
        {
            string label = ActionLabel(action.Kind);
            options.Add(action.Allowed
                ? new FloatMenuOption(label, () => GearTabDrawer.Perform(pawn, thing, action))
                : new FloatMenuOption(label + " (" + action.Reason + ")", null));
        }

        if (!inventory && snapshot.CanAct && thing is Apparel worn && pawn.outfits != null)
        {
            bool forced = pawn.outfits.forcedHandler.IsForced(worn);
            options.Add(new FloatMenuOption((forced ? "VUIP.GearMenuUnforce" : "VUIP.GearMenuForce").Translate(), () =>
            {
                pawn.outfits.forcedHandler.SetForced(worn, !forced);
                GearSnapshot.Invalidate();
            }));
        }

        if (snapshot.CanAct && FoodUtility.WillIngestFromInventoryNow(pawn, thing))
        {
            options.Add(new FloatMenuOption("ConsumeThing".Translate(thing.LabelNoCount, thing), () =>
            {
                SoundDefOf.Tick_High.PlayOneShotOnCamera();
                FoodUtility.IngestFromInventoryNow(pawn, thing);
            }));
        }

        AddCombatExtended(snapshot, thing, inventory, options);
        GearDollHooks.AddItemMenuOptions(pawn, thing, options);
        AddDrop(tab, pawn, thing, inventory, options);
        Find.WindowStack.Add(new FloatMenu(options, thing.LabelCapNoCount));
    }

    // The options Combat Extended's own Gear tab has for an item, its drop and haul aside.
    private static void AddCombatExtended(GearSnapshot snapshot, Thing thing, bool inventory, List<FloatMenuOption> options)
    {
        if (!snapshot.CanAct || !CombatExtendedGear.Active)
        {
            return;
        }

        Pawn pawn = snapshot.Pawn;
        if (thing == snapshot.Primary && CombatExtendedGear.HasAttachments(thing))
        {
            options.Add(new FloatMenuOption("VUIP.GearMenuAttachments".Translate(), () => CombatExtendedGear.OpenAttachments(thing)));
        }

        if (inventory && !pawn.Drafted)
        {
            foreach (Apparel worn in pawn.apparel.WornApparel)
            {
                CompApparelReloadable? reloadable = worn.TryGetComp<CompApparelReloadable>();
                if (reloadable != null && reloadable.AmmoDef == thing.def && reloadable.NeedsReload(allowForcedReload: true))
                {
                    options.Add(new FloatMenuOption("CE_ReloadApparel".Translate(worn.Label, thing.Label),
                        () => pawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(JobDefOf.Reload, worn, thing), JobTag.Misc)));
                }
            }
        }

        if (inventory && CombatExtendedGear.CanForgetHeld && CombatExtendedGear.IsHeld(pawn, thing))
        {
            options.Add(new FloatMenuOption("CE_HoldTrackerForget".Translate(), () => CombatExtendedGear.ForgetHeld(pawn, thing)));
        }

        if ((inventory || thing == snapshot.Primary) && CombatExtendedGear.CanMakeLoadout(pawn))
        {
            options.Add(new FloatMenuOption("CE_MakeLoadout".Translate(), () => CombatExtendedGear.MakeLoadout(pawn)));
        }
    }

    // The base game's drop button rules (ITab_Pawn_Gear.DrawThingRow), as a menu option.
    private static void AddDrop(ITab_Pawn_Gear tab, Pawn pawn, Thing thing, bool inventory, List<FloatMenuOption> options)
    {
        Action<ITab_Pawn_Gear, Thing>? drop = GearTabAccess.InterfaceDrop;
        if (drop == null || !GearTabAccess.CanControl(tab)
            || !(inventory || GearTabAccess.CanControlColonist(tab) || (pawn.Spawned && !pawn.Map.IsPlayerHome)))
        {
            return;
        }

        bool lodger = pawn.IsQuestLodger() && (inventory || !EquipmentUtility.QuestLodgerCanUnequip(thing, pawn));
        bool locked = thing is Apparel apparel && pawn.apparel != null && pawn.apparel.IsLocked(apparel);
        bool destroyed = !inventory && pawn.kindDef.destroyGearOnDrop;
        string label = "DropThing".Translate();
        if (locked || lodger || destroyed)
        {
            string reason = locked ? "DropThingLocked".Translate() : lodger ? "DropThingLodger".Translate() : string.Empty;
            options.Add(new FloatMenuOption(reason.NullOrEmpty() ? label : label + " (" + reason + ")", null));
            return;
        }

        options.Add(DropOption(label, tab, pawn, thing, drop));
        if (CombatExtendedGear.CanDropHaul(tab))
        {
            options.Add(DropOption("CE_DropThingHaul".Translate(), tab, pawn, thing, CombatExtendedGear.DropHaul));
        }
    }

    private static FloatMenuOption DropOption(string label, ITab_Pawn_Gear tab, Pawn pawn, Thing thing, Action<ITab_Pawn_Gear, Thing> drop)
    {
        return new FloatMenuOption(label, () =>
        {
            Action act = () =>
            {
                SoundDefOf.Tick_High.PlayOneShotOnCamera();
                drop(tab, thing);
                GearSnapshot.Invalidate();
            };

            if (!ModsConfig.BiotechActive || !MechanitorUtility.TryConfirmBandwidthLossFromDroppingThing(pawn, thing, act))
            {
                act();
            }
        });
    }

    private static string ActionLabel(GearRowAction.ActionKind kind)
    {
        return kind switch
        {
            GearRowAction.ActionKind.WearFromInventory => TextCache.Key("VUIP.GearMenuWear"),
            GearRowAction.ActionKind.EquipFromInventory => TextCache.Key("VUIP.GearMenuEquip"),
            _ => TextCache.Key("VUIP.GearMenuToInventory"),
        };
    }
}
