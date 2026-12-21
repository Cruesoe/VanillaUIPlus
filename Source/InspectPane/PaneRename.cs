using RimWorld;
using Verse;

namespace VanillaUIPlus;

/// <summary>What clicking the inspect pane's name renames: whatever the base game's header rename button would, or a pawn the Bio or Training tab lets you rename. Held for one frame.</summary>
public static class PaneRename
{
    public enum Kind
    {
        None,
        Pawn,
        Renameable,
        NewStorageGroup,
        AnimalPen,
        Gravship,
    }

    private static bool recording;
    private static Kind kind;
    private static object? target;
    private static string? tipKey;

    public static bool HasTarget => kind != Kind.None;

    public static string TipKey => tipKey ?? "Rename";

    public static void BeginButtons()
    {
        recording = true;
    }

    public static void EndButtons()
    {
        recording = false;
    }

    // Takes the target of a header rename button the base game draws; the button itself stays.
    public static void Record(Kind recorded, object value, string key)
    {
        if (recording)
        {
            Set(recorded, value, key);
        }
    }

    // Pawns whose rename button is on the Bio tab (CharacterCardUtility) or the Training tab (ITab_Pawn_Training) rather than the header.
    public static void AddTabPawn()
    {
        if (kind != Kind.None || Find.Selector.NumSelected != 1 || Find.Selector.SingleSelectedThing is not Pawn pawn)
        {
            return;
        }

        if (pawn.RaceProps.Humanlike)
        {
            if (pawn.IsColonist || pawn.IsColonySubhuman || DebugSettings.ShowDevGizmos)
            {
                Set(Kind.Pawn, pawn, "RenameColonist");
            }
        }
        else if (pawn.training != null && pawn.Faction == Faction.OfPlayer && !pawn.RaceProps.hideTrainingTab && (!pawn.IsMutant || pawn.mutant.Def.tameable))
        {
            Set(Kind.Pawn, pawn, "RenameAnimal");
        }
    }

    // Opens the same dialog as RenameUIUtility.DrawRenameButton for that target.
    public static void Open()
    {
        switch (kind)
        {
            case Kind.Pawn when target is Pawn pawn:
                Find.WindowStack.Add(pawn.NamePawnDialog());
                break;
            case Kind.Renameable when target is IRenameable renameable:
                Find.WindowStack.Add(new Dialog_RenameBuildingStorage(renameable));
                break;
            case Kind.NewStorageGroup when target is IStorageGroupMember member:
                Find.WindowStack.Add(new Dialog_RenameBuildingStorage_CreateNew(member));
                break;
            case Kind.AnimalPen when target is CompAnimalPenMarker marker:
                Find.WindowStack.Add(new Dialog_RenameAnimalPen(marker.parent.Map, marker));
                break;
            case Kind.Gravship when target is Building_GravEngine engine:
                Find.WindowStack.Add(new Dialog_RenameGravship(engine));
                break;
        }
    }

    public static void Clear()
    {
        recording = false;
        kind = Kind.None;
        target = null;
        tipKey = null;
    }

    private static void Set(Kind value, object renamed, string key)
    {
        kind = value;
        target = renamed;
        tipKey = key;
    }
}
