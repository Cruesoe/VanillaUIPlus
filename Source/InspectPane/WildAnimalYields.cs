using System.Text;
using RimWorld;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

public static class WildAnimalYields
{
    // The inspect text is rebuilt every frame for the selected animal; the yields are recalculated this often instead.
    private const float RefreshSeconds = 2f;

    private static Pawn? cachedPawn;
    private static bool cachedCards;
    private static float cachedAt;
    private static string cachedText = string.Empty;

    // Whether the selected creature shows its yields and revenge chance as cards; the inspect text then leaves them out.
    public static bool ShowsCards(Pawn pawn)
    {
        return UiPlusMod.Settings.showWildAnimalYields && !pawn.Dead && pawn.RaceProps.Animal && pawn.Faction == null;
    }

    public static string Cached(Pawn pawn)
    {
        float now = Time.realtimeSinceStartup;
        bool cards = PawnReadout.CardPawn() == pawn;
        if (pawn != cachedPawn || cards != cachedCards || now - cachedAt >= RefreshSeconds || now < cachedAt)
        {
            cachedPawn = pawn;
            cachedCards = cards;
            cachedAt = now;
            cachedText = Describe(pawn, cards);
        }

        return cachedText;
    }

    // Drops the cached animal so an unloaded game isn't kept in memory.
    public static void Forget()
    {
        cachedPawn = null;
        cachedText = string.Empty;
    }

    // Meat and leather use the same stats as Pawn.ButcherProducts, before the butcher's efficiency.
    public static string Describe(Pawn pawn, bool cards = false)
    {
        StringBuilder sb = new StringBuilder();
        RaceProperties race = pawn.RaceProps;
        string? meat = Amount(pawn, race.meatDef, StatDefOf.MeatAmount);
        string? leather = Amount(pawn, race.leatherDef, StatDefOf.LeatherAmount);
        if (!cards && (meat != null || leather != null))
        {
            string products = meat != null && leather != null ? meat + ", " + leather : meat ?? leather!;
            sb.Append("VUIP.WildYieldButchering".Translate(products));
        }

        CompProperties_Shearable? shearable = pawn.def.GetCompProperties<CompProperties_Shearable>();
        if (shearable?.woolDef != null && shearable.woolAmount > 0)
        {
            if (sb.Length > 0)
            {
                sb.Append('\n');
            }

            sb.Append("VUIP.WildYieldShearing".Translate(shearable.woolAmount, shearable.woolDef.label, shearable.shearIntervalDays));
        }

        if (cards)
        {
            return sb.ToString();
        }

        // Same figure as the Wildlife tab's revenge column: the race's chance, the difficulty factor and scaria, before distance or the attacker's stealth.
        if (sb.Length > 0)
        {
            sb.Append('\n');
        }

        sb.Append("HarmedRevengeChance".Translate()).Append(": ").Append(PawnUtility.GetManhunterOnDamageChance(pawn).ToStringPercent());
        return sb.ToString();
    }

    private static string? Amount(Pawn pawn, ThingDef? def, StatDef stat)
    {
        int amount = ButcherAmount(pawn, def, stat);
        return amount > 0 ? amount + " " + def!.label : null;
    }

    public static int ButcherAmount(Pawn pawn, ThingDef? product, StatDef stat)
    {
        return product == null ? 0 : Mathf.Max(0, Mathf.RoundToInt(pawn.GetStatValue(stat)));
    }
}
