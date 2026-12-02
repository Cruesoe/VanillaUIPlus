using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

public static class DubsTpsDisplay
{
    private static readonly Type? TpsType;
    private static readonly MethodInfo? PrefixMethod;

    // Dubs Performance Analyzer's TPS counter fields, read and written every GUI pass.
    private static readonly AccessTools.FieldRef<bool>? Disable;
    private static readonly AccessTools.FieldRef<DateTime>? PrevTime;
    private static readonly AccessTools.FieldRef<int>? PrevTicks;
    private static readonly AccessTools.FieldRef<int>? TpsActual;
    private static readonly AccessTools.FieldRef<int>? TpsTarget;
    private static readonly AccessTools.FieldRef<int>? PrevFrames;
    private static readonly AccessTools.FieldRef<int>? FpsActual;
    private static readonly Func<bool>? CurrentlyProfiling;
    private static readonly bool CanUpdate;
    private static readonly CounterBarLabels Labels = new CounterBarLabels();
    private static readonly object[] PrefixArgs = new object[3];

    /// <summary>True while the fallback calls Dubs' own drawing, which the patch otherwise blocks.</summary>
    public static bool DrawingOwn;

    static DubsTpsDisplay()
    {
        TpsType = AccessTools.TypeByName("Analyzer.GUIElement_TPS");
        if (TpsType == null)
        {
            return;
        }

        PrefixMethod = AccessTools.Method(TpsType, "Prefix", new[] { typeof(float), typeof(float), typeof(float).MakeByRefType() });

        // A binding failure falls back to Dubs' own drawing.
        try
        {
            Type? settingsType = AccessTools.TypeByName("Analyzer.Settings");
            Disable = StaticRef<bool>(settingsType, "disableTPSCounter");

            Type? analyzerType = AccessTools.TypeByName("Analyzer.Profiling.Analyzer");
            PropertyInfo? profilingProp = analyzerType == null ? null : AccessTools.Property(analyzerType, "CurrentlyProfiling");
            MethodInfo? profilingGetter = profilingProp?.GetGetMethod(nonPublic: true);
            CurrentlyProfiling = ReflectionGuard.Delegate<Func<bool>>("Analyzer", "CurrentlyProfiling", profilingGetter);

            PrevTime = StaticRef<DateTime>(TpsType, "prevTime");
            PrevTicks = StaticRef<int>(TpsType, "prevTicks");
            TpsActual = StaticRef<int>(TpsType, "tpsActual");
            TpsTarget = StaticRef<int>(TpsType, "tpsTarget");
            PrevFrames = StaticRef<int>(TpsType, "prevFrames");
            FpsActual = StaticRef<int>(TpsType, "fpsActual");
        }
        catch (Exception exception)
        {
            Log.Warning($"[Vanilla UI+] Could not bind to Dubs Performance Analyzer's TPS counter; drawing it the way that mod does instead.\n{exception}");
        }

        CanUpdate = PrevTime != null
            && PrevTicks != null
            && TpsActual != null
            && TpsTarget != null
            && PrevFrames != null
            && FpsActual != null;
    }

    private static AccessTools.FieldRef<T>? StaticRef<T>(Type? type, string name)
    {
        if (type == null)
        {
            return null;
        }

        return ReflectionGuard.StaticFieldRef<T>(type.Name, name, AccessTools.Field(type, name));
    }

    public static void Draw(ref float curBaseY)
    {
        if (TpsType == null)
        {
            return;
        }

        bool hideCounter = Disable != null && Disable();
        bool profiling = CurrentlyProfiling != null && CurrentlyProfiling();
        if (hideCounter && !profiling)
        {
            return;
        }

        if (!CanUpdate || !TryUpdateCounters())
        {
            DrawVanillaStacked(ref curBaseY, hideCounter);
            return;
        }

        if (hideCounter)
        {
            return;
        }

        Labels.Draw(FpsActual!(), TpsActual!(), TpsTarget!(), ref curBaseY);
    }

    private static bool TryUpdateCounters()
    {
        try
        {
            float tickRate = Find.TickManager.TickRateMultiplier;
            TpsTarget!() = (int)Math.Round(tickRate == 0f ? 0f : 60f * tickRate);

            int prevTicks = PrevTicks!();
            if (prevTicks == -1)
            {
                PrevTicks() = GenTicks.TicksAbs;
                PrevTime!() = DateTime.Now;
            }
            else
            {
                DateTime prevTime = PrevTime!();
                DateTime currTime = DateTime.Now;
                if (currTime.Second != prevTime.Second)
                {
                    PrevTime() = currTime;
                    TpsActual!() = GenTicks.TicksAbs - prevTicks;
                    PrevTicks() = GenTicks.TicksAbs;
                    FpsActual!() = PrevFrames!();
                    PrevFrames() = 0;
                }
            }

            PrevFrames!() = PrevFrames() + 1;
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static void DrawVanillaStacked(ref float curBaseY, bool hideCounter)
    {
        if (PrefixMethod == null)
        {
            return;
        }

        if (!hideCounter)
        {
            UiWidgets.HudBarBackground(new Rect(UI.screenWidth - AlertDrawer.BarWidth, curBaseY - 52f, AlertDrawer.BarWidth, 52f));
        }

        PrefixArgs[0] = UI.screenWidth - AlertDrawer.BarWidth;
        PrefixArgs[1] = AlertDrawer.BarWidth;
        PrefixArgs[2] = curBaseY;
        DrawingOwn = true;
        try
        {
            PrefixMethod.Invoke(null, PrefixArgs);
        }
        finally
        {
            DrawingOwn = false;
        }

        curBaseY = (float)PrefixArgs[2];
    }
}
