using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace VanillaUIPlus;

/// <summary>Species header cells: controls set a column's value for every animal of that species, collapsed ones included.</summary>
[StaticConstructorOnStartup]
public static class AnimalGroupControls
{
    private static readonly System.Func<PawnColumnWorker_Checkbox, Pawn, bool>? hasCheckbox = ReflectionGuard.Delegate<System.Func<PawnColumnWorker_Checkbox, Pawn, bool>>(
        nameof(PawnColumnWorker_Checkbox), "HasCheckbox", AccessTools.Method(typeof(PawnColumnWorker_Checkbox), "HasCheckbox"));
    private static readonly System.Func<PawnColumnWorker_Checkbox, Pawn, bool>? getValue = ReflectionGuard.Delegate<System.Func<PawnColumnWorker_Checkbox, Pawn, bool>>(
        nameof(PawnColumnWorker_Checkbox), "GetValue", AccessTools.Method(typeof(PawnColumnWorker_Checkbox), "GetValue"));
    private static readonly System.Action<PawnColumnWorker_Checkbox, Pawn, bool, PawnTable>? setValue = ReflectionGuard.Delegate<System.Action<PawnColumnWorker_Checkbox, Pawn, bool, PawnTable>>(
        nameof(PawnColumnWorker_Checkbox), "SetValue", AccessTools.Method(typeof(PawnColumnWorker_Checkbox), "SetValue"));

    private static readonly Texture2D[] careTextures =
    {
        UiIcons.NoCare,
        UiIcons.NoMeds,
        ThingDefOf.MedicineHerbal.uiIcon,
        ThingDefOf.MedicineIndustrial.uiIcon,
        ThingDefOf.MedicineUltratech.uiIcon,
    };

    private static readonly List<Pawn> eligible = new List<Pawn>();
    private static readonly List<Area?> areaOptions = new List<Area?>();
    private static string noneLabel = string.Empty;
    private static int noneGeneration = -1;

    // Set while a header checkbox applies to the rest of a species, after the first animal's messages.
    public static bool SuppressMessages { get; private set; }

    public static bool HasControl(PawnColumnDef column)
    {
        return column.Worker switch
        {
            PawnColumnWorker_Checkbox => hasCheckbox != null && getValue != null && setValue != null,
            PawnColumnWorker_Trainable => column.trainable != null,
            PawnColumnWorker_Trainable_Special or PawnColumnWorker_Master or PawnColumnWorker_MedicalCare or PawnColumnWorker_AllowedArea => true,
            PawnColumnWorker_ButcherYield or PawnColumnWorker_ManhunterOnDamageChance or PawnColumnWorker_ManhunterOnTameFailChance
                or PawnColumnWorker_Predator or PawnColumnWorker_Info => true,
            _ => false,
        };
    }

    public static void Draw(Rect rect, PawnColumnDef column, AnimalGroups.AnimalGroup group, PawnTable table)
    {
        List<Pawn> pawns = group.Pawns;
        switch (column.Worker)
        {
            // Species-wide details: tame-fail revenge chance and predator are the same for every animal of a species.
            case PawnColumnWorker_ManhunterOnTameFailChance or PawnColumnWorker_Predator:
                column.Worker.DoCell(rect, pawns[0], table);
                break;
            case PawnColumnWorker_ButcherYield worker:
                worker.DrawGroup(rect, group);
                break;
            case PawnColumnWorker_ManhunterOnDamageChance:
                DrawRevengeChance(rect, group);
                break;
            case PawnColumnWorker_Info:
                Widgets.InfoCardButton(new Rect(rect.x + (rect.width - 24f) / 2f, rect.y + (rect.height - 24f) / 2f, 24f, 24f), group.Race);
                break;
            case PawnColumnWorker_Checkbox worker:
                DrawCheckbox(rect, column, pawns, table, worker);
                break;
            case PawnColumnWorker_Trainable:
                DrawTrainable(rect, column, pawns);
                break;
            case PawnColumnWorker_Trainable_Special:
                DrawSpecialTrainable(rect, column, pawns);
                break;
            case PawnColumnWorker_Master:
                DrawMaster(rect, pawns);
                break;
            case PawnColumnWorker_MedicalCare:
                DrawMedicalCare(rect, pawns);
                break;
            case PawnColumnWorker_AllowedArea:
                DrawAllowedArea(rect, pawns);
                break;
        }
    }

    // The species' own revenge chance, without the scaria bonus some animals' rows add.
    private static void DrawRevengeChance(Rect rect, AnimalGroups.AnimalGroup group)
    {
        if (group.RevengeText == null)
        {
            float chance = PawnUtility.GetManhunterOnDamageChance(group.Race);
            group.RevengeText = chance == 0f ? "-" : chance.ToStringPercent();
            group.RevengeTip = PawnUtility.GetManhunterOnDamageChanceExplanation(group.Race, null);
        }

        DrawLabel(rect, group.RevengeText, group.RevengeTip);
    }

    // A text cell laid out as the table's own text columns draw theirs.
    public static void DrawLabel(Rect rect, string text, string? tip)
    {
        Rect label = new Rect(rect.x, rect.y, rect.width, Mathf.Min(rect.height, 30f));
        Text.Anchor = TextAnchor.MiddleLeft;
        Text.WordWrap = false;
        Widgets.Label(label, text);
        Text.WordWrap = true;
        Text.Anchor = TextAnchor.UpperLeft;
        if (!tip.NullOrEmpty() && Mouse.IsOver(label))
        {
            TooltipHandler.TipRegion(label, tip);
        }
    }

    private static void DrawCheckbox(Rect rect, PawnColumnDef column, List<Pawn> pawns, PawnTable table, PawnColumnWorker_Checkbox worker)
    {
        eligible.Clear();
        foreach (Pawn pawn in pawns)
        {
            // Already-sterile animals can't take the operation, so they don't count towards the group's state.
            if (hasCheckbox!(worker, pawn)
                && !(worker is PawnColumnWorker_Sterilize && pawn.health.hediffSet.HasHediff(HediffDefOf.Sterilized)))
            {
                eligible.Add(pawn);
            }
        }

        int on = 0;
        foreach (Pawn pawn in eligible)
        {
            on += getValue!(worker, pawn) ? 1 : 0;
        }

        bool? value = GroupCheckbox(rect, column, eligible.Count, on);
        if (value == null)
        {
            return;
        }

        // Hunt and tame designations post their warnings per animal; only the first animal's are shown.
        try
        {
            foreach (Pawn pawn in eligible.ToList())
            {
                if (getValue!(worker, pawn) != value.Value)
                {
                    setValue!(worker, pawn, value.Value, table);
                    SuppressMessages = true;
                }
            }
        }
        finally
        {
            SuppressMessages = false;
        }
    }

    private static void DrawTrainable(Rect rect, PawnColumnDef column, List<Pawn> pawns)
    {
        TrainableDef trainable = column.trainable;
        eligible.Clear();
        foreach (Pawn pawn in pawns)
        {
            if (pawn.training != null && !pawn.training.HasLearned(trainable)
                && pawn.training.CanAssignToTrain(trainable, out bool visible).Accepted && visible)
            {
                eligible.Add(pawn);
            }
        }

        int on = 0;
        foreach (Pawn pawn in eligible)
        {
            on += pawn.training.GetWanted(trainable) ? 1 : 0;
        }

        bool? value = GroupCheckbox(rect, column, eligible.Count, on);
        if (value == null)
        {
            return;
        }

        foreach (Pawn pawn in eligible)
        {
            pawn.training.SetWantedRecursive(trainable, value.Value);
        }
    }

    // Matches the special training cell: one checkbox for all of the species' special trainables.
    private static void DrawSpecialTrainable(Rect rect, PawnColumnDef column, List<Pawn> pawns)
    {
        eligible.Clear();
        foreach (Pawn pawn in pawns)
        {
            if (pawn.training != null && !pawn.RaceProps.specialTrainables.NullOrEmpty() && CanTrainAllSpecial(pawn))
            {
                eligible.Add(pawn);
            }
        }

        int on = 0;
        foreach (Pawn pawn in eligible)
        {
            on += WantsAllSpecial(pawn) ? 1 : 0;
        }

        bool? value = GroupCheckbox(rect, column, eligible.Count, on);
        if (value == null)
        {
            return;
        }

        foreach (Pawn pawn in eligible)
        {
            foreach (TrainableDef trainable in pawn.RaceProps.specialTrainables)
            {
                pawn.training.SetWantedRecursive(trainable, value.Value);
            }
        }
    }

    private static bool CanTrainAllSpecial(Pawn pawn)
    {
        foreach (TrainableDef trainable in pawn.RaceProps.specialTrainables)
        {
            if (!pawn.training.CanAssignToTrain(trainable, out _).Accepted)
            {
                return false;
            }
        }

        return true;
    }

    private static bool WantsAllSpecial(Pawn pawn)
    {
        foreach (TrainableDef trainable in pawn.RaceProps.specialTrainables)
        {
            if (!pawn.training.GetWanted(trainable))
            {
                return false;
            }
        }

        return true;
    }

    // Draws an on, off or mixed checkbox for the eligible animals, of which on are ticked; returns the value to give them all when clicked.
    private static bool? GroupCheckbox(Rect rect, PawnColumnDef column, int count, int on)
    {
        if (count == 0)
        {
            return null;
        }

        MultiCheckboxState state = on == count ? MultiCheckboxState.On : on == 0 ? MultiCheckboxState.Off : MultiCheckboxState.Partial;
        Rect box = new Rect(rect.x + (int)((rect.width - 24f) / 2f), rect.y + (int)((rect.height - 24f) / 2f), 24f, 24f);
        if (Mouse.IsOver(box))
        {
            TooltipHandler.TipRegion(box, ApplyTip(column, count));
        }

        if (Widgets.CheckboxMulti(box, state) == state)
        {
            return null;
        }

        return state != MultiCheckboxState.On;
    }

    private static string ApplyTip(PawnColumnDef column, int count)
    {
        string label = column.headerTip.NullOrEmpty() ? column.LabelCap.ToString() : column.headerTip;
        return label + "\n\n" + TextCache.Key("VUIP.AnimalGroupApplyTip", count.ToStringCached());
    }

    private static void DrawMaster(Rect rect, List<Pawn> pawns)
    {
        eligible.Clear();
        foreach (Pawn pawn in pawns)
        {
            if (pawn.RaceProps.Animal && pawn.Faction == Faction.OfPlayer && pawn.training.HasLearned(TrainableDefOf.Obedience))
            {
                eligible.Add(pawn);
            }
        }

        if (eligible.Count == 0)
        {
            return;
        }

        Pawn? master = eligible[0].playerSettings.Master;
        bool sameMaster = true;
        foreach (Pawn pawn in eligible)
        {
            sameMaster &= pawn.playerSettings.Master == master;
        }

        string label = sameMaster
            ? master == null ? NoneLabel() : master.LabelShort
            : TextCache.Key("VUIP.AnimalGroupMixed");
        Rect button = rect.ContractedBy(2f);
        if (Mouse.IsOver(button))
        {
            TooltipHandler.TipRegion(button, TextCache.Key("Master") + "\n\n" + TextCache.Key("VUIP.AnimalGroupApplyTip", eligible.Count.ToStringCached()));
        }

        if (!Widgets.ButtonText(button, TextCache.Truncate(label, button.width)))
        {
            return;
        }

        List<Pawn> animals = eligible.ToList();
        List<FloatMenuOption> options = new List<FloatMenuOption>
        {
            new FloatMenuOption(NoneLabel(), () => animals.ForEach(p => p.playerSettings.Master = null)),
        };
        foreach (Pawn colonist in PawnsFinder.AllMaps_FreeColonistsSpawned)
        {
            List<Pawn> handled = animals.Where(p => TrainableUtility.CanBeMaster(colonist, p)).ToList();
            string text = colonist.LabelShort;
            if (handled.Count == 0)
            {
                int level = colonist.skills.GetSkill(SkillDefOf.Animals).Level;
                int needed = animals.Min(TrainableUtility.MinimumHandlingSkill);
                options.Add(new FloatMenuOption(text + " (" + "SkillTooLow".Translate(SkillDefOf.Animals.LabelCap, level, needed) + ")", null));
                continue;
            }

            if (handled.Count < animals.Count)
            {
                text += " (" + "VUIP.AnimalGroupMasterSome".Translate(handled.Count, animals.Count) + ")";
            }

            options.Add(new FloatMenuOption(text, () => handled.ForEach(p => p.playerSettings.Master = colonist)));
        }

        Find.WindowStack.Add(new FloatMenu(options));
    }

    private static void DrawMedicalCare(Rect rect, List<Pawn> pawns)
    {
        eligible.Clear();
        foreach (Pawn pawn in pawns)
        {
            if (pawn.playerSettings != null)
            {
                eligible.Add(pawn);
            }
        }

        if (eligible.Count == 0)
        {
            return;
        }

        MedicalCareCategory care = eligible[0].playerSettings.medCare;
        bool mixed = false;
        foreach (Pawn pawn in eligible)
        {
            mixed |= pawn.playerSettings.medCare != care;
        }

        bool clicked = mixed
            ? Widgets.ButtonText(rect, TextCache.Key("VUIP.AnimalGroupMixedShort"))
            : Widgets.ButtonImage(rect, careTextures[(int)care]);
        if (Mouse.IsOver(rect))
        {
            string tip = TextCache.Key("VUIP.AnimalGroupApplyTip", eligible.Count.ToStringCached());
            TooltipHandler.TipRegion(rect, (mixed ? TextCache.Key("VUIP.AnimalGroupMixed") : care.GetLabel().CapitalizeFirst()) + "\n\n" + tip);
        }

        if (!clicked)
        {
            return;
        }

        List<Pawn> animals = eligible.ToList();
        List<FloatMenuOption> options = new List<FloatMenuOption>();
        for (int i = 0; i < careTextures.Length; i++)
        {
            MedicalCareCategory category = (MedicalCareCategory)i;
            options.Add(new FloatMenuOption(category.GetLabel().CapitalizeFirst(), () => animals.ForEach(p => p.playerSettings.medCare = category),
                careTextures[i], Color.white));
        }

        Find.WindowStack.Add(new FloatMenu(options));
    }

    // Matches the area selectors in the cells below; clicking an area assigns it to every animal that can take one.
    private static void DrawAllowedArea(Rect rect, List<Pawn> pawns)
    {
        Map? map = Find.CurrentMap;
        eligible.Clear();
        foreach (Pawn pawn in pawns)
        {
            if (pawn.Faction == Faction.OfPlayer && pawn.playerSettings != null && pawn.playerSettings.SupportsAllowedAreas)
            {
                eligible.Add(pawn);
            }
        }

        if (map == null || eligible.Count == 0)
        {
            return;
        }

        areaOptions.Clear();
        areaOptions.Add(null);
        foreach (Area option in map.areaManager.AllAreas)
        {
            if (option.AssignableAsAllowed())
            {
                areaOptions.Add(option);
            }
        }

        float width = rect.width / areaOptions.Count;
        Text.WordWrap = false;
        for (int i = 0; i < areaOptions.Count; i++)
        {
            Area? area = areaOptions[i];
            Rect selector = new Rect(rect.x + i * width, rect.y, width, rect.height).ContractedBy(1f);
            MouseoverSounds.DoRegion(selector);
            GUI.DrawTexture(selector, area != null ? area.ColorTexture : BaseContent.GreyTex);
            string label = AreaUtility.AreaAllowedLabel_Area(area);
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(new Rect(selector.x + 3f, selector.y, selector.width - 3f, selector.height), label);
            Text.Anchor = TextAnchor.UpperLeft;
            if (AllRestrictedTo(area))
            {
                Widgets.DrawBox(selector, 2);
            }

            if (Mouse.IsOver(selector))
            {
                area?.MarkForDraw();
            }

            if (Mouse.IsOver(selector))
            {
                TooltipHandler.TipRegion(selector, label + "\n\n" + TextCache.Key("VUIP.AnimalGroupApplyTip", eligible.Count.ToStringCached()));
            }

            if (Widgets.ButtonInvisible(selector, doMouseoverSound: false))
            {
                foreach (Pawn pawn in eligible)
                {
                    pawn.playerSettings.AreaRestrictionInPawnCurrentMap = area;
                }

                SoundDefOf.Designate_DragStandard_Changed_NoCam.PlayOneShotOnCamera();
            }
        }

        Text.WordWrap = true;
    }

    private static string NoneLabel()
    {
        int generation = TextCache.Generation;
        if (generation != noneGeneration)
        {
            noneGeneration = generation;
            noneLabel = "(" + "NoneLower".Translate() + ")";
        }

        return noneLabel;
    }

    private static bool AllRestrictedTo(Area? area)
    {
        foreach (Pawn pawn in eligible)
        {
            if (pawn.playerSettings.AreaRestrictionInPawnCurrentMap != area)
            {
                return false;
            }
        }

        return true;
    }
}
