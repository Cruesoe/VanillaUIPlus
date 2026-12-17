using System;
using RimWorld;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

public sealed class Dialog_QuickDialFavorites : Dialog_ListingSettings
{
    private const float RowHeight = 32f;
    private const float IconSize = 28f;

    private static readonly Action<int, int> Reorder = QuickDialFavorites.Move;

    public Dialog_QuickDialFavorites()
    {
        QuickDialFavorites.Refresh();
    }

    public override Vector2 InitialSize => new Vector2(Mathf.Min(520f, UI.screenWidth - 40f), Mathf.Min(720f, UI.screenHeight - 40f));

    protected override string TitleKey => "VUIP.QuickDialFavorites";

    protected override void Reset()
    {
        if (QuickDialFavorites.Count == 0)
        {
            return;
        }

        Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("VUIP.QuickDialClearConfirm".Translate(), () =>
        {
            UiPlusMod.Settings.quickDialFavorites.Clear();
            UiPlusMod.Instance?.WriteSettings();
        }, destructive: true));
    }

    protected override void DrawContents(Listing_Standard list, float width)
    {
        Text.Font = GameFont.Small;
        int count = QuickDialFavorites.Count;
        if (count == 0)
        {
            list.Label(TextCache.Key("VUIP.QuickDialNone"));
            return;
        }

        list.Label(TextCache.Key("VUIP.QuickDialOrderHint", QuickDialWindow.Capacity.ToStringCached()));
        list.Gap(6f);
        Rect area = list.GetRect(count * RowHeight);
        Widgets.BeginGroup(area);
        int group = ReorderableWidget.NewGroup(Reorder, ReorderableDirection.Vertical,
            new Rect(0f, 0f, area.width, area.height));
        int remove = -1;
        bool inGame = Current.ProgramState == ProgramState.Playing;
        for (int i = 0; i < count; i++)
        {
            Rect row = new Rect(0f, i * RowHeight, area.width, RowHeight);
            ReorderableWidget.Reorderable(group, row);
            if (DrawRow(row, i, QuickDialFavorites.All[i], inGame))
            {
                remove = i;
            }
        }

        Widgets.EndGroup();
        if (remove >= 0)
        {
            QuickDialFavorites.Remove(remove);
        }
    }

    // Returns true when the row's remove button is clicked.
    private static bool DrawRow(Rect row, int index, string key, bool inGame)
    {
        if (index % 2 == 1)
        {
            Widgets.DrawBoxSolid(row, UiStyle.RowAlt);
        }

        Widgets.DrawHighlightIfMouseover(row);
        bool overflow = index >= QuickDialWindow.Capacity;
        QuickDialFavorites.Entry? entry = QuickDialFavorites.Find(key);
        GUI.color = overflow || entry == null ? UiStyle.Faded : Color.white;
        Rect number = new Rect(row.x + 4f, row.y, 28f, row.height);
        Text.Anchor = TextAnchor.MiddleLeft;
        Widgets.Label(number, (index + 1).ToStringCached());
        Rect icon = new Rect(number.xMax, row.y + (row.height - IconSize) / 2f, IconSize, IconSize);
        if (inGame && entry != null)
        {
            entry.Designator.DrawIcon(icon, null, default);
            GUI.color = overflow ? UiStyle.Faded : Color.white;
        }

        Rect delete = new Rect(row.xMax - 28f, row.y + (row.height - 24f) / 2f, 24f, 24f);
        Rect label = new Rect(icon.xMax + 8f, row.y, delete.x - icon.xMax - 12f, row.height);
        string text = entry?.Designator.LabelCap ?? TextCache.Key("VUIP.QuickDialMissing");
        Widgets.Label(label, TextCache.Truncate(text, label.width));
        Text.Anchor = TextAnchor.UpperLeft;
        GUI.color = Color.white;
        if (overflow && Mouse.IsOver(row))
        {
            TooltipHandler.TipRegion(row, TextCache.Key("VUIP.QuickDialOverflowTip", QuickDialWindow.Capacity.ToStringCached()));
        }

        TooltipHandler.TipRegion(delete, TextCache.Key("VUIP.QuickDialRemove"));
        return Widgets.ButtonImage(delete, TexButton.Delete);
    }
}
