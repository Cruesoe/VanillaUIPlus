using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace VanillaUIPlus;

/// <summary>
/// Grouped Pawns Lists: the pawn tables it groups (its per-table setting) are left to it, since it sorts each group through PrimarySortFunction.
/// </summary>
public static class GroupedPawnsListsCompat
{
    public const string PackageId = "name.krypt.rimworld.pawntablegrouped";
    public const string ModName = "Grouped Pawns Lists";

    private static readonly AccessTools.FieldRef<PawnTable, PawnTableDef> tableDef = AccessTools.FieldRefAccess<PawnTable, PawnTableDef>("def");

    private static bool resolved;
    private static Func<object?>? settings;
    private static FieldInfo? tablesEnabled;

    // True when Grouped Pawns Lists groups tables of this def
    public static bool Handles(PawnTableDef? def)
    {
        Resolve();
        if (def == null || settings == null || tablesEnabled == null)
        {
            return false;
        }

        return settings() is { } current && tablesEnabled.GetValue(current) is HashSet<string> enabled && enabled.Contains(def.defName);
    }

    public static bool Handles(PawnTable table) => Handles(tableDef(table));

    private static void Resolve()
    {
        if (resolved)
        {
            return;
        }

        resolved = true;
        if (!ModsConfig.IsActive(PackageId))
        {
            return;
        }

        MethodInfo? getter = AccessTools.PropertyGetter(AccessTools.TypeByName("PawnTableGrouped.Mod"), "Settings");
        tablesEnabled = AccessTools.Field(AccessTools.TypeByName("PawnTableGrouped.Settings"), "pawnTablesEnabled");
        if (getter == null || tablesEnabled == null)
        {
            Log.Warning("[Vanilla UI+] Grouped Pawns Lists is active but its table settings were not found; species grouping may hide its rows.");
            tablesEnabled = null;
            return;
        }

        settings = (Func<object?>)Delegate.CreateDelegate(typeof(Func<object?>), getter);
    }
}
