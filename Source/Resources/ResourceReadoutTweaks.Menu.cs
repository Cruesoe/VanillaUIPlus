using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

public static partial class ResourceReadoutTweaks
{
    private static void OpenMenu(Def def, bool simple)
    {
        EnsureCaches();
        List<FloatMenuOption> options = new List<FloatMenuOption>();
        string key = KeyFor(def);
        bool own = Settings.resourceCountAll.Contains(key);
        bool inherited = !own && def is ThingDef thing && IsCountedAll(thing);

        string countLabel = "VUIP.ResourceCountAllOnMap".Translate();
        if (inherited)
        {
            countLabel += " (" + "VUIP.ResourceCountAllInherited".Translate() + ")";
        }

        options.Add(new FloatMenuOption(
            countLabel,
            inherited ? null : () => ToggleCountAll(key),
            own || inherited ? Widgets.CheckboxOnTex : Widgets.CheckboxOffTex,
            Color.white,
            mouseoverGuiAction: rect => TooltipHandler.TipRegionByKey(rect, "VUIP.ResourceCountAllOnMapTip"),
            iconJustification: HorizontalJustification.Right));

        options.Add(new FloatMenuOption(
            "VUIP.ShowZeroResources".Translate(),
            () =>
            {
                Settings.showZeroResources = !Settings.showZeroResources;
                NotifyChanged();
            },
            Settings.showZeroResources ? Widgets.CheckboxOnTex : Widgets.CheckboxOffTex,
            Color.white,
            mouseoverGuiAction: rect => TooltipHandler.TipRegionByKey(rect, "VUIP.ShowZeroResourcesTip"),
            iconJustification: HorizontalJustification.Right));

        if (!simple && Settings.resourceParents.ContainsKey(key))
        {
            options.Add(new FloatMenuOption("VUIP.ReturnResourceToGroup".Translate(), () =>
            {
                Settings.resourceParents.Remove(key);
                NotifyChanged();
            }));
        }

        options.Add(new FloatMenuOption("VUIP.HideResource".Translate(), () =>
        {
            if (!Settings.resourceHidden.Contains(key))
            {
                Settings.resourceHidden.Add(key);
            }

            NotifyChanged();
        }));

        if (HiddenDefs.Count > 0)
        {
            options.Add(new FloatMenuOption("VUIP.UnhideResources".Translate(HiddenDefs.Count), OpenUnhideMenu));
        }

        bool hasOrder = simple
            ? Settings.resourceOrderSimple.Count > 0
            : Settings.resourceOrderCategorized.Count > 0 || Settings.resourceParents.Count > 0;
        if (hasOrder)
        {
            options.Add(new FloatMenuOption("VUIP.ResetResourceOrder".Translate(), () =>
            {
                if (simple)
                {
                    Settings.resourceOrderSimple.Clear();
                    NotifyChanged();
                }
                else
                {
                    ResetCategorized();
                }
            }));
        }

        Find.WindowStack.Add(new FloatMenu(options, def.LabelCap));
    }

    private static void OpenUnhideMenu()
    {
        List<FloatMenuOption> options = new List<FloatMenuOption>();
        foreach (string key in Settings.resourceHidden)
        {
            if (Resolve(key) is not Def def)
            {
                continue;
            }

            string captured = key;
            options.Add(new FloatMenuOption(def.LabelCap, () =>
            {
                Settings.resourceHidden.Remove(captured);
                NotifyChanged();
            }));
        }

        options.SortBy(option => option.Label);
        options.Add(new FloatMenuOption("VUIP.ShowAllHiddenResources".Translate(), ShowAllHidden));
        Find.WindowStack.Add(new FloatMenu(options));
    }

    private static void ToggleCountAll(string key)
    {
        if (!Settings.resourceCountAll.Remove(key))
        {
            Settings.resourceCountAll.Add(key);
        }

        NotifyChanged();
    }
}
