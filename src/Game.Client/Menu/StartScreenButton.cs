using Game.Core.Balancing;

namespace Game.Client.Menu;

/// <summary>One button of the start screen that can be tapped.</summary>
public abstract record StartScreenButton;

/// <summary>The button that picks this save slot, counting from 1.</summary>
public sealed record SaveSlotButton(int SlotNumber) : StartScreenButton;

/// <summary>Begins a new game in the picked empty slot.</summary>
public sealed record NewGameButton : StartScreenButton;

/// <summary>Goes on with the picked slot's game from the level it last reached.</summary>
public sealed record ContinueButton : StartScreenButton;

/// <summary>Asks to delete the picked slot's save; a confirmation follows.</summary>
public sealed record RequestDeleteButton : StartScreenButton;

/// <summary>Deletes the picked slot's save, which cannot be undone.</summary>
public sealed record ConfirmDeleteButton : StartScreenButton;

/// <summary>Leaves the picked slot's save as it is.</summary>
public sealed record CancelDeleteButton : StartScreenButton;

/// <summary>The button that picks the level at this place in <see cref="StartMenu.Levels"/>, counting from 0.</summary>
public sealed record LevelButton(int Index) : StartScreenButton;

/// <summary>The button that picks this difficulty.</summary>
public sealed record DifficultyButton(Difficulty Value) : StartScreenButton;
