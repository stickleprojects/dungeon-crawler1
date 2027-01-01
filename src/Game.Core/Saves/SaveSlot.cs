using System;
using System.Collections.Generic;
using Game.Core.Balancing;
using Game.Core.Heroes;

namespace Game.Core.Saves;

/// <summary>What one used save slot holds. It cannot change; a win makes a new one (<see cref="WithWin"/>).</summary>
public sealed record SaveSlot
{
    public SaveSlot(string lastLevelMapFile, string lastLevelName, Difficulty difficulty, int loopCount, ulong seed, DateTimeOffset savedAt,
        IReadOnlyDictionary<string, HeroState> heroStatesByLevel)
    {
        if (string.IsNullOrWhiteSpace(lastLevelMapFile)) throw new InvalidSaveSlotException(SaveSlotJson.LastLevelFileKey, "empty");
        if (string.IsNullOrWhiteSpace(lastLevelName)) throw new InvalidSaveSlotException(SaveSlotJson.LastLevelDisplayNameKey, "empty");
        if (!Enum.IsDefined(difficulty)) throw new InvalidSaveSlotException(SaveSlotJson.DifficultyKey, $"{difficulty} is no difficulty");
        if (loopCount < 0) throw new InvalidSaveSlotException(SaveSlotJson.LoopCountKey, $"{loopCount} is below 0");
        LastLevelMapFile = lastLevelMapFile;
        LastLevelName = lastLevelName;
        Difficulty = difficulty;
        LoopCount = loopCount;
        Seed = seed;
        SavedAt = savedAt;
        HeroStatesByLevel = new Dictionary<string, HeroState>(heroStatesByLevel, StringComparer.Ordinal);
    }

    /// <summary>The map file of the level last reached, which "CONTINUE" loads.</summary>
    public string LastLevelMapFile { get; }

    /// <summary>That level's name in words, as the start screen writes it.</summary>
    public string LastLevelName { get; }

    public Difficulty Difficulty { get; }

    /// <summary>How many times the whole game has been won in this slot.</summary>
    public int LoopCount { get; }

    /// <summary>The same seed means the same monsters.</summary>
    public ulong Seed { get; }

    public DateTimeOffset SavedAt { get; }

    /// <summary>At most one state for each level, under its map file name: not its number, so that changing the order is safe.</summary>
    public IReadOnlyDictionary<string, HeroState> HeroStatesByLevel { get; }

    /// <summary>This slot after a win that reaches <paramref name="levelMapFile"/> with this state.</summary>
    /// <param name="replacesSavedState">Whether the state replaces one already kept for that level; without one it is always kept.</param>
    public SaveSlot WithWin(string levelMapFile, string levelName, HeroState state, DateTimeOffset savedAt, bool replacesSavedState)
    {
        var states = new Dictionary<string, HeroState>(HeroStatesByLevel, StringComparer.Ordinal);
        if (replacesSavedState || !states.ContainsKey(levelMapFile)) states[levelMapFile] = state;
        return new SaveSlot(levelMapFile, levelName, Difficulty, LoopCount, Seed, savedAt, states);
    }
}
