using System.Collections.Generic;
using Verse;

namespace VanillaUIPlus;

/// <summary>Package IDs of the mods Vanilla UI+ reads, supports or steps aside for; the active list can't change without a restart.</summary>
public static class OtherMods
{
    public const string AllowTool = "unlimitedhugs.allowtool";
    public const string AtmosphereOverhaul = "acutus.AtmosphereOverhaul.release";
    public const string AutoHunt = "Snues.AutoHunt";
    public const string AutoTame = "ceramic.autotame";
    public const string BetterInspectPane = "assssssqwww.betterinspectpane";
    public const string BetterTrees = "ChaoticEnrico.BetterTrees";
    public const string ChronosPointer = "coolnether123.chronospointer";
    public const string ColonyDefaults = "cruesoe.colonydefaults";
    public const string DubsMintMenus = "Dubwise.DubsMintMenus";
    public const string CombatExtended = "ceteam.combatextended";
    public const string GroupedPawnsLists = "name.krypt.rimworld.pawntablegrouped";
    public const string KeyzAllowUtilities = "keyz182.KeyzAllowUtilities";
    public const string NiceInventoryTab = "andromeda.niceinventorytab";
    public const string LaptopBatteryStatus = "Mlie.LaptopBatteryStatus";
    public const string MoreNotifications = "cruesoe.morenotifications";
    public const string Numbers = "Mehni.Numbers";
    public const string ResourceReadoutPlus = "cruesoe.resourcereadoutplus";
    public const string RimHud = "jaxe.rimhud";
    public const string RimHudFix = "ruoxue.rimhudfix";
    public const string RpgStyleInventory = "sandy.rpgstyleinventory.avilmask.revamped";
    public const string SkillsExpanded = "vanillaexpanded.skills";
    public const string UIRethemedArchitect = "LazyFridayStudio.UIRethemed.Architect";
    public const string UIRethemedInspectorTabs = "lazyfridaystudio.uirethemed.inspectortabs";
    public const string VisibleRaidPoints = "visibleraidpoints.1trickpwnyta";

    private static readonly Dictionary<string, ModMetaData?> Active = new Dictionary<string, ModMetaData?>();

    // Ignores the "_steam" postfix a mod gets when a local copy of it is also installed.
    public static ModMetaData? Find(string packageId)
    {
        if (!Active.TryGetValue(packageId, out ModMetaData? mod))
        {
            mod = ModLister.GetActiveModWithIdentifier(packageId, ignorePostfix: true);
            Active[packageId] = mod;
        }

        return mod;
    }

    public static bool IsActive(string packageId) => Find(packageId) != null;
}
