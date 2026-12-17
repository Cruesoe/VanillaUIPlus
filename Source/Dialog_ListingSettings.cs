using System;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

public abstract class Dialog_ListingSettings : Window
{
    private readonly Listing_Standard list = new Listing_Standard { maxOneColumn = true };
    private readonly Action reset;
    private Vector2 scroll;
    private float viewHeight;

    protected Dialog_ListingSettings()
    {
        reset = Reset;
        doCloseX = true;
        closeOnCancel = true;
        absorbInputAroundWindow = true;
    }

    protected abstract string TitleKey { get; }

    protected abstract void Reset();

    protected abstract void DrawContents(Listing_Standard list, float width);

    public override void DoWindowContents(Rect inRect)
    {
        SettingsWidgets.Header(new Rect(inRect.x, inRect.y, inRect.width, 36f), TextCache.Key(TitleKey), TextCache.Key("Reset"), null, reset);

        Rect outRect = new Rect(inRect.x, inRect.y + 44f, inRect.width, inRect.height - 44f);
        float viewWidth = outRect.width - 16f;
        Rect view = new Rect(0f, 0f, viewWidth, Mathf.Max(viewHeight, outRect.height));
        Widgets.BeginScrollView(outRect, ref scroll, view);
        list.Begin(view);
        DrawContents(list, viewWidth);
        list.End();
        viewHeight = list.CurHeight + 12f;
        Widgets.EndScrollView();
    }
}
