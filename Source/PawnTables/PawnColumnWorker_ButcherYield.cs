using System.Collections.Generic;
using System.Runtime.CompilerServices;
using RimWorld;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

public abstract class PawnColumnWorker_ButcherYield : PawnColumnWorker_Text
{
    private const int LabelPadding = 8;

    // Species header text and tip, rebuilt when any butcher yield is recalculated; groups are rebuilt whenever the table recaches.
    private readonly ConditionalWeakTable<AnimalGroups.AnimalGroup, GroupText> groupTexts = new ConditionalWeakTable<AnimalGroups.AnimalGroup, GroupText>();

    // The measured width, kept while the table's pawn or group list and the UI scale and language are unchanged.
    private readonly System.WeakReference<object?> widthSource = new System.WeakReference<object?>(null);
    private int widthGeneration;
    private int cachedWidth;

    private sealed class GroupText
    {
        public int Generation = -1;
        public string Label = string.Empty;
        public string Tip = string.Empty;
    }

    protected abstract ThingDef? Product(RaceProperties race);

    protected abstract int Amount(ButcherYields.Entry entry);

    protected abstract string Label(ThingDef? product, string amount);

    public override int Compare(Pawn a, Pawn b)
    {
        return Amount(ButcherYields.Get(a)).CompareTo(Amount(ButcherYields.Get(b)));
    }

    // The range of amounts across the species, collapsed animals included.
    public void DrawGroup(Rect rect, AnimalGroups.AnimalGroup group)
    {
        GroupText text = TextFor(group);
        AnimalGroupControls.DrawLabel(rect, text.Label, text.Tip);
    }

    // Wide enough for the longest text in the table, species headers and collapsed animals included; measured when the table recaches.
    public override int GetMinWidth(PawnTable table)
    {
        List<AnimalGroups.AnimalGroup>? groups = AnimalGroups.Get(table);
        object source = groups ?? (object)table.PawnsListForReading;
        int generation = TextCache.Generation;
        if (widthSource.TryGetTarget(out object? measured) && measured == source && generation == widthGeneration)
        {
            return cachedWidth;
        }

        int result = base.GetMinWidth(table);
        GameFont font = Text.Font;
        Text.Font = GameFont.Small;
        if (groups != null)
        {
            foreach (AnimalGroups.AnimalGroup group in groups)
            {
                result = Mathf.Max(result, LabelWidth(TextFor(group).Label), LabelWidth(group.Pawns));
            }
        }
        else
        {
            result = Mathf.Max(result, LabelWidth(table.PawnsListForReading));
        }

        Text.Font = font;
        widthSource.SetTarget(source);
        widthGeneration = generation;
        cachedWidth = result;
        return result;
    }

    private GroupText TextFor(AnimalGroups.AnimalGroup group)
    {
        if (!groupTexts.TryGetValue(group, out GroupText? text))
        {
            text = new GroupText();
            groupTexts.Add(group, text);
        }

        if (text.Generation != ButcherYields.Generation)
        {
            int min = int.MaxValue;
            int max = 0;
            foreach (Pawn pawn in group.Pawns)
            {
                int amount = Amount(ButcherYields.Get(pawn));
                min = Mathf.Min(min, amount);
                max = Mathf.Max(max, amount);
            }

            ThingDef? product = max > 0 ? Product(group.Pawns[0].RaceProps) : null;
            string range = min == max ? max.ToString() : min + "–" + max;
            text.Label = Label(product, range);
            text.Tip = ButcherYields.Tip(product, range);
            text.Generation = ButcherYields.Generation;
        }

        return text;
    }

    private int LabelWidth(List<Pawn> pawns)
    {
        int width = 0;
        foreach (Pawn pawn in pawns)
        {
            width = Mathf.Max(width, LabelWidth(GetTextFor(pawn)));
        }

        return width;
    }

    private static int LabelWidth(string text)
    {
        return Mathf.CeilToInt(Text.CalcSize(text).x) + LabelPadding;
    }
}
