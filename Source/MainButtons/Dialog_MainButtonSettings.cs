using RimWorld;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

/// <summary>Edits the main bar: a preview of the bar, the layout as a tree, and the selected tab's or menu's details.</summary>
public sealed partial class Dialog_MainButtonSettings : Window
{
    private const float HeaderHeight = 36f;
    private const float PreviewHeight = 36f;
    private const float ColumnGap = 12f;

    private MainButtonLayoutEntry? selected;
    private MainButtonLayoutEntry? dragging;
    private Drop drop;
    // Set when a name field edit hasn't been saved yet; saved on close.
    private bool unsaved;

    public Dialog_MainButtonSettings(MainButtonLayoutEntry? select = null)
    {
        selected = select;
        doCloseX = true;
        closeOnCancel = true;
        absorbInputAroundWindow = true;
        forcePause = false;
    }

    public override Vector2 InitialSize => new Vector2(
        Mathf.Min(1000f, UI.screenWidth - 40f),
        Mathf.Min(780f, UI.screenHeight - 40f));

    public override void PreOpen()
    {
        base.PreOpen();
        MainButtonLayout.EnsureInitialized();
    }

    public override void PostClose()
    {
        base.PostClose();
        if (unsaved)
        {
            UiPlusMod.Instance.WriteSettings();
        }
    }

    public override void DoWindowContents(Rect inRect)
    {
        Text.Font = GameFont.Small;
        drop = default;
        DrawHeader(new Rect(inRect.x, inRect.y, inRect.width, HeaderHeight));

        float y = inRect.y + HeaderHeight + 8f;
        Rect hint = new Rect(inRect.x, y, inRect.width, 24f);
        GUI.color = UiStyle.Muted;
        Widgets.Label(hint, TextCache.Key("VUIP.MainBarPreviewHint"));
        GUI.color = Color.white;
        y = hint.yMax + 2f;
        DrawPreview(new Rect(inRect.x, y, inRect.width, PreviewHeight));
        y += PreviewHeight + 14f;

        float leftWidth = Mathf.Floor((inRect.width - ColumnGap) * 0.5f);
        Rect left = new Rect(inRect.x, y, leftWidth, inRect.yMax - y);
        Rect right = new Rect(left.xMax + ColumnGap, y, inRect.xMax - left.xMax - ColumnGap, inRect.yMax - y);
        DrawTree(left);
        DrawDetails(right);
        FinishDrag();
    }

    private void DrawHeader(Rect row)
    {
        Rect resetRect = new Rect(row.xMax - 120f, row.y + 3f, 120f, 30f);
        Text.Font = GameFont.Medium;
        Text.Anchor = TextAnchor.MiddleLeft;
        Widgets.Label(new Rect(row.x, row.y, resetRect.x - row.x - 8f, row.height), TextCache.Key("VUIP.ConfigureMainBar"));
        Text.Anchor = TextAnchor.UpperLeft;
        Text.Font = GameFont.Small;
        TooltipHandler.TipRegion(resetRect, TextCache.Key("VUIP.SectionMainBarResetTip"));
        if (Widgets.ButtonText(resetRect, TextCache.Key("VUIP.ResetSection")))
        {
            Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(TextCache.Key("VUIP.SectionMainBarResetTip"), () =>
            {
                MainButtonLayout.ResetToDefaults();
                UiPlusMod.Instance.WriteSettings();
                Select(null);
            }, destructive: true));
        }
    }

    private void Select(MainButtonLayoutEntry? entry)
    {
        if (ReferenceEquals(entry, selected))
        {
            return;
        }

        selected = entry;
        nameBuffer = null;
        GUI.FocusControl(null);
    }

    // Drops what is dragged where the preview or the tree last marked, once the mouse is let go.
    private void FinishDrag()
    {
        if (dragging == null)
        {
            return;
        }

        if (Event.current.rawType != EventType.MouseUp && Event.current.type != EventType.MouseUp)
        {
            return;
        }

        MainButtonLayoutEntry moved = dragging;
        dragging = null;
        if (drop.GroupWith != null)
        {
            Select(MainButtonLayout.GroupIntoNewMenu(drop.GroupWith, moved));
        }
        else if (drop.Valid)
        {
            MainButtonLayout.Place(moved, drop.Placement, drop.MenuId, drop.Before);
            if (drop.Placement == MainButtonPlacement.Dropdown)
            {
                collapsed.Remove(drop.MenuId);
            }
        }

        if (Event.current.type == EventType.MouseUp)
        {
            Event.current.Use();
        }
    }

    // Where a drag would land: a place (bar, a menu or hidden) and the entry it goes before, or the end of that place.
    private struct Drop
    {
        public bool Valid;
        public MainButtonPlacement Placement;
        public string MenuId;
        public MainButtonLayoutEntry? Before;
        // A bar tab the dragged tab joins in a new menu.
        public MainButtonLayoutEntry? GroupWith;

        public static Drop To(MainButtonPlacement placement, string menuId, MainButtonLayoutEntry? before)
        {
            return new Drop { Valid = true, Placement = placement, MenuId = menuId, Before = before };
        }

        public static Drop Group(MainButtonLayoutEntry target)
        {
            return new Drop { Valid = true, MenuId = string.Empty, GroupWith = target };
        }
    }
}
