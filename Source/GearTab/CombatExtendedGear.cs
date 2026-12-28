using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

/// <summary>Combat Extended's Gear tab members. Each part is optional: without it, that part behaves as in the base game.</summary>
public static class CombatExtendedGear
{
    private static bool resolved;
    private static LoadedLanguage? defsLanguage;

    private static Type? inventoryType;
    private static Func<object, float>? currentWeight;
    private static Func<object, float>? capacityWeight;
    private static Func<object, float>? currentBulk;
    private static Func<object, float>? capacityBulk;
    private static MethodInfo? trySwitchToWeapon;
    private static Func<Pawn, string>? weightTip;
    private static Func<Pawn, string>? bulkTip;
    private static StatDef? bulkStat;
    private static StatDef? carryBulkStat;
    private static ConceptDef? massConcept;

    private static Func<Pawn, Thing, bool>? isHeld;
    private static Action<Pawn, Thing>? forgetHeld;

    private static Type? ammoType;
    private static Func<object, bool>? hasMagazine;
    private static Func<object, int>? magazineCount;
    private static Func<object, int>? magazineSize;
    private static PropertyInfo? currentAmmo;

    private static MethodInfo? generateLoadout;
    private static MethodInfo? addLoadout;
    private static PropertyInfo? loadoutSlots;
    private static MethodInfo? dropHaul;
    private static Type? platformType;
    private static Type? attachmentsEditorType;
    private static readonly List<ApparelLayerDef> CarryLayers = new List<ApparelLayerDef>();

    public static bool Active
    {
        get
        {
            if (!PawnReadout.CombatExtendedActive)
            {
                return false;
            }

            Resolve();
            ResolveDefs();
            return true;
        }
    }

    // No Bulk for Combat Extended hides the capacity stat and raises it to its maximum.
    private static bool BulkInUse => bulkStat != null && carryBulkStat != null && !carryBulkStat.alwaysHide;

    public static bool TryGetWeight(Pawn pawn, out float weight, out float capacity)
    {
        weight = capacity = 0f;
        if (!Active || currentWeight == null || capacityWeight == null || Comp(pawn, inventoryType) is not { } comp)
        {
            return false;
        }

        weight = currentWeight(comp);
        capacity = capacityWeight(comp);
        return true;
    }

    /// <summary>False when a mod has made bulk unlimited.</summary>
    public static bool TryGetBulk(Pawn pawn, out float bulk, out float capacity)
    {
        bulk = capacity = 0f;
        if (!Active || !BulkInUse || currentBulk == null || capacityBulk == null || Comp(pawn, inventoryType) is not { } comp)
        {
            return false;
        }

        bulk = currentBulk(comp);
        capacity = capacityBulk(comp);
        return capacity < carryBulkStat!.maxValue;
    }

    public static string WeightTip(Pawn pawn) => weightTip?.Invoke(pawn) ?? string.Empty;

    public static string BulkTip(Pawn pawn) => bulkTip?.Invoke(pawn) ?? string.Empty;

    /// <summary>The stack's bulk, or null when bulk isn't in use.</summary>
    public static float? Bulk(Thing thing) => Active && BulkInUse ? thing.GetStatValue(bulkStat!) * thing.stackCount : null;

    /// <summary>Marks Combat Extended's mass and bulk lesson as learned, as its own tab does.</summary>
    public static void LessonShown()
    {
        if (Active && massConcept != null)
        {
            PlayerKnowledgeDatabase.KnowledgeDemonstrated(massConcept, KnowledgeAmount.FrameDisplayed);
        }
    }

    /// <summary>Armor that fills a bar: marine armor's own rating.</summary>
    public static float FullArmor(StatDef stat)
    {
        ThingDef? marine = DefDatabase<ThingDef>.GetNamedSilentFail("Apparel_PowerArmor");
        return Mathf.Max(marine?.GetStatValueAbstract(stat) ?? 1f, 1f);
    }

    /// <summary>Webbing, backpacks and shields: worn over the torso or shoulders without taking a clothing layer.</summary>
    public static bool IsCarryGear(List<ApparelLayerDef> layers)
    {
        if (!Active || layers.Count == 0)
        {
            return false;
        }

        for (int i = 0; i < layers.Count; i++)
        {
            if (!CarryLayers.Contains(layers[i]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Kept in the inventory whatever the loadout says.</summary>
    public static bool IsHeld(Pawn pawn, Thing thing) => Active && isHeld != null && isHeld(pawn, thing);

    public static bool CanForgetHeld => forgetHeld != null;

    public static void ForgetHeld(Pawn pawn, Thing thing)
    {
        forgetHeld?.Invoke(pawn, thing);
        GearSnapshot.Invalidate();
    }

    /// <summary>The ammo is null when Combat Extended's ammo system is off.</summary>
    public static bool TryGetMagazine(Thing weapon, out int loaded, out int size, out Def? ammo)
    {
        loaded = size = 0;
        ammo = null;
        if (!Active || hasMagazine == null || magazineCount == null || magazineSize == null
            || weapon is not ThingWithComps withComps || Comp(withComps, ammoType) is not { } comp || !hasMagazine(comp))
        {
            return false;
        }

        loaded = magazineCount(comp);
        size = magazineSize(comp);
        ammo = currentAmmo?.GetValue(comp) as Def;
        return true;
    }

    /// <summary>Combat Extended's own weapon switch, which drops the current weapon if it won't fit; false when it isn't available.</summary>
    public static bool TrySwitchToWeapon(Pawn pawn, Thing weapon)
    {
        if (!Active || trySwitchToWeapon == null || weapon is not ThingWithComps || Comp(pawn, inventoryType) is not { } comp)
        {
            return false;
        }

        trySwitchToWeapon.Invoke(comp, new object[] { weapon, true });
        GearSnapshot.Invalidate();
        return true;
    }

    /// <summary>Whether to offer a loadout made from the pawn's gear: for colonists whose loadout is empty, as Combat Extended does.</summary>
    public static bool CanMakeLoadout(Pawn pawn)
    {
        return Active && generateLoadout != null && addLoadout != null && loadoutSlots != null && pawn.IsColonist && CombatExtendedLoadouts.Available
            && CombatExtendedLoadouts.Loadout(pawn) is { } loadout && loadoutSlots.GetValue(loadout) is ICollection { Count: 0 };
    }

    public static void MakeLoadout(Pawn pawn)
    {
        if (generateLoadout?.Invoke(null, new object[] { pawn }) is not { } loadout)
        {
            return;
        }

        addLoadout!.Invoke(null, new[] { loadout });
        CombatExtendedLoadouts.Assign(pawn, loadout);
        if (CombatExtendedLoadouts.ManageDialog(loadout) is { } dialog)
        {
            Find.WindowStack.Add(dialog);
        }
    }

    public static bool CanDropHaul(ITab_Pawn_Gear tab) => Active && dropHaul != null && dropHaul.DeclaringType!.IsInstanceOfType(tab);

    public static void DropHaul(ITab_Pawn_Gear tab, Thing thing) => dropHaul!.Invoke(tab, new object[] { thing });

    public static bool HasAttachments(Thing thing)
    {
        return Active && platformType != null && attachmentsEditorType != null && platformType.IsInstanceOfType(thing);
    }

    public static void OpenAttachments(Thing weapon)
    {
        if (Activator.CreateInstance(attachmentsEditorType!, weapon) is Window window)
        {
            Find.WindowStack.Add(window);
        }
    }

    private static ThingComp? Comp(ThingWithComps thing, Type? type)
    {
        if (type == null)
        {
            return null;
        }

        List<ThingComp> comps = thing.AllComps;
        for (int i = 0; i < comps.Count; i++)
        {
            if (type.IsInstanceOfType(comps[i]))
            {
                return comps[i];
            }
        }

        return null;
    }

    private static void Resolve()
    {
        if (resolved)
        {
            return;
        }

        resolved = true;
        inventoryType = AccessTools.TypeByName("CombatExtended.CompInventory");
        if (inventoryType != null)
        {
            currentWeight = Getter<float>(inventoryType, "currentWeight");
            capacityWeight = Getter<float>(inventoryType, "capacityWeight");
            currentBulk = Getter<float>(inventoryType, "currentBulk");
            capacityBulk = Getter<float>(inventoryType, "capacityBulk");
            trySwitchToWeapon = AccessTools.Method(inventoryType, "TrySwitchToWeapon", new[] { typeof(ThingWithComps), typeof(bool) });
            ReflectionGuard.Found("CompInventory", "TrySwitchToWeapon", trySwitchToWeapon);
        }

        Type? loadouts = AccessTools.TypeByName("CombatExtended.Utility_Loadouts");
        if (loadouts != null)
        {
            weightTip = ReflectionGuard.Delegate<Func<Pawn, string>>("Utility_Loadouts", "GetWeightTip",
                AccessTools.Method(loadouts, "GetWeightTip", new[] { typeof(Pawn) }));
            bulkTip = ReflectionGuard.Delegate<Func<Pawn, string>>("Utility_Loadouts", "GetBulkTip",
                AccessTools.Method(loadouts, "GetBulkTip", new[] { typeof(Pawn) }));
            generateLoadout = AccessTools.Method(loadouts, "GenerateLoadoutFromPawn", new[] { typeof(Pawn) });
            ReflectionGuard.Found("Utility_Loadouts", "GenerateLoadoutFromPawn", generateLoadout);
        }

        Type? manager = AccessTools.TypeByName("CombatExtended.LoadoutManager");
        Type? loadoutType = AccessTools.TypeByName("CombatExtended.Loadout");
        if (manager != null && loadoutType != null)
        {
            addLoadout = AccessTools.Method(manager, "AddLoadout", new[] { loadoutType });
            loadoutSlots = AccessTools.Property(loadoutType, "Slots");
        }

        Type? hold = AccessTools.TypeByName("CombatExtended.Utility_HoldTracker");
        if (hold != null)
        {
            isHeld = ReflectionGuard.Delegate<Func<Pawn, Thing, bool>>("Utility_HoldTracker", "HoldTrackerIsHeld",
                AccessTools.Method(hold, "HoldTrackerIsHeld", new[] { typeof(Pawn), typeof(Thing) }));
            forgetHeld = ReflectionGuard.Delegate<Action<Pawn, Thing>>("Utility_HoldTracker", "HoldTrackerForget",
                AccessTools.Method(hold, "HoldTrackerForget", new[] { typeof(Pawn), typeof(Thing) }));
        }

        ammoType = AccessTools.TypeByName("CombatExtended.CompAmmoUser");
        if (ammoType != null)
        {
            hasMagazine = Getter<bool>(ammoType, "HasMagazine");
            magazineCount = Getter<int>(ammoType, "CurMagCount");
            magazineSize = Getter<int>(ammoType, "MagSize");
            currentAmmo = AccessTools.Property(ammoType, "CurrentAmmo");
        }

        Type? tab = AccessTools.TypeByName("CombatExtended.ITab_Inventory");
        dropHaul = tab == null ? null : AccessTools.Method(tab, "InterfaceDropHaul", new[] { typeof(Thing) });
        platformType = AccessTools.TypeByName("CombatExtended.WeaponPlatform");
        attachmentsEditorType = AccessTools.TypeByName("CombatExtended.Window_AttachmentsEditor");
    }

    // Again after a language switch, which reloads every def.
    private static void ResolveDefs()
    {
        LoadedLanguage language = LanguageDatabase.activeLanguage;
        if (language == defsLanguage)
        {
            return;
        }

        defsLanguage = language;
        CarryLayers.Clear();
        bulkStat = DefDatabase<StatDef>.GetNamedSilentFail("Bulk");
        carryBulkStat = DefDatabase<StatDef>.GetNamedSilentFail("CarryBulk");
        massConcept = DefDatabase<ConceptDef>.GetNamedSilentFail("CE_InventoryWeightBulk");
        foreach (string name in new[] { "Webbing", "Backpack", "Shield" })
        {
            if (DefDatabase<ApparelLayerDef>.GetNamedSilentFail(name) is { } layer)
            {
                CarryLayers.Add(layer);
            }
        }
    }

    private static Func<object, T>? Getter<T>(Type type, string property)
    {
        return ReflectionGuard.UntypedDelegate<T>(type.Name, property, AccessTools.PropertyGetter(type, property));
    }
}
