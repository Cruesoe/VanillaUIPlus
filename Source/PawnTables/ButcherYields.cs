using System.Collections.Generic;
using RimWorld;
using Verse;

namespace VanillaUIPlus;

// Meat and leather per animal for the Wildlife tab's columns; cleared when a pawn table tab opens and when the game is unloaded.
public static class ButcherYields
{
    // Amounts are recalculated after this many ticks.
    private const int RefreshTicks = 2500;

    // Changes whenever any entry is recalculated or cleared.
    public static int Generation { get; private set; }

    private static readonly Dictionary<Pawn, Entry> entries = new Dictionary<Pawn, Entry>();

    public sealed class Entry
    {
        public int Tick;
        public int Meat;
        public int Leather;
        public string MeatText = string.Empty;
        public string MeatTip = string.Empty;
        public string LeatherText = string.Empty;
        public string LeatherTip = string.Empty;
    }

    public static Entry Get(Pawn pawn)
    {
        int now = Find.TickManager.TicksGame;
        if (!entries.TryGetValue(pawn, out Entry? entry))
        {
            entry = new Entry();
            entries.Add(pawn, entry);
            Refresh(pawn, entry, now);
        }
        else if (now - entry.Tick >= RefreshTicks || now < entry.Tick)
        {
            Refresh(pawn, entry, now);
        }

        return entry;
    }

    public static void Forget()
    {
        entries.Clear();
        Generation++;
    }

    // Leather column text: the amount and the leather's name, or "-" when the animal gives none.
    public static string LeatherLabel(ThingDef? leather, string amount)
    {
        return leather == null ? "-" : amount + " " + leather.LabelCap;
    }

    public static string Tip(ThingDef? product, string amount)
    {
        return product == null ? string.Empty : amount + " " + product.label + "\n\n" + TextCache.Key("VUIP.PawnPaneYieldTip");
    }

    private static void Refresh(Pawn pawn, Entry entry, int now)
    {
        RaceProperties race = pawn.RaceProps;
        entry.Tick = now;
        Generation++;
        entry.Meat = WildAnimalYields.ButcherAmount(pawn, race.meatDef, StatDefOf.MeatAmount);
        entry.Leather = WildAnimalYields.ButcherAmount(pawn, race.leatherDef, StatDefOf.LeatherAmount);
        ThingDef? meat = entry.Meat > 0 ? race.meatDef : null;
        ThingDef? leather = entry.Leather > 0 ? race.leatherDef : null;
        string meatAmount = entry.Meat.ToString();
        string leatherAmount = entry.Leather.ToString();
        entry.MeatText = meat == null ? "-" : meatAmount;
        entry.MeatTip = Tip(meat, meatAmount);
        entry.LeatherText = LeatherLabel(leather, leatherAmount);
        entry.LeatherTip = Tip(leather, leatherAmount);
    }
}
