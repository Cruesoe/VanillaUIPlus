using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

public sealed partial class Dialog_MainButtonSettings
{
    // Lifetime: the window; refilled every draw.
    private readonly List<MainButtonLayoutEntry> previewSlots = new List<MainButtonLayoutEntry>();
    private readonly List<bool> previewCompact = new List<bool>();
    private readonly List<Rect> previewRects = new List<Rect>();

    // The bar as it will look, scaled to the window: click a button to select it, drag it along the bar to move it.
    private void DrawPreview(Rect rect)
    {
        Widgets.DrawBoxSolid(rect, UiStyle.BarTrack);
        float weight = MainButtonLayout.CollectBarSlots(previewSlots, previewCompact);
        previewRects.Clear();
        if (weight <= 0f)
        {
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = UiStyle.Muted;
            Widgets.Label(rect, TextCache.Key("VUIP.MainBarPreviewEmpty"));
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;
            return;
        }

        float unit = rect.width / weight;
        float x = rect.x;
        for (int i = 0; i < previewSlots.Count; i++)
        {
            float width = i == previewSlots.Count - 1 ? rect.xMax - x : previewCompact[i] ? unit / 2f : unit;
            Rect slot = new Rect(x, rect.y, width, rect.height);
            previewRects.Add(slot);
            DrawPreviewSlot(slot, previewSlots[i]);
            x += width;
        }

        if (dragging != null)
        {
            PreviewDrop(rect);
        }
    }

    private void DrawPreviewSlot(Rect slot, MainButtonLayoutEntry entry)
    {
        if (Event.current.type == EventType.Repaint)
        {
            bool menu = MainButtonLayout.IsMenu(entry);
            MainButtonDef? def = menu ? null : MainButtonLayout.DefOf(entry);
            string label = MainButtonLayout.Label(entry);
            string shortened = menu || def == null || !entry.label.NullOrEmpty() ? label : def.ShortenedLabelCap.ToString();
            MainButtonPainter.Draw(slot, entry, def, label, shortened, disabled: false, barPercent: 0f, drawCache: entry.PreviewDrawCache);
            if (ReferenceEquals(entry, dragging))
            {
                Widgets.DrawBoxSolid(slot, UiStyle.DragSource);
            }

            if (ReferenceEquals(entry, selected))
            {
                GUI.color = UiStyle.DropLine;
                Widgets.DrawBox(slot, 2);
                GUI.color = Color.white;
            }
        }

        if (dragging != null)
        {
            return;
        }

        TooltipHandler.TipRegion(slot, MainButtonLayout.Label(entry));
        Widgets.DraggableResult result = Widgets.ButtonInvisibleDraggable(slot);
        if (result == Widgets.DraggableResult.Pressed)
        {
            Select(entry);
        }
        else if (result == Widgets.DraggableResult.Dragged)
        {
            Select(entry);
            dragging = entry;
        }
    }

    // Over the bar, anything dragged goes onto the bar before the button under the cursor's left half, or after it.
    private void PreviewDrop(Rect rect)
    {
        Vector2 mouse = Event.current.mousePosition;
        if (!rect.ExpandedBy(0f, 12f).Contains(mouse))
        {
            return;
        }

        int index = previewRects.Count;
        for (int i = 0; i < previewRects.Count; i++)
        {
            if (mouse.x < previewRects[i].center.x)
            {
                index = i;
                break;
            }
        }

        MainButtonLayoutEntry? before = index < previewSlots.Count ? previewSlots[index] : null;
        drop = Drop.To(MainButtonPlacement.Bar, string.Empty, before);
        if (Event.current.type == EventType.Repaint)
        {
            float lineX = index < previewRects.Count ? previewRects[index].x : rect.xMax - 2f;
            Widgets.DrawBoxSolid(new Rect(lineX - 1f, rect.y - 4f, 3f, rect.height + 8f), UiStyle.DropLine);
        }
    }
}
