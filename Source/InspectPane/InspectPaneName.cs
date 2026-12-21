using RimWorld;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

/// <summary>Makes the main inspect pane's name open the rename dialog where there is one, and draws a pawn readout's name on the header's icon row; the base game draws it top-anchored in a 50-high rect (InspectPaneUtility.InspectPaneOnGUI), below the icons.</summary>
public static class InspectPaneName
{
    // Set only while InspectPaneUtility.InspectPaneOnGUI runs for the main inspect pane; the label is held for that frame only.
    private static bool inPaneOnGUI;
    private static bool pawnHeader;
    private static string? label;
    private static Rect labelRect;

    private static string? measuredLabel;
    private static int measuredGeneration = -1;
    private static Vector2 measuredSize;

    public static void Begin(IInspectPane pane, bool baseGameDraws)
    {
        inPaneOnGUI = baseGameDraws && pane is MainTabWindow_Inspect;
        pawnHeader = inPaneOnGUI && (PawnReadout.CardPawn() != null || PawnReadout.SelectedPawn() != null);
        label = null;
        PaneRename.Clear();
    }

    // Takes the label the base game is about to draw; true when it is drawn on the icon row instead.
    public static bool Capture(string result, Rect rect)
    {
        if (!inPaneOnGUI || result.NullOrEmpty())
        {
            return false;
        }

        label = result;
        labelRect = rect;
        return pawnHeader;
    }

    public static void End(Rect inRect)
    {
        if (inPaneOnGUI && label != null)
        {
            // Same group origin as InspectPaneOnGUI: inRect contracted by 12, top raised by 4.
            float x = inRect.x + 12f + labelRect.x;
            float y = inRect.y + 8f;
            PaneRename.AddTabPawn();
            Rect nameRect = pawnHeader
                ? new Rect(x, y - 3f, Mathf.Min(Size(label).x, labelRect.width), 30f)
                : new Rect(x, y + labelRect.y, Mathf.Min(Size(label).x, labelRect.width), Size(label).y);
            if (PaneRename.HasTarget)
            {
                Rect button = nameRect.ExpandedBy(3f, 0f);
                Widgets.DrawHighlightIfMouseover(button);
                TooltipHandler.TipRegion(button, TextCache.Key(PaneRename.TipKey));
                if (Widgets.ButtonInvisible(button))
                {
                    PaneRename.Open();
                }
            }

            // A pawn readout's name in the base game's font, centered on the 24-high icon row like the header's age.
            if (pawnHeader)
            {
                using (new TextBlock(GameFont.Medium, TextAnchor.MiddleLeft, false))
                {
                    Widgets.Label(new Rect(x, y - 3f, labelRect.width + 300f, 30f), label);
                }
            }
        }

        inPaneOnGUI = false;
        pawnHeader = false;
        label = null;
        PaneRename.Clear();
    }

    private static Vector2 Size(string text)
    {
        int generation = TextCache.Generation;
        if (text != measuredLabel || generation != measuredGeneration)
        {
            measuredLabel = text;
            measuredGeneration = generation;
            using (new TextBlock(GameFont.Medium))
            {
                measuredSize = Text.CalcSize(text);
            }
        }

        return measuredSize;
    }
}
