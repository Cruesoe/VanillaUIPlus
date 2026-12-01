namespace VanillaUIPlus;

public static class QuickDial
{
    /// <summary>Set while the Architect tab draws its buttons, so only those get the quick dial menu entry.</summary>
    public static bool InArchitect;

    public static bool Enabled => UiPlusMod.Settings.quickDial && !UiParts.Off(UiPart.QuickDial) && QuickDialCompat.TakenBy() == null;
}
