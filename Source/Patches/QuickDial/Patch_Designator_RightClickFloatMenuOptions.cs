using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace VanillaUIPlus;

// Every designator class that overrides the menu, since some overrides don't call the base one.
[HarmonyPatch]
public static class Patch_Designator_RightClickFloatMenuOptions
{
    private const string Property = nameof(Designator.RightClickFloatMenuOptions);

    // The getter each designator class ends up calling, so overrides that call their base add the entry once.
    private static readonly Dictionary<Type, Type?> Outermost = new Dictionary<Type, Type?>();

    public static IEnumerable<MethodBase> TargetMethods()
    {
        return GenTypes.AllTypes
            .Where(type => typeof(Designator).IsAssignableFrom(type) && !type.ContainsGenericParameters)
            .Select(type => AccessTools.DeclaredPropertyGetter(type, Property))
            .Where(getter => getter != null && !getter.IsAbstract)
            .Distinct()
            .Cast<MethodBase>();
    }

    public static void Postfix(Designator __instance, MethodBase __originalMethod, ref IEnumerable<FloatMenuOption> __result)
    {
        if (!QuickDial.InArchitect || !QuickDial.Enabled || Owner(__instance.GetType()) != __originalMethod.DeclaringType
            || QuickDialFavorites.KeyFor(__instance) == null)
        {
            return;
        }

        bool favorite = QuickDialFavorites.Contains(__instance);
        FloatMenuOption option = new FloatMenuOption(TextCache.Key(favorite ? "VUIP.QuickDialRemove" : "VUIP.QuickDialAdd"),
            () => QuickDialFavorites.Toggle(__instance));
        __result = __result.Append(option);
    }

    private static Type? Owner(Type type)
    {
        if (!Outermost.TryGetValue(type, out Type? owner))
        {
            owner = AccessTools.PropertyGetter(type, Property)?.DeclaringType;
            Outermost[type] = owner;
        }

        return owner;
    }
}
