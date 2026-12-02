using RimWorld;
using Verse;

namespace VanillaUIPlus;

// Collapses filter categories at game start.
public static class StorageTabSelection
{
    // Called after patching, since the tree is first built before patches exist.
    public static void CollapseAll()
    {
        if (ThingCategoryNodeDatabase.allThingCategoryNodes == null)
        {
            return;
        }

        foreach (TreeNode_ThingCategory node in ThingCategoryNodeDatabase.allThingCategoryNodes)
        {
            node.SetOpen(-1, false);
        }
    }
}
