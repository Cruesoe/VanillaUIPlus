using System;
using Verse;

namespace VanillaUIPlus;

public class PawnColumnWorker_Leather : PawnColumnWorker_ButcherYield
{
    public override bool VisibleCurrently => UiPlusMod.Settings.showLeatherColumn && base.VisibleCurrently;

    protected override string GetTextFor(Pawn pawn)
    {
        return ButcherYields.Get(pawn).LeatherText;
    }

    protected override string? GetTip(Pawn pawn)
    {
        return ButcherYields.Get(pawn).LeatherTip;
    }

    protected override ThingDef? Product(RaceProperties race)
    {
        return race.leatherDef;
    }

    protected override int Amount(ButcherYields.Entry entry)
    {
        return entry.Leather;
    }

    protected override string Label(ThingDef? product, string amount)
    {
        return ButcherYields.LeatherLabel(product, amount);
    }

    // By leather type, then amount.
    public override int Compare(Pawn a, Pawn b)
    {
        int byLeather = string.Compare(a.RaceProps.leatherDef?.label, b.RaceProps.leatherDef?.label, StringComparison.CurrentCulture);
        return byLeather != 0 ? byLeather : base.Compare(a, b);
    }
}
