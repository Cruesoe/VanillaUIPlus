using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

public static class AlertDrawer
{
    public const float DefaultBarWidth = 172f;
    public const float HorizontalPad = 3f;
    public const float RightAlignPad = 8f;

    public static float BarWidth => UiPlusMod.Settings.hudWidth;
    private static float LabelWidth => BarWidth - HorizontalPad - (UiPlusMod.Settings.rightAlignHudText ? RightAlignPad : HorizontalPad);
    private static readonly Dictionary<Type, Func<Alert, Color>> BgColorGetters = new Dictionary<Type, Func<Alert, Color>>();
    private static readonly Dictionary<Type, Action<Alert>?> OnClickActions = new Dictionary<Type, Action<Alert>?>();

    // AlertBounce is internal, so its offset is read through an untyped delegate.
    private static readonly AccessTools.FieldRef<Alert, object?>? AlertBounceRef =
        ReflectionGuard.FieldRef<Alert, object?>(nameof(Alert), "alertBounce", AccessTools.Field(typeof(Alert), "alertBounce"));
    private static readonly Func<object, float>? BounceOffset =
        ReflectionGuard.UntypedDelegate<float>("AlertBounce", "CalculateHorizontalOffset",
            AccessTools.Method("RimWorld.AlertBounce:CalculateHorizontalOffset"));

    private static readonly Dictionary<Color, Color> LetterFillCache = new Dictionary<Color, Color>();
    private static int barColorFrame = -1;
    private static Color barColorCached;

    // The hovered alert's info pane text is rebuilt every few frames rather than every frame.
    private const int PaneRefreshFrames = 15;
    private static Alert? paneAlert;
    private static int paneFrame = -1;

    // A TaggedString so Widgets.Label resolves the explanation's color tags.
    private static TaggedString paneText;
    private static float paneHeight;
    private static Rect paneRect;
    private static readonly Action DrawPaneContents = delegate
    {
        Text.Font = GameFont.Small;
        Rect inner = paneRect.AtZero();
        Widgets.DrawWindowBackground(inner);
        Rect textRect = inner.ContractedBy(10f);
        Widgets.BeginGroup(textRect);
        Widgets.Label(new Rect(0f, 0f, textRect.width, textRect.height), paneText);
        Widgets.EndGroup();
    };

    public static Color LetterFillColor(Color letterColor)
    {
        if (LetterFillCache.TryGetValue(letterColor, out Color cached))
        {
            return cached;
        }

        Color.RGBToHSV(letterColor, out float hue, out float sat, out float val);
        Color fill = Color.HSVToRGB(hue, Mathf.Min(1f, sat * 1.1f), val * 0.52f);
        fill.a = letterColor.a;
        LetterFillCache[letterColor] = fill;
        return fill;
    }

    public static Color BarColor
    {
        get
        {
            if (barColorFrame != Time.frameCount)
            {
                barColorFrame = Time.frameCount;
                barColorCached = UiStyle.HudBar;
                barColorCached.a = UiPlusMod.Settings.barBackgroundOpacity;
            }

            return barColorCached;
        }
    }

    // Wrapped heights are cached by label; unwrapped rows are one line high.
    public static float HeightFor(Alert alert)
    {
        Text.Font = GameFont.Small;
        if (UiPlusMod.Settings.wrapText)
        {
            return TextCache.WrappedHeight(alert.Label, LabelWidth);
        }

        return Text.LineHeight;
    }

    public static Rect DrawAt(Alert alert, float topY)
    {
        float height = HeightFor(alert);
        Rect rect = new Rect(UI.screenWidth - BarWidth, topY, BarWidth, height);

        if (AlertBounceRef != null && BounceOffset != null && AlertBounceRef(alert) is object bounce)
        {
            rect.x -= BounceOffset(bounce);
        }

        UiWidgets.HudBarBackground(rect);
        Color bg = GetBackgroundColor(alert);
        if (bg.a > 0.001f)
        {
            Widgets.DrawBoxSolid(rect, bg);
        }

        Widgets.BeginGroup(rect);
        Text.Font = GameFont.Small;
        bool rightAlign = UiPlusMod.Settings.rightAlignHudText;
        Text.Anchor = rightAlign ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
        bool oldWrap = Text.WordWrap;
        bool wrap = UiPlusMod.Settings.wrapText;
        Text.WordWrap = wrap;
        string label = alert.Label ?? string.Empty;
        float textWidth = LabelWidth;
        Widgets.Label(new Rect(HorizontalPad, 0f, textWidth, height), wrap ? label : TextCache.Truncate(label, textWidth));
        Text.WordWrap = oldWrap;
        Text.Anchor = TextAnchor.UpperLeft;
        Widgets.EndGroup();

        if (Mouse.IsOver(rect))
        {
            Widgets.DrawHighlight(rect);
        }

        if (Widgets.ButtonInvisible(rect))
        {
            if (Event.current.button == 1 && UiPlusMod.Settings.enableSnooze)
            {
                SnoozeTracker.Snooze(alert);
            }
            else
            {
                Click(alert);
            }
        }

        return rect;
    }

    public static void Click(Alert alert)
    {
        OnClickFor(alert.GetType())?.Invoke(alert);
    }

    public static void Forget()
    {
        paneAlert = null;
        paneFrame = -1;
    }

    public static void DrawInfoPane(Alert alert)
    {
        if (Event.current.type != EventType.Repaint)
        {
            return;
        }

        alert.Recalculate();
        if (!alert.Active)
        {
            return;
        }

        Text.Font = GameFont.Small;
        Text.Anchor = TextAnchor.UpperLeft;
        const float paneWidth = 330f;
        if (!ReferenceEquals(alert, paneAlert) || Time.frameCount - paneFrame >= PaneRefreshFrames)
        {
            paneAlert = alert;
            paneFrame = Time.frameCount;
            TaggedString explanation = alert.GetExplanation();
            if (UiPlusMod.Settings.enableSnooze)
            {
                explanation += "\n\n" + TextCache.Key("VUIP.SnoozeTip", Mathf.Clamp(UiPlusMod.Settings.snoozeDays, 1, 15).ToStringCached());
            }

            if (alert.GetReport().AnyCulpritValid)
            {
                explanation += "\n\n(" + alert.GetJumpToTargetsText + ")";
            }

            paneText = explanation;
            paneHeight = Text.CalcHeight(explanation, paneWidth - 20f) + 20f;
        }

        float height = paneHeight;
        Rect infoRect = new Rect(
            UI.screenWidth - BarWidth - paneWidth - 8f,
            Mathf.Max(Mathf.Min(Event.current.mousePosition.y, UI.screenHeight - height), 0f),
            paneWidth,
            height);
        if (infoRect.yMax > UI.screenHeight)
        {
            infoRect.y -= UI.screenHeight - infoRect.yMax;
        }

        if (infoRect.y < 0f)
        {
            infoRect.y = 0f;
        }

        paneRect = infoRect;
        Find.WindowStack.ImmediateWindow(138956, infoRect, WindowLayer.Super, DrawPaneContents, doBackground: false);
    }

    private static Color GetBackgroundColor(Alert alert)
    {
        Type type = alert.GetType();
        if (!BgColorGetters.TryGetValue(type, out Func<Alert, Color>? getter))
        {
            MethodInfo? method = AccessTools.PropertyGetter(type, "BGColor");
            getter = method == null
                ? (_ => Color.clear)
                : AccessTools.MethodDelegate<Func<Alert, Color>>(method);
            BgColorGetters[type] = getter;
        }

        return getter(alert);
    }

    private static Action<Alert>? OnClickFor(Type type)
    {
        if (OnClickActions.TryGetValue(type, out Action<Alert>? action))
        {
            return action;
        }

        MethodInfo? method = AccessTools.Method(type, "OnClick");
        action = method == null ? null : AccessTools.MethodDelegate<Action<Alert>>(method);
        OnClickActions[type] = action;
        return action;
    }
}
