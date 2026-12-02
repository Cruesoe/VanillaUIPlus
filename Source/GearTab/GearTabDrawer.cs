using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

/// <summary>The paper doll for humanlike pawns; the list view and every other pawn get the base game's tab.</summary>
public static class GearTabDrawer
{
    private const float TopPadding = 20f;
    public const float VanillaWidth = 460f;
    private const float BaseHeight = 450f;
    private const float ToggleWidth = 100f;
    private const float DevButtonWidth = 125f;

    private static UiPlusSettings Settings => UiPlusMod.Settings;

    // Session lifetime: the base game shares one tab instance per type.
    private static readonly HashSet<ITab_Pawn_Gear> Widened = new HashSet<ITab_Pawn_Gear>();

    /// <summary>Draws the doll and returns true, or draws only the view button and returns false for the base game to draw the list.</summary>
    public static bool Draw(ITab_Pawn_Gear tab)
    {
        Pawn pawn = GearTabAccess.SelPawnForGear(tab);
        ref Vector2 size = ref GearTabAccess.Size(tab);
        if (!GearSnapshot.CanShowDoll(tab, pawn))
        {
            ResetWidth(tab);
            return false;
        }

        Text.Font = GameFont.Small;
        Rect rect = new Rect(0f, TopPadding, size.x, size.y - TopPadding);
        float buttonRight = rect.xMax - 18f - (Prefs.DevMode ? DevButtonWidth : 0f);
        bool doll = !Settings.gearTabListView;
        DrawViewToggle(doll, buttonRight);
        if (!doll)
        {
            ResetWidth(tab);
            return false;
        }

        if (Prefs.DevMode && Widgets.ButtonText(new Rect(rect.xMax - 18f - DevButtonWidth, 5f, 115f, Text.LineHeight), "Dev tool..."))
        {
            Find.WindowStack.Add(new FloatMenu(DebugToolsPawns.PawnGearDevOptions(pawn)));
        }

        GearSnapshot snapshot = GearSnapshot.For(tab, pawn);
        if (Event.current.type == EventType.Layout)
        {
            Vector2 wanted = GearDollDrawer.WantedSize(snapshot);
            size.x = wanted.x;
            Widened.Add(tab);
            size.y = Mathf.Min(Mathf.Max(wanted.y, BaseHeight), PawnReadout.MaxTabHeight());
        }

        GearDollDrawer.Draw(tab, snapshot, rect.ContractedBy(10f));
        GUI.color = Color.white;
        Text.Anchor = TextAnchor.UpperLeft;
        return true;
    }

    // Only tabs the doll widened are set back, so mods that size the tab themselves keep their width.
    public static void ResetWidth(ITab_Pawn_Gear tab)
    {
        if (Widened.Remove(tab) && GearTabAccess.Available)
        {
            GearTabAccess.Size(tab).x = VanillaWidth;
        }
    }

    private static void DrawViewToggle(bool doll, float right)
    {
        Rect button = new Rect(right - ToggleWidth - 10f, 5f, ToggleWidth, Text.LineHeight);
        string key = doll ? "VUIP.GearShowList" : "VUIP.GearShowDoll";
        TooltipHandler.TipRegion(button, TextCache.Key(key + "Tip"));
        if (Widgets.ButtonText(button, TextCache.Key(key)))
        {
            Settings.gearTabListView = doll;
            Settings.Write();
        }
    }

    internal static void Perform(Pawn pawn, Thing thing, GearRowAction action)
    {
        switch (action.Kind)
        {
            case GearRowAction.ActionKind.RemoveToInventory:
                GearActions.OrderRemoveToInventory(pawn, (Apparel)thing);
                break;
            case GearRowAction.ActionKind.WearFromInventory:
                GearActions.OrderWearFromInventory(pawn, (Apparel)thing);
                break;
            case GearRowAction.ActionKind.UnequipToInventory:
                GearActions.UnequipToInventory(pawn, (ThingWithComps)thing);
                break;
            case GearRowAction.ActionKind.EquipFromInventory:
                GearActions.EquipFromInventory(pawn, thing);
                break;
        }
    }
}
