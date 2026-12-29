using Game.Core.Balancing;

namespace Game.Client.Menu;

/// <summary>One button of the start screen that can be tapped.</summary>
public abstract record StartScreenButton;

/// <summary>The button that picks the level at this place in <see cref="StartMenu.Levels"/>, counting from 0.</summary>
public sealed record LevelButton(int Index) : StartScreenButton;

/// <summary>The button that starts a game at this difficulty.</summary>
public sealed record DifficultyButton(Difficulty Value) : StartScreenButton;
