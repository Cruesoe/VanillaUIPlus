using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace VanillaUIPlus;

// Sorts the scenario list low-tech to high-tech; the page asks every frame, so each category's order is reused until its contents change.
[HarmonyPatch(typeof(ScenarioLister), nameof(ScenarioLister.ScenariosInCategory))]
public static class Patch_ScenarioLister_ScenariosInCategory
{
    // Genesis: The Beginning's scenario always leads the list; it shares a faction with VFE Tribals' "Wild Men", so it's matched by def.
    private const string TheBeginningDefName = "Genesis_TheBeginning";

    private static readonly List<Scenario> Current = new List<Scenario>();
    private static readonly Dictionary<ScenarioCategory, (List<Scenario> Source, List<Scenario> Sorted)> Sorted =
        new Dictionary<ScenarioCategory, (List<Scenario>, List<Scenario>)>();

    public static void Postfix(ScenarioCategory cat, ref IEnumerable<Scenario> __result)
    {
        if (!UiPlusMod.Settings.sortScenarioListByTechLevel)
        {
            return;
        }

        Current.Clear();
        Current.AddRange(__result);
        if (Sorted.TryGetValue(cat, out (List<Scenario> Source, List<Scenario> Sorted) cached) && SameScenarios(cached.Source, Current))
        {
            __result = cached.Sorted;
            return;
        }

        List<Scenario> source = new List<Scenario>(Current);
        Scenario? theBeginning = DefDatabase<ScenarioDef>.GetNamedSilentFail(TheBeginningDefName)?.scenario;
        List<Scenario> sorted = source
            .OrderBy(scen => scen != theBeginning)
            .ThenBy(ScenarioTechLevelUtility.TechLevelOf)
            .ToList();
        Sorted[cat] = (source, sorted);
        __result = sorted;
    }

    private static bool SameScenarios(List<Scenario> a, List<Scenario> b)
    {
        if (a.Count != b.Count)
        {
            return false;
        }

        for (int i = 0; i < a.Count; i++)
        {
            if (!ReferenceEquals(a[i], b[i]))
            {
                return false;
            }
        }

        return true;
    }
}
