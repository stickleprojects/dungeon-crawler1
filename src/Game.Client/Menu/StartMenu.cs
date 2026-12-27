using System;
using Game.Core.Balancing;

namespace Game.Client.Menu;

/// <summary>
/// The choice on the start screen: which difficulty is highlighted and, once made, which one is played. A pointer chooses a button by
/// being pressed and released on it, so that the press that started on the menu is over before the game takes touches.
/// </summary>
public sealed class StartMenu
{
    static readonly Difficulty[] _choices = Enum.GetValues<Difficulty>(); // easiest first: the order of the buttons

    Difficulty? _pressed;

    /// <param name="preselected">Highlighted when the menu opens.</param>
    public StartMenu(Difficulty preselected)
    {
        Selected = preselected;
    }

    public Difficulty Selected { get; private set; }

    /// <summary>The difficulty to play; null until one is chosen. Nothing changes it afterwards.</summary>
    public Difficulty? Chosen { get; private set; }

    /// <summary>Moves the highlight by this many buttons; it stops at the first and last.</summary>
    public void Move(int buttons)
    {
        if (Chosen != null) return;
        Selected = _choices[Math.Clamp(Array.IndexOf(_choices, Selected) + buttons, 0, _choices.Length - 1)];
    }

    /// <summary>Chooses the highlighted difficulty.</summary>
    public void Confirm() => Chosen ??= Selected;

    /// <param name="button">The button under the pointer; null when it is not on one.</param>
    public void Press(Difficulty? button)
    {
        if (Chosen != null) return;
        _pressed = button;
        Selected = button ?? Selected;
    }

    /// <param name="button">The button under the pointer; null when it is not on one.</param>
    public void Release(Difficulty? button)
    {
        if (button != null && button == _pressed) Chosen ??= button;
        _pressed = null;
    }

    /// <summary>Drops a press without choosing (the touch was cancelled, or the window lost focus).</summary>
    public void Cancel() => _pressed = null;
}
