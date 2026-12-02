namespace VanillaUIPlus;

public static class QuickDial
{
    // Counted, so a tab whose own draw method calls the base one stays marked until both return.
    public static int ArchitectDepth;

    /// <summary>True while the Architect tab draws its buttons, so only those get the quick dial menu entry.</summary>
    public static bool InArchitect => ArchitectDepth > 0;

    public static bool Enabled => UiPlusMod.Settings.quickDial && !UiParts.Off(UiPart.QuickDial) && QuickDialCompat.TakenBy() == null;
}
