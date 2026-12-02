using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using RimWorld;
using Verse;

namespace VanillaUIPlus;

/// <summary>Favorites are saved as keys: the designator's type, plus the def it places, or "dropdown:" and its first element's key.</summary>
public static class QuickDialFavorites
{
    private const string DropdownPrefix = "dropdown:";

    private static readonly ConditionalWeakTable<Designator, string> Keys = new ConditionalWeakTable<Designator, string>();
    private static readonly Dictionary<string, Entry> Found = new Dictionary<string, Entry>();
    private static readonly StringBuilder Reason = new StringBuilder();

    public sealed class Entry
    {
        public Designator Designator = null!;
        public DesignationCategoryDef Category = null!;
        public bool Allowed;
    }

    private static List<string> List => UiPlusMod.Settings.quickDialFavorites;

    public static int Count => List.Count;

    public static IReadOnlyList<string> All => List;

    public static string? KeyFor(Designator designator)
    {
        if (Keys.TryGetValue(designator, out string? key))
        {
            return key;
        }

        key = designator switch
        {
            Designator_Dropdown dropdown => dropdown.Elements.Count == 0 ? null : KeyFor(dropdown.Elements[0]) is { } first ? DropdownPrefix + first : null,
            Designator_Place { PlacingDef: { } def } => designator.GetType().FullName + ":" + def.defName,
            _ => designator.GetType().FullName,
        };
        if (key != null)
        {
            Keys.Add(designator, key);
        }

        return key;
    }

    public static bool Contains(Designator designator) => KeyFor(designator) is { } key && List.Contains(key);

    public static void Toggle(Designator designator)
    {
        if (KeyFor(designator) is not { } key)
        {
            return;
        }

        if (!List.Remove(key))
        {
            List.Add(key);
        }

        UiPlusMod.Instance?.WriteSettings();
    }

    public static void Remove(int index)
    {
        List.RemoveAt(index);
        UiPlusMod.Instance?.WriteSettings();
    }

    public static void Move(int from, int to)
    {
        string key = List[from];
        List.RemoveAt(from);
        List.Insert(to > from ? to - 1 : to, key);
        UiPlusMod.Instance?.WriteSettings();
    }

    /// <summary>Finds every Architect button by key; ideology buildings come after the standard ones, so a key finds the standard button first.</summary>
    public static void Refresh()
    {
        Found.Clear();
        bool inGame = Current.ProgramState == ProgramState.Playing;
        GameRules? rules = inGame ? Current.Game.Rules : null;
        foreach (DesignationCategoryDef category in DefDatabase<DesignationCategoryDef>.AllDefsListForReading)
        {
            IEnumerable<Designator> designators = inGame ? category.AllResolvedAndIdeoDesignators : category.AllResolvedDesignators;
            foreach (Designator designator in designators)
            {
                if (KeyFor(designator) is { } key && !Found.ContainsKey(key))
                {
                    Found[key] = new Entry { Designator = designator, Category = category, Allowed = rules == null || rules.DesignatorAllowed(designator) };
                }
            }
        }
    }

    // Lifetime: until the next refresh or game unload; ideology buttons belong to the game.
    public static void Forget()
    {
        Found.Clear();
    }

    public static Entry? Find(string key) => Found.TryGetValue(key, out Entry? entry) ? entry : null;

    /// <summary>Null when the button can be used now; otherwise why not.</summary>
    public static string? Unavailable(Entry entry)
    {
        Designator designator = entry.Designator;
        if (!entry.Allowed)
        {
            return TextCache.Key("VUIP.QuickDialNotAllowed");
        }

        if (!entry.Category.Visible)
        {
            return Missing(entry.Category.researchPrerequisites);
        }

        if (designator.Visible)
        {
            return null;
        }

        return designator is Designator_Place { PlacingDef: { } def } && !def.IsResearchFinished
            ? Missing(def.researchPrerequisites)
            : TextCache.Key("VUIP.QuickDialUnavailable");
    }

    private static string Missing(List<ResearchProjectDef>? projects)
    {
        Reason.Clear();
        if (projects != null)
        {
            foreach (ResearchProjectDef project in projects)
            {
                if (!project.IsFinished)
                {
                    Reason.Append(Reason.Length == 0 ? string.Empty : ", ").Append(project.LabelCap.Resolve());
                }
            }
        }

        return Reason.Length == 0 ? TextCache.Key("VUIP.QuickDialUnavailable") : "VUIP.QuickDialNeedsResearch".Translate(Reason.ToString()).Resolve();
    }
}
