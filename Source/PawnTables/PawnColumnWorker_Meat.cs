using Verse;

namespace VanillaUIPlus;

public class PawnColumnWorker_Meat : PawnColumnWorker_ButcherYield
{
    public override bool VisibleCurrently => UiPlusMod.Settings.showMeatColumn && base.VisibleCurrently;

    protected override string GetTextFor(Pawn pawn)
    {
        return ButcherYields.Get(pawn).MeatText;
    }

    protected override string? GetTip(Pawn pawn)
    {
        return ButcherYields.Get(pawn).MeatTip;
    }

    protected override ThingDef? Product(RaceProperties race)
    {
        return race.meatDef;
    }

    protected override int Amount(ButcherYields.Entry entry)
    {
        return entry.Meat;
    }

    protected override string Label(ThingDef? product, string amount)
    {
        return product == null ? "-" : amount;
    }
}
