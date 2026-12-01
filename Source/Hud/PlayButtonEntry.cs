using UnityEngine;

namespace VanillaUIPlus;

public sealed class PlayButtonEntry
{
    public string Id = string.Empty;
    public Texture2D? Texture;
    public string Tooltip = string.Empty;
    // An on/off toggle, which can have a default state for new games.
    public bool IsToggle;
    // The settings grid's tooltip, rebuilt when the state it was built for changes.
    public int TipState = -1;
    public string? TipText;
}
