using System.Collections.Generic;
using RimWorld;
using Verse;

namespace VanillaUIPlus;

/// <summary>Set the first time each toggle is drawn in a new game.</summary>
public static class PlayButtonDefaults
{
    // Each toggle's state as last drawn, by button id; lives for the loaded game.
    private static readonly Dictionary<string, bool> CurrentStates = new Dictionary<string, bool>();
    // Toggles already given their default in the current new game.
    private static readonly HashSet<string> Applied = new HashSet<string>();
    private static bool newGame;
    private static string? autoHomeAreaId;
    private static string? autoRebuildId;

    public static void BeginNewGame()
    {
        newGame = true;
        Applied.Clear();
    }

    // A loaded game keeps its own states.
    public static void EndNewGame()
    {
        newGame = false;
        Applied.Clear();
    }

    public static void Forget()
    {
        EndNewGame();
        CurrentStates.Clear();
    }

    public static void Apply(string id, ref bool state)
    {
        if (newGame && Applied.Add(id) && !TakenOver(id) && UiPlusMod.Settings.playButtonDefaults.TryGetValue(id, out bool wanted))
        {
            state = wanted;
        }

        CurrentStates[id] = state;
    }

    // Colony Defaults sets these toggles itself when a game starts.
    public static bool TakenOver(string id)
    {
        if (!StepAside.Active(SteppedAsideFeature.NewGameDefaults))
        {
            return false;
        }

        autoHomeAreaId ??= "map:" + TexButton.AutoHomeArea.name;
        autoRebuildId ??= "map:" + TexButton.AutoRebuild.name;
        return id == autoHomeAreaId || id == autoRebuildId;
    }

    public static bool AnyCurrent(List<PlayButtonEntry> buttons)
    {
        for (int i = 0; i < buttons.Count; i++)
        {
            if (buttons[i].IsToggle && CurrentStates.ContainsKey(buttons[i].Id))
            {
                return true;
            }
        }

        return false;
    }

    public static void UseCurrent(List<PlayButtonEntry> buttons)
    {
        for (int i = 0; i < buttons.Count; i++)
        {
            if (buttons[i].IsToggle && !TakenOver(buttons[i].Id) && CurrentStates.TryGetValue(buttons[i].Id, out bool state))
            {
                UiPlusMod.Settings.playButtonDefaults[buttons[i].Id] = state;
            }
        }
    }
}
