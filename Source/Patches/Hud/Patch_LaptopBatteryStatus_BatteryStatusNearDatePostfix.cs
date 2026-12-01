using System;
using System.Reflection;
using HarmonyLib;

namespace VanillaUIPlus;

[HarmonyPatch]
public static class Patch_LaptopBatteryStatus_BatteryStatusNearDatePostfix
{
    public static bool Prepare()
    {
        return LaptopBatteryReadout.Resolve();
    }

    public static MethodBase TargetMethod()
    {
        return AccessTools.Method(LaptopBatteryReadout.PatchesType + ":BatteryStatus_NearDatePostfix");
    }

    public static bool Prefix(ref float curBaseY)
    {
        if (!UiPlusMod.Enabled)
        {
            return true;
        }

        UiParts.Enter();
        try
        {
            LaptopBatteryReadout.Draw(ref curBaseY);
            return false;
        }
        catch (Exception exception)
        {
            UiParts.Fail(UiPart.Hud, exception);
            return true;
        }
        finally
        {
            UiParts.Exit();
        }
    }
}
