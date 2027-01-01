using Game.Core.Balancing;
using Game.Core.Saves;

namespace Game.Client.Menu;

/// <summary>What the player decided on the start screen.</summary>
/// <param name="LevelIndex">The place in <see cref="StartMenu.Levels"/> of the level to play; 0 when none are offered.</param>
/// <param name="SlotNumber">The save slot played; null when the screen offers no slots.</param>
/// <param name="Save">What that slot holds; null for a new game.</param>
public sealed record StartScreenChoice(Difficulty Difficulty, int LevelIndex, int? SlotNumber = null, SaveSlot? Save = null);
