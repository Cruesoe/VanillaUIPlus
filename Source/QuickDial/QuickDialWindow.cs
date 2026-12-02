using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace VanillaUIPlus;

/// <summary>Favorite Architect buttons in rings around the cursor; the hub opens the Architect tab.</summary>
public sealed class QuickDialWindow : Window
{
    private const float ButtonSize = 64f;
    private const float HubSize = 56f;
    private const float EdgeRoom = 8f;
    private const float BackdropRoom = 16f;
    private const float IconInset = 9f;
    // Seconds the right button must be held before letting go over a button picks it.
    private const float HoldToPick = 0.25f;

    private static readonly float[] Radii = { 92f, 166f, 240f };
    private static readonly int[] Holds = { 6, 12, 18 };

    public static int Capacity => Holds[0] + Holds[1] + Holds[2];

    private sealed class Slot
    {
        public QuickDialFavorites.Entry Entry = null!;
        public Rect Rect;
        public string? Unavailable;
        public Func<string> Tip = null!;
        public string? TipText;
    }

    private readonly List<Slot> slots;
    private readonly Vector2 center;
    private readonly int rings;
    private readonly float openedAt;
    private bool held = true;

    private QuickDialWindow(List<Slot> slots, Vector2 mouse)
    {
        this.slots = slots;
        openedAt = Time.realtimeSinceStartup;
        layer = WindowLayer.Super;
        doWindowBackground = false;
        drawShadow = false;
        closeOnClickedOutside = false;
        absorbInputAroundWindow = false;
        preventCameraMotion = false;
        closeOnCancel = true;
        closeOnAccept = false;
        doCloseX = false;
        soundAppear = SoundDefOf.FloatMenu_Open;
        soundClose = null;
        onlyOneOfTypeAllowed = true;

        rings = slots.Count <= Holds[0] ? 1 : slots.Count <= Holds[0] + Holds[1] ? 2 : 3;
        float reach = Radii[rings - 1] + ButtonSize / 2f + EdgeRoom;
        center = new Vector2(
            Mathf.Clamp(mouse.x, Mathf.Min(reach, UI.screenWidth / 2f), Mathf.Max(UI.screenWidth - reach, UI.screenWidth / 2f)),
            Mathf.Clamp(mouse.y, Mathf.Min(reach, UI.screenHeight / 2f), Mathf.Max(UI.screenHeight - 35f - reach, UI.screenHeight / 2f)));
        PlaceSlots();
    }

    public override Vector2 InitialSize => new Vector2(UI.screenWidth, UI.screenHeight);

    protected override float Margin => 0f;

    protected override void SetInitialSizeAndPosition()
    {
        windowRect = new Rect(0f, 0f, UI.screenWidth, UI.screenHeight);
    }

    /// <summary>Opens the dial at the cursor if any favorite can be shown; false leaves the right-click to the base game.</summary>
    public static bool TryOpen()
    {
        if (QuickDialFavorites.Count == 0 || Find.WindowStack.IsOpen<QuickDialWindow>())
        {
            return false;
        }

        QuickDialFavorites.Refresh();
        List<Slot> slots = new List<Slot>();
        foreach (string key in QuickDialFavorites.All)
        {
            if (slots.Count == Capacity)
            {
                break;
            }

            if (QuickDialFavorites.Find(key) is not { } entry)
            {
                continue;
            }

            Slot slot = new Slot { Entry = entry, Unavailable = QuickDialFavorites.Unavailable(entry) };
            slot.Tip = () => Tip(slot);
            slots.Add(slot);
        }

        if (slots.Count == 0)
        {
            return false;
        }

        Find.WindowStack.Add(new QuickDialWindow(slots, UI.MousePositionOnUIInverted));
        return true;
    }

    // Each ring spreads its buttons evenly, starting at the top and going clockwise.
    private void PlaceSlots()
    {
        int index = 0;
        for (int ring = 0; ring < Radii.Length && index < slots.Count; ring++)
        {
            int count = Mathf.Min(Holds[ring], slots.Count - index);
            for (int i = 0; i < count; i++, index++)
            {
                float angle = (-90f + 360f * i / count) * Mathf.Deg2Rad;
                Vector2 at = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Radii[ring];
                slots[index].Rect = new Rect(at.x - ButtonSize / 2f, at.y - ButtonSize / 2f, ButtonSize, ButtonSize);
            }
        }
    }

    public override void DoWindowContents(Rect inRect)
    {
        UiParts.Enter();
        try
        {
            DrawDial();
        }
        catch (Exception exception)
        {
            UiParts.Fail(UiPart.QuickDial, exception);
            Close(doCloseSound: false);
        }
        finally
        {
            UiParts.Exit();
        }
    }

    private void DrawDial()
    {
        Text.Font = GameFont.Small;
        DrawBackdrop();
        Slot? hovered = null;
        foreach (Slot slot in slots)
        {
            if (DrawSlot(slot))
            {
                hovered = slot;
            }
        }

        Rect hub = new Rect(center.x - HubSize / 2f, center.y - HubSize / 2f, HubSize, HubSize);
        bool overHub = Mouse.IsOver(hub);
        DrawPlate(hub, overHub, off: false, UiStyle.DropLine);
        if (MainButtonDefOf.Architect.Icon is { } icon)
        {
            Widgets.DrawTextureFitted(hub, icon, 0.55f);
        }

        if (overHub)
        {
            TooltipHandler.TipRegion(hub, TextCache.Key("VUIP.QuickDialHubTip"));
        }

        if (hovered != null)
        {
            DrawLabel(hovered.Entry.Designator.LabelCap, hub.yMax + 6f);
        }

        HandleInput(hovered, overHub);
    }

    // A dark disc behind every ring in use, with a faint guide line along each ring.
    private void DrawBackdrop()
    {
        if (Event.current.type != EventType.Repaint)
        {
            return;
        }

        float radius = Radii[rings - 1] + ButtonSize / 2f + BackdropRoom;
        GUI.color = UiStyle.DialBackdrop;
        GUI.DrawTexture(new Rect(center.x - radius, center.y - radius, radius * 2f, radius * 2f), DialTextures.Glow);
        GUI.color = UiStyle.DividerSoft;
        for (int ring = 0; ring < rings; ring++)
        {
            float r = Radii[ring];
            GUI.DrawTexture(new Rect(center.x - r, center.y - r, r * 2f, r * 2f), DialTextures.Line);
        }

        GUI.color = Color.white;
    }

    private static void DrawPlate(Rect rect, bool over, bool off, Color rim)
    {
        if (Event.current.type != EventType.Repaint)
        {
            return;
        }

        Color plate = over && !off ? UiStyle.DialPlateHover : UiStyle.DialPlate;
        if (off)
        {
            plate.a *= 0.7f;
        }

        GUI.color = plate;
        GUI.DrawTexture(rect, DialTextures.Disc);
        GUI.color = over && !off ? UiStyle.DropLine : off ? UiStyle.Divider : rim;
        GUI.DrawTexture(rect, DialTextures.Rim);
        GUI.color = Color.white;
    }

    // A round button with the Architect icon, grayed out when it can't be used.
    private static bool DrawSlot(Slot slot)
    {
        Designator designator = slot.Entry.Designator;
        bool off = slot.Unavailable != null || designator.Disabled;
        bool over = Mouse.IsOver(slot.Rect);
        DrawPlate(slot.Rect, over, off, UiStyle.CardBorder);
        Material? material = off ? TexUI.GrayscaleGUI : null;
        designator.DrawIcon(slot.Rect.ContractedBy(IconInset), material, new GizmoRenderParms { lowLight = off });
        GUI.color = Color.white;
        if (over)
        {
            TooltipHandler.TipRegion(slot.Rect, new TipSignal(slot.Tip, slot.GetHashCode()));
        }

        return over;
    }

    // Built once per dial, on first hover.
    private static string Tip(Slot slot)
    {
        return slot.TipText ??= BuildTip(slot);
    }

    private static string BuildTip(Slot slot)
    {
        Designator designator = slot.Entry.Designator;
        string tip = designator.LabelCap.AsTipTitle() + "\n" + designator.Desc;
        string? reason = slot.Unavailable ?? (designator.Disabled ? designator.disabledReason : null);
        if (!reason.NullOrEmpty())
        {
            tip += ("\n\n" + "DisabledCommand".Translate() + ": " + reason).Colorize(ColorLibrary.RedReadable);
        }

        return tip;
    }

    private void DrawLabel(string label, float y)
    {
        float width = Mathf.Min(TextCache.Width(label) + 16f, 300f);
        Rect rect = new Rect(center.x - width / 2f, y, width, Text.LineHeight + 4f);
        GUI.DrawTexture(rect, TexUI.GrayTextBG);
        Text.Anchor = TextAnchor.MiddleCenter;
        Widgets.Label(rect, TextCache.Truncate(label, width - 8f));
        Text.Anchor = TextAnchor.UpperLeft;
    }

    // A click picks; letting go of the right button after holding it picks what's under the cursor or closes the dial.
    private void HandleInput(Slot? hovered, bool overHub)
    {
        Event current = Event.current;
        if (current.type == EventType.MouseDown)
        {
            if (current.button == 0 && hovered != null)
            {
                Pick(hovered);
            }
            else if (current.button == 0 && overHub)
            {
                OpenArchitect();
            }
            else
            {
                Close();
            }

            current.Use();
        }
        else if (current.type == EventType.MouseUp && current.button == 1 && held)
        {
            held = false;
            if (Time.realtimeSinceStartup - openedAt >= HoldToPick)
            {
                if (hovered != null)
                {
                    Pick(hovered);
                }
                else if (overHub)
                {
                    OpenArchitect();
                }
                else
                {
                    Close();
                }
            }

            current.Use();
        }
    }

    private void Pick(Slot slot)
    {
        Designator designator = slot.Entry.Designator;
        if (slot.Unavailable != null)
        {
            Messages.Message(slot.Unavailable, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }

        if (designator.Disabled)
        {
            if (!designator.disabledReason.NullOrEmpty())
            {
                Messages.Message("DisabledCommand".Translate() + ": " + designator.disabledReason, MessageTypeDefOf.RejectInput, historical: false);
            }

            return;
        }

        Close(doCloseSound: false);
        designator.ProcessInput(Event.current);
    }

    private void OpenArchitect()
    {
        Close(doCloseSound: false);
        MainButtonDefOf.Architect.Worker.InterfaceTryActivate();
    }
}
