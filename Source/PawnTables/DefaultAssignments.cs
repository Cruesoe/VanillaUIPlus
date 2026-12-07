using System.Collections.Generic;
using RimWorld;
using Verse;

namespace VanillaUIPlus;

public static class DefaultAssignments
{
    private static AssignDefaults? Get(bool slave)
    {
        return slave ? UiPlusMod.Settings.defaultAssignmentsSlave : UiPlusMod.Settings.defaultAssignments;
    }

    public static bool IsSet(bool slave) => Get(slave) != null;

    public static bool CanReceiveDefaults(Pawn pawn)
    {
        return NewColonistDefaults.IsColonyHumanlike(pawn) && pawn.outfits != null && Current.Game != null;
    }

    // Runs for every Assign tab row each frame: reads the pawn directly and never creates stock entries.
    public static bool Matches(Pawn pawn, bool slave)
    {
        AssignDefaults? defaults = Get(slave);
        if (defaults == null || !CanReceiveDefaults(pawn))
        {
            return false;
        }

        Pawn_PlayerSettings? settings = pawn.playerSettings;
        if (settings != null)
        {
            if (defaults.hostilityResponse is { } response
                && CanUse(pawn, response)
                && settings.hostilityResponse != response)
            {
                return false;
            }

            if (defaults.medicalCare is { } care && !pawn.IsSlave && settings.medCare != care)
            {
                return false;
            }
        }

        Game game = Current.Game;
        if (!SamePolicy(defaults.apparelPolicy, pawn.outfits.CurrentApparelPolicy, game.outfitDatabase.AllOutfits)
            || !SamePolicy(defaults.foodPolicy, pawn.foodRestriction?.CurrentFoodPolicy, game.foodRestrictionDatabase.AllFoodRestrictions)
            || !SamePolicy(defaults.drugPolicy, pawn.drugs?.CurrentPolicy, game.drugPolicyDatabase.AllPolicies)
            || !SamePolicy(defaults.readingPolicy, pawn.reading?.CurrentPolicy, game.readingPolicyDatabase.AllReadingPolicies))
        {
            return false;
        }

        if (pawn.inventoryStock != null)
        {
            foreach (InventoryStockGroupDef group in DefDatabase<InventoryStockGroupDef>.AllDefsListForReading)
            {
                ReadStock(pawn.inventoryStock, group, out ThingDef? thing, out int count);
                if (defaults.stockCounts.TryGetValue(group.defName, out int savedCount)
                    && ClampCount(group, savedCount) != count)
                {
                    return false;
                }

                if (defaults.stockThings.TryGetValue(group.defName, out string? savedThing)
                    && thing?.defName != savedThing
                    && CachedStockThing(defaults, group, savedThing) != null)
                {
                    return false;
                }
            }
        }

        return true;
    }

    public static void SetFrom(Pawn pawn, bool slave)
    {
        Set(slave, Capture(pawn));
    }

    public static void Clear(bool slave)
    {
        Set(slave, null);
    }

    private static void Set(bool slave, AssignDefaults? defaults)
    {
        if (slave)
        {
            UiPlusMod.Settings.defaultAssignmentsSlave = defaults;
        }
        else
        {
            UiPlusMod.Settings.defaultAssignments = defaults;
        }

        UiPlusMod.Instance.WriteSettings();
    }

    // A joining slave gets the slave default, or the colonist default when there's none.
    public static void ApplyTo(Pawn pawn, bool includeMedicalCare = true)
    {
        bool slave = NewColonistDefaults.JoinsAsSlave(pawn) && IsSet(true);
        Load(pawn, slave, includeMedicalCare);
    }

    // Slaves keep the slave medical default; a pawn mid-enslavement isn't a slave yet, so the caller passes includeMedicalCare.
    public static void Load(Pawn pawn, bool slave, bool includeMedicalCare = true)
    {
        AssignDefaults? defaults = Get(slave);
        if (!UiPlusMod.Settings.applyDefaultAssignments || NewColonistDefaults.SteppedAside || defaults == null || !CanReceiveDefaults(pawn))
        {
            return;
        }

        if (pawn.playerSettings != null)
        {
            if (defaults.hostilityResponse is { } response && CanUse(pawn, response))
            {
                pawn.playerSettings.hostilityResponse = response;
            }

            if (defaults.medicalCare is { } care && includeMedicalCare && !pawn.IsSlave)
            {
                pawn.playerSettings.medCare = care;
            }
        }

        Game game = Current.Game;
        ApparelPolicy? apparel = FindPolicy(game.outfitDatabase.AllOutfits, defaults.apparelPolicy);
        if (apparel != null)
        {
            pawn.outfits.CurrentApparelPolicy = apparel;
        }

        FoodPolicy? food = FindPolicy(game.foodRestrictionDatabase.AllFoodRestrictions, defaults.foodPolicy);
        if (food != null && pawn.foodRestriction != null)
        {
            pawn.foodRestriction.CurrentFoodPolicy = food;
        }

        DrugPolicy? drugs = FindPolicy(game.drugPolicyDatabase.AllPolicies, defaults.drugPolicy);
        if (drugs != null && pawn.drugs != null)
        {
            pawn.drugs.CurrentPolicy = drugs;
        }

        ReadingPolicy? reading = FindPolicy(game.readingPolicyDatabase.AllReadingPolicies, defaults.readingPolicy);
        if (reading != null && pawn.reading != null)
        {
            pawn.reading.CurrentPolicy = reading;
        }

        if (pawn.inventoryStock != null)
        {
            // Only groups that differ get an entry.
            foreach (InventoryStockGroupDef group in DefDatabase<InventoryStockGroupDef>.AllDefsListForReading)
            {
                ReadStock(pawn.inventoryStock, group, out ThingDef? currentThing, out int currentCount);
                if (defaults.stockThings.TryGetValue(group.defName, out string? thingName))
                {
                    ThingDef? thing = UsableStockThing(group, thingName);
                    if (thing != null && thing != currentThing)
                    {
                        pawn.inventoryStock.SetThingForGroup(group, thing);
                    }
                }

                if (defaults.stockCounts.TryGetValue(group.defName, out int count)
                    && ClampCount(group, count) != currentCount)
                {
                    pawn.inventoryStock.SetCountForGroup(group, count);
                }
            }
        }
    }

    private static AssignDefaults Capture(Pawn pawn)
    {
        Pawn_PlayerSettings? settings = pawn.playerSettings;
        AssignDefaults captured = new AssignDefaults
        {
            // Left out for a pawn who can't fight, whose only choices are ignore or flee.
            hostilityResponse = pawn.WorkTagIsDisabled(WorkTags.Violent) ? null : settings?.hostilityResponse,

            // A slave's medical care follows the game's slave default, not a colonist's.
            medicalCare = pawn.IsSlave ? null : settings?.medCare,

            apparelPolicy = pawn.outfits?.CurrentApparelPolicy?.label,
            foodPolicy = pawn.foodRestriction?.CurrentFoodPolicy?.label,
            drugPolicy = pawn.drugs?.CurrentPolicy?.label,
            readingPolicy = pawn.reading?.CurrentPolicy?.label
        };

        if (pawn.inventoryStock != null)
        {
            foreach (InventoryStockGroupDef group in DefDatabase<InventoryStockGroupDef>.AllDefsListForReading)
            {
                ReadStock(pawn.inventoryStock, group, out ThingDef? thing, out int count);
                if (thing != null)
                {
                    captured.stockThings[group.defName] = thing.defName;
                }

                captured.stockCounts[group.defName] = count;
            }
        }

        return captured;
    }

    // What the game reports for a group, without GetCurrentEntryFor storing a default entry on the pawn.
    private static void ReadStock(Pawn_InventoryStockTracker stock, InventoryStockGroupDef group, out ThingDef? thing, out int count)
    {
        if (stock.stockEntries.TryGetValue(group, out InventoryStockEntry? entry))
        {
            thing = entry.thingDef;
            count = entry.count;
        }
        else
        {
            thing = group.DefaultThingDef;
            count = group.min;
        }
    }

    private static int ClampCount(InventoryStockGroupDef group, int count)
    {
        return count < group.min ? group.min : count > group.max ? group.max : count;
    }

    private static ThingDef? UsableStockThing(InventoryStockGroupDef group, string defName)
    {
        ThingDef? thing = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
        return thing != null && group.thingDefs.Contains(thing) ? thing : null;
    }

    private static ThingDef? CachedStockThing(AssignDefaults defaults, InventoryStockGroupDef group, string defName)
    {
        if (!defaults.resolvedStockThings.TryGetValue(group.defName, out ThingDef? thing))
        {
            thing = UsableStockThing(group, defName);
            defaults.resolvedStockThings[group.defName] = thing;
        }

        return thing;
    }

    private static bool CanUse(Pawn pawn, HostilityResponseMode mode)
    {
        return mode != HostilityResponseMode.Attack || !pawn.WorkTagIsDisabled(WorkTags.Violent);
    }

    // A saved name this colony has no policy for can't apply, so it doesn't count as a mismatch.
    private static bool SamePolicy<T>(string? saved, Policy? current, List<T> policies) where T : Policy
    {
        return saved == null || current?.label == saved || FindPolicy(policies, saved) == null;
    }

    private static T? FindPolicy<T>(List<T> policies, string? label) where T : Policy
    {
        if (label == null)
        {
            return null;
        }

        for (int i = 0; i < policies.Count; i++)
        {
            if (policies[i].label == label)
            {
                return policies[i];
            }
        }

        return null;
    }
}
