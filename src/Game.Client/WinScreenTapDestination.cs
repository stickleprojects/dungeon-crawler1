namespace Game.Client;

/// <summary>Where the tap on the win screen takes the player; the win screen's words follow it.</summary>
public enum WinScreenTapDestination
{
    /// <summary>The level just won, again: a run that plays one map, or an automatic one.</summary>
    ReplayLevel,

    /// <summary>The following level of the level list.</summary>
    NextLevel,

    /// <summary>The start screen, after the last level of the list.</summary>
    StartScreen,
}
