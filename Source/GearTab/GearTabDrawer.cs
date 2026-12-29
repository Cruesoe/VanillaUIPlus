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
    private const float CombatExtendedToggleHeight = 18f;

    private static UiPlusSettings Settings => UiPlusMod.Settings;

    // Each widened tab's own size. Session lifetime: the base game shares one tab instance per type.
    private static readonly Dictionary<ITab_Pawn_Gear, Vector2> Widened = new Dictionary<ITab_Pawn_Gear, Vector2>();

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
        // Combat Extended's list has the headgear button on the right and starts under the top padding, so the button sits above it on the left.
        DrawViewToggle(doll, doll || !IsCombatExtendedTab(tab)
            ? new Rect(buttonRight - ToggleWidth - 10f, 5f, ToggleWidth, Text.LineHeight)
            : new Rect(10f, 1f, ToggleWidth, CombatExtendedToggleHeight));
        if (!doll)
        {
            ResetWidth(tab);
            return false;
        }

        if (Prefs.DevMode && Widgets.ButtonText(new Rect(rect.xMax - 18f - DevButtonWidth, 5f, 115f, Text.LineHeight), "Dev tool..."))
        {
            Find.WindowStack.Add(new FloatMenu(DebugToolsPawns.PawnGearDevOptions(pawn)));
        }

        CombatExtendedGear.LessonShown();
        GearSnapshot snapshot = GearSnapshot.For(tab, pawn);
        if (Event.current.type == EventType.Layout)
        {
            Vector2 wanted = GearDollDrawer.WantedSize(snapshot);
            if (!Widened.ContainsKey(tab))
            {
                Widened[tab] = size;
            }

            size.x = wanted.x;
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
        if (!Widened.TryGetValue(tab, out Vector2 original) || !GearTabAccess.Available)
        {
            return;
        }

        Widened.Remove(tab);
        // The base game's tab sets its own height; Combat Extended's keeps the one it was made with.
        if (IsCombatExtendedTab(tab))
        {
            GearTabAccess.Size(tab) = original;
        }
        else
        {
            GearTabAccess.Size(tab).x = VanillaWidth;
        }
    }

    private static bool IsCombatExtendedTab(ITab_Pawn_Gear tab) => PawnReadout.CombatExtendedActive && tab.GetType() != typeof(ITab_Pawn_Gear);

    private static void DrawViewToggle(bool doll, Rect button)
    {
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
