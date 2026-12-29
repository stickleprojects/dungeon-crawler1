using System;
using System.Collections.Generic;
using Game.Core.Balancing;

namespace Game.Client.Menu;

/// <summary>
/// The choice on the start screen: which level and difficulty are highlighted and, once a difficulty is chosen, that they are played.
/// A level button only highlights its level. A pointer chooses a difficulty by being pressed and released on its button, so that the
/// press that started on the menu is over before the game takes touches.
/// </summary>
public sealed class StartMenu
{
    static readonly Difficulty[] _choices = Enum.GetValues<Difficulty>(); // easiest first: the order of the buttons

    StartScreenButton? _pressed;

    /// <param name="preselected">Highlighted when the menu opens.</param>
    /// <param name="levels">The levels to pick from, in play order; the first is highlighted. Null = none are offered.</param>
    public StartMenu(Difficulty preselected, IReadOnlyList<LevelChoice>? levels = null)
    {
        SelectedDifficulty = preselected;
        Levels = levels ?? [];
    }

    public IReadOnlyList<LevelChoice> Levels { get; }

    /// <summary>The place in <see cref="Levels"/> of the level that is played; 0 when none are offered.</summary>
    public int SelectedLevelIndex { get; private set; }

    public Difficulty SelectedDifficulty { get; private set; }

    /// <summary>The difficulty to play; null until one is chosen. Neither it nor the level changes afterwards.</summary>
    public Difficulty? Chosen { get; private set; }

    /// <summary>Moves the difficulty highlight by this many buttons; it stops at the first and last.</summary>
    public void MoveDifficulty(int buttons)
    {
        if (Chosen != null) return;
        SelectedDifficulty = _choices[Math.Clamp(Array.IndexOf(_choices, SelectedDifficulty) + buttons, 0, _choices.Length - 1)];
    }

    /// <summary>Moves the level highlight by this many places; it stops at the first and last level.</summary>
    public void MoveLevel(int places)
    {
        if (Chosen != null || Levels.Count == 0) return;
        SelectedLevelIndex = Math.Clamp(SelectedLevelIndex + places, 0, Levels.Count - 1);
    }

    /// <summary>Chooses the highlighted difficulty.</summary>
    public void Confirm() => Chosen ??= SelectedDifficulty;

    /// <param name="button">The button under the pointer; null when it is not on one.</param>
    public void Press(StartScreenButton? button)
    {
        if (Chosen != null) return;
        _pressed = button;
        if (button is LevelButton level) SelectedLevelIndex = level.Index;
        else if (button is DifficultyButton difficulty) SelectedDifficulty = difficulty.Value;
    }

    /// <param name="button">The button under the pointer; null when it is not on one.</param>
    public void Release(StartScreenButton? button)
    {
        if (button is DifficultyButton difficulty && button == _pressed) Chosen ??= difficulty.Value;
        _pressed = null;
    }

    /// <summary>Drops a press without choosing (the touch was cancelled, or the window lost focus).</summary>
    public void Cancel() => _pressed = null;
}
