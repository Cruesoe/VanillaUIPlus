using RimWorld;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

public sealed partial class Dialog_MainButtonSettings
{
    private static readonly Listing_Standard DetailsList = new Listing_Standard { maxOneColumn = true };

    private const string NameControl = "VanillaUIPlus.MainBarNameField";
    private const float FieldLabelWidth = 90f;

    private static readonly MainButtonLook[] Looks = { MainButtonLook.IconOnly, MainButtonLook.TextAndIcon, MainButtonLook.TextOnly };
    private static readonly string[] LookKeys = { "VUIP.MainBarLookIconOnly", "VUIP.MainBarLookIconAndText", "VUIP.MainBarLookTextOnly" };

    private string? nameBuffer;

    private void DrawDetails(Rect rect)
    {
        Widgets.DrawMenuSection(rect);
        Rect inner = rect.ContractedBy(12f);
        if (selected == null || !UiPlusMod.Settings.mainButtons.Contains(selected))
        {
            selected = null;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = UiStyle.Muted;
            Widgets.Label(inner, TextCache.Key("VUIP.MainBarSelectHint"));
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;
            return;
        }

        MainButtonLayoutEntry entry = selected;
        bool menu = MainButtonLayout.IsMenu(entry);
        MainButtonDef? def = menu ? null : MainButtonLayout.DefOf(entry);
        Listing_Standard list = DetailsList;
        list.Begin(inner);

        DrawTitle(list.GetRect(40f), entry, def);
        list.GapLine();
        DrawNameField(list, entry, def);
        DrawIconRow(list, entry, def);

        Subheading(list, "VUIP.MainBarLookHeading");
        for (int i = 0; i < Looks.Length; i++)
        {
            if (list.RadioButton(TextCache.Key(LookKeys[i]), entry.look == Looks[i]))
            {
                MainButtonLayout.SetLook(entry, Looks[i]);
            }
        }

        if (menu)
        {
            DrawMenuDetails(list, entry);
        }
        else if (def != null)
        {
            DrawTabDetails(list, entry, def);
        }

        list.End();
    }

    private static void DrawTitle(Rect rect, MainButtonLayoutEntry entry, MainButtonDef? def)
    {
        Rect icon = new Rect(rect.x, rect.y + 4f, 32f, 32f);
        if (MainButtonPainter.ResolveIcon(def, entry) is { } tex)
        {
            GUI.DrawTexture(icon, tex);
        }

        Text.Font = GameFont.Medium;
        Text.Anchor = TextAnchor.MiddleLeft;
        float x = icon.xMax + 10f;
        Widgets.Label(new Rect(x, rect.y, rect.xMax - x, rect.height), TextCache.Truncate(MainButtonLayout.Label(entry), rect.xMax - x));
        Text.Anchor = TextAnchor.UpperLeft;
        Text.Font = GameFont.Small;
    }

    // Typing renames at once; a tab's empty name or its own name goes back to following the game's label.
    private void DrawNameField(Listing_Standard list, MainButtonLayoutEntry entry, MainButtonDef? def)
    {
        Rect row = list.GetRect(30f);
        bool renamed = def != null && !entry.label.NullOrEmpty();
        float resetWidth = def != null ? Mathf.Max(110f, TextCache.Width(TextCache.Key("VUIP.MainBarDefaultName")) + 20f) : 0f;
        FieldLabel(new Rect(row.x, row.y, FieldLabelWidth, row.height), "VUIP.MainBarNameLabel");
        Rect field = new Rect(row.x + FieldLabelWidth, row.y, row.width - FieldLabelWidth - (resetWidth > 0f ? resetWidth + 6f : 0f), row.height);
        nameBuffer ??= MainButtonLayout.Label(entry);
        GUI.SetNextControlName(NameControl);
        string typed = Widgets.TextField(field, nameBuffer);
        if (typed != nameBuffer)
        {
            nameBuffer = typed;
            ApplyName(entry, def, typed.Trim());
        }

        if (def != null)
        {
            Rect reset = new Rect(field.xMax + 6f, row.y, resetWidth, row.height);
            if (Mouse.IsOver(reset))
            {
                TooltipHandler.TipRegion(reset, "VUIP.MainBarDefaultNameTip".Translate(def.LabelCap));
            }

            if (Widgets.ButtonText(reset, TextCache.Key("VUIP.MainBarDefaultName"), active: renamed) && renamed)
            {
                ApplyName(entry, def, string.Empty);
                nameBuffer = null;
                GUI.FocusControl(null);
            }
        }

        list.Gap(list.verticalSpacing);
    }

    private void ApplyName(MainButtonLayoutEntry entry, MainButtonDef? def, string name)
    {
        if (def == null)
        {
            // A menu with no name would read as More.
            if (name.Length == 0)
            {
                return;
            }

            entry.label = name;
        }
        else
        {
            entry.label = name.Length == 0 || name == def.LabelCap.ToString() ? string.Empty : name;
        }

        MainButtonPainter.ForgetTip(entry.defName);
        unsaved = true;
    }

    private static void DrawIconRow(Listing_Standard list, MainButtonLayoutEntry entry, MainButtonDef? def)
    {
        Rect row = list.GetRect(36f);
        FieldLabel(new Rect(row.x, row.y, FieldLabelWidth, row.height), "VUIP.MainBarIconLabel");
        Rect box = new Rect(row.x + FieldLabelWidth, row.y + 1f, 34f, 34f);
        Widgets.DrawBox(box);
        if (MainButtonPainter.ResolveIcon(def, entry) is { } tex)
        {
            GUI.DrawTexture(box.ContractedBy(4f), tex);
        }

        string change = TextCache.Key("VUIP.MainBarChangeIcon");
        Rect button = new Rect(box.xMax + 8f, row.y + 3f, Mathf.Max(130f, TextCache.Width(change) + 24f), 30f);
        if (Widgets.ButtonText(button, change) || Widgets.ButtonInvisible(box))
        {
            Find.WindowStack.Add(new MainButtonIconPicker(entry));
        }

        list.Gap(list.verticalSpacing);
    }

    private void DrawTabDetails(Listing_Standard list, MainButtonLayoutEntry entry, MainButtonDef def)
    {
        Subheading(list, "VUIP.MainBarPlaceHeading");
        if (list.RadioButton(TextCache.Key("VUIP.MainBarPlaceBar"), entry.placement == MainButtonPlacement.Bar, tooltip: TextCache.Key("VUIP.MainBarOnBarTip"))
            && entry.placement != MainButtonPlacement.Bar)
        {
            MainButtonLayout.Place(entry, MainButtonPlacement.Bar, string.Empty, null);
        }

        bool inMenu = entry.placement == MainButtonPlacement.Dropdown;
        Rect menuRow = list.GetRect(Text.LineHeight);
        float buttonWidth = Mathf.Min(menuRow.width * 0.5f, 200f);
        Rect radio = new Rect(menuRow.x, menuRow.y, menuRow.width - buttonWidth - 8f, menuRow.height);
        if (Widgets.RadioButtonLabeled(radio, TextCache.Key("VUIP.MainBarPlaceMenu"), inMenu))
        {
            MainButtonLayout.OpenMenuPicker(entry);
        }

        TooltipHandler.TipRegion(radio, TextCache.Key("VUIP.MainBarDropdownTip"));
        string menuName = inMenu ? MainButtonLayout.MenuLabel(FindMenuEntry(MainButtonLayout.MenuKey(entry))) : TextCache.Key("VUIP.MainBarChooseMenu");
        Rect pick = new Rect(radio.xMax + 8f, menuRow.y - 2f, buttonWidth, menuRow.height + 4f);
        if (Widgets.ButtonText(pick, TextCache.Truncate(menuName, buttonWidth - 32f)))
        {
            MainButtonLayout.OpenMenuPicker(entry);
        }

        Text.Anchor = TextAnchor.MiddleRight;
        Widgets.Label(new Rect(pick.x, pick.y, pick.width - 8f, pick.height), "▾");
        Text.Anchor = TextAnchor.UpperLeft;

        list.Gap(list.verticalSpacing + 2f);
        if (list.RadioButton(TextCache.Key("VUIP.MainBarPlaceHidden"), entry.placement == MainButtonPlacement.Hidden, tooltip: TextCache.Key("VUIP.MainBarHiddenTip"))
            && entry.placement != MainButtonPlacement.Hidden)
        {
            MainButtonLayout.Place(entry, MainButtonPlacement.Hidden, string.Empty, null);
        }

        if (!def.buttonVisible)
        {
            list.Gap(6f);
            bool show = !entry.followsMod;
            list.CheckboxLabeled(TextCache.Key("VUIP.MainBarShowModHidden"), ref show, TextCache.Key("VUIP.MainBarShowModHiddenTip"));
            if (show == entry.followsMod)
            {
                entry.followsMod = !show;
                UiPlusMod.Instance.WriteSettings();
            }
        }

        if (!def.description.NullOrEmpty())
        {
            list.GapLine();
            GUI.color = UiStyle.Muted;
            list.Label(def.description);
            GUI.color = Color.white;
        }
    }

    private void DrawMenuDetails(Listing_Standard list, MainButtonLayoutEntry entry)
    {
        bool more = MainButtonLayout.IsMore(entry);
        Subheading(list, "VUIP.MainBarDescriptionHeading");
        Rect area = list.GetRect(Text.LineHeight * 3f + 10f);
        TooltipHandler.TipRegion(area, TextCache.Key(more ? "VUIP.MainBarDescriptionMoreTip" : "VUIP.MainBarDescriptionTip"));
        string typed = Widgets.TextArea(area, entry.description);
        if (typed != entry.description)
        {
            entry.description = typed;
            MainButtonPainter.ForgetTip(entry.defName);
            unsaved = true;
        }

        list.Gap(list.verticalSpacing);
        list.GapLine();
        GUI.color = UiStyle.Muted;
        list.Label(TextCache.Key(MainButtonLayout.IsMore(entry) ? "VUIP.MainBarMoreRowTip" : "VUIP.MainBarMenuRowTip"));
        GUI.color = Color.white;
        list.Gap(6f);
        Rect delete = list.GetRect(30f);
        delete.width = Mathf.Max(150f, TextCache.Width(TextCache.Key("VUIP.MainBarMenuDelete")) + 24f);
        TooltipHandler.TipRegion(delete, TextCache.Key(more ? "VUIP.MainBarMenuDeleteMoreTip" : "VUIP.MainBarMenuDeleteTip"));
        if (Widgets.ButtonText(delete, TextCache.Key("VUIP.MainBarMenuDelete"), active: !more) && !more)
        {
            MainButtonLayout.DeleteMenu(entry);
            Select(null);
        }
    }

    private static MainButtonLayoutEntry? FindMenuEntry(string id)
    {
        foreach (MainButtonLayoutEntry entry in UiPlusMod.Settings.mainButtons)
        {
            if (entry.defName == id && MainButtonLayout.IsMenu(entry))
            {
                return entry;
            }
        }

        return null;
    }

    private static void Subheading(Listing_Standard list, string key)
    {
        list.Gap(8f);
        GUI.color = UiStyle.Muted;
        list.Label(TextCache.Key(key));
        GUI.color = Color.white;
        list.Gap(2f);
    }

    private static void FieldLabel(Rect rect, string key)
    {
        Text.Anchor = TextAnchor.MiddleLeft;
        Widgets.Label(rect, TextCache.Key(key));
        Text.Anchor = TextAnchor.UpperLeft;
    }
}
