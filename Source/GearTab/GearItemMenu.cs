using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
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

        GearDollHooks.AddItemMenuOptions(pawn, thing, options);
        AddDrop(tab, pawn, thing, inventory, options);
        Find.WindowStack.Add(new FloatMenu(options, thing.LabelCapNoCount));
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

        options.Add(new FloatMenuOption(label, () =>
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
        }));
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
