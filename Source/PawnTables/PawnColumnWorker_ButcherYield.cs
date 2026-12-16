using System.Collections.Generic;
using System.Runtime.CompilerServices;
using RimWorld;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

public abstract class PawnColumnWorker_ButcherYield : PawnColumnWorker_Text
{
    private const int LabelPadding = 8;

    // Species header text and tip; groups are rebuilt whenever the table recaches.
    private readonly ConditionalWeakTable<AnimalGroups.AnimalGroup, string[]> groupTexts = new ConditionalWeakTable<AnimalGroups.AnimalGroup, string[]>();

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
        string[] text = GroupText(group);
        AnimalGroupControls.DrawLabel(rect, text[0], text[1]);
    }

    // Wide enough for the longest text in the table, species headers and collapsed animals included; measured when the table recaches.
    public override int GetMinWidth(PawnTable table)
    {
        int width = base.GetMinWidth(table);
        GameFont font = Text.Font;
        Text.Font = GameFont.Small;
        if (AnimalGroups.Get(table) is { } groups)
        {
            foreach (AnimalGroups.AnimalGroup group in groups)
            {
                width = Mathf.Max(width, LabelWidth(GroupText(group)[0]), LabelWidth(group.Pawns));
            }
        }
        else
        {
            width = Mathf.Max(width, LabelWidth(table.PawnsListForReading));
        }

        Text.Font = font;
        return width;
    }

    private string[] GroupText(AnimalGroups.AnimalGroup group)
    {
        if (!groupTexts.TryGetValue(group, out string[]? text))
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
            text = new[] { Label(product, range), ButcherYields.Tip(product, range) };
            groupTexts.Add(group, text);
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
