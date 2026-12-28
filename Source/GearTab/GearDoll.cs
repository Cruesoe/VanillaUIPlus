using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace VanillaUIPlus;

/// <summary>Which doll slot each piece of apparel sits in, and which worn piece covers an empty slot.</summary>
public static class GearDoll
{
    public const int SlotCount = 10;

    private static readonly string[] LabelKeys =
    {
        "VUIP.GearSlotHead", "VUIP.GearSlotFace", "VUIP.GearSlotOuter", "VUIP.GearSlotMiddle", "VUIP.GearSlotShirt",
        "VUIP.GearSlotUtility", "VUIP.GearSlotHands", "VUIP.GearSlotLegs", "VUIP.GearSlotFeet", "VUIP.GearSlotExtra"
    };

    private sealed class Rule
    {
        public readonly List<ApparelLayerDef> Layers = new List<ApparelLayerDef>();
        public readonly List<BodyPartGroupDef> Groups = new List<BodyPartGroupDef>();
    }

    // Built on first use, after defs load; null for a slot that is never covered (Extra) or whose defs are missing.
    private static Rule?[]? rules;

    public static string LabelKey(GearDollSlot slot) => LabelKeys[(int)slot];

    public static GearDollSlot SlotFor(Apparel apparel)
    {
        ApparelProperties props = apparel.def.apparel;
        List<ApparelLayerDef> layers = props.layers;
        if (layers.Contains(ApparelLayerDefOf.Belt))
        {
            return GearDollSlot.Belt;
        }

        if (CombatExtendedGear.IsCarryGear(layers))
        {
            return GearDollSlot.Extra;
        }

        bool head = Covers(props, "FullHead") || Covers(props, "UpperHead");
        bool face = Covers(props, "Eyes") || Covers(props, "Teeth") || Covers(props, "Mouth") || Covers(props, "Jaw") || Covers(props, "Nose");
        if (layers.Contains(ApparelLayerDefOf.Overhead) || layers.Contains(ApparelLayerDefOf.EyeCover))
        {
            return head ? GearDollSlot.Head : face ? GearDollSlot.Face : GearDollSlot.Extra;
        }

        if (Covers(props, "Torso"))
        {
            int top = int.MinValue;
            for (int i = 0; i < layers.Count; i++)
            {
                top = Math.Max(top, layers[i].drawOrder);
            }

            if (layers.Contains(ApparelLayerDefOf.Shell) || top >= ApparelLayerDefOf.Shell.drawOrder)
            {
                return GearDollSlot.Outer;
            }

            return layers.Contains(ApparelLayerDefOf.Middle) || top >= ApparelLayerDefOf.Middle.drawOrder ? GearDollSlot.Middle : GearDollSlot.Shirt;
        }

        if (Covers(props, "Legs") || Covers(props, "Waist"))
        {
            return GearDollSlot.Legs;
        }

        if (Covers(props, "Feet"))
        {
            return GearDollSlot.Feet;
        }

        if (Covers(props, "Hands") || Covers(props, "LeftHand") || Covers(props, "RightHand"))
        {
            return GearDollSlot.Hands;
        }

        return head ? GearDollSlot.Head : face ? GearDollSlot.Face : GearDollSlot.Extra;
    }

    /// <summary>A worn piece that takes every layer the slot could use on its body parts, so nothing more fits there.</summary>
    public static Apparel? CoveredBy(GearDollSlot slot, List<Apparel> worn, BodyDef body)
    {
        Rule? rule = Rules()[(int)slot];
        if (rule == null)
        {
            return null;
        }

        Apparel? first = null;
        for (int i = 0; i < rule.Layers.Count; i++)
        {
            Apparel? on = WornOn(worn, rule.Layers[i], rule.Groups, body);
            if (on == null)
            {
                return null;
            }

            first ??= on;
        }

        return first;
    }

    private static Apparel? WornOn(List<Apparel> worn, ApparelLayerDef layer, List<BodyPartGroupDef> groups, BodyDef body)
    {
        for (int i = 0; i < worn.Count; i++)
        {
            ApparelProperties props = worn[i].def.apparel;
            if (!props.layers.Contains(layer))
            {
                continue;
            }

            BodyPartGroupDef[] interfering = props.GetInterferingBodyPartGroups(body);
            for (int j = 0; j < groups.Count; j++)
            {
                if (Array.IndexOf(interfering, groups[j]) >= 0)
                {
                    return worn[i];
                }
            }
        }

        return null;
    }

    private static Rule?[] Rules()
    {
        if (rules != null)
        {
            return rules;
        }

        ApparelLayerDef onSkin = ApparelLayerDefOf.OnSkin;
        ApparelLayerDef middle = ApparelLayerDefOf.Middle;
        ApparelLayerDef shell = ApparelLayerDefOf.Shell;
        rules = new Rule?[SlotCount];
        rules[(int)GearDollSlot.Head] = Make(new[] { ApparelLayerDefOf.Overhead }, "UpperHead", "FullHead");
        rules[(int)GearDollSlot.Face] = Make(new[] { ApparelLayerDefOf.Overhead, ApparelLayerDefOf.EyeCover }, "Eyes", "Teeth", "Mouth", "Jaw", "Nose");
        rules[(int)GearDollSlot.Outer] = Make(new[] { shell }, "Torso");
        rules[(int)GearDollSlot.Middle] = Make(new[] { middle }, "Torso");
        rules[(int)GearDollSlot.Shirt] = Make(new[] { onSkin }, "Torso");
        rules[(int)GearDollSlot.Belt] = Make(new[] { ApparelLayerDefOf.Belt }, "Waist");
        rules[(int)GearDollSlot.Hands] = Make(new[] { onSkin, middle, shell }, "Hands");
        rules[(int)GearDollSlot.Legs] = Make(new[] { onSkin }, "Legs");
        rules[(int)GearDollSlot.Feet] = Make(new[] { onSkin, middle, shell }, "Feet");
        return rules;
    }

    private static Rule? Make(ApparelLayerDef?[] layers, params string[] groupNames)
    {
        Rule rule = new Rule();
        foreach (ApparelLayerDef? layer in layers)
        {
            if (layer != null)
            {
                rule.Layers.Add(layer);
            }
        }

        foreach (string name in groupNames)
        {
            if (DefDatabase<BodyPartGroupDef>.GetNamedSilentFail(name) is { } group)
            {
                rule.Groups.Add(group);
            }
        }

        return rule.Layers.Count > 0 && rule.Groups.Count > 0 ? rule : null;
    }

    private static bool Covers(ApparelProperties props, string groupDefName)
    {
        List<BodyPartGroupDef>? groups = props.bodyPartGroups;
        if (groups == null)
        {
            return false;
        }

        for (int i = 0; i < groups.Count; i++)
        {
            if (groups[i].defName == groupDefName)
            {
                return true;
            }
        }

        return false;
    }
}
