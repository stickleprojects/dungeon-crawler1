using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Client.Menu;
using Game.Core.Balancing;
using Game.Core.Heroes;
using Game.Core.Saves;

namespace Game.Client.Saves;

/// <summary>The slot being played: it gives the hero state a level starts with, and saves the slot when a level is won.</summary>
public sealed class ActiveSaveSlot
{
    /// <summary>Starts the log line that says why a win was not saved.</summary>
    public const string UnsavedWinLogWord = "SAVE_SKIPPED";

    readonly SaveSlotManager _saveSlots;
    readonly int _slotNumber;
    readonly IReadOnlyList<LevelChoice> _levels;
    readonly Difficulty _difficulty;
    readonly TimeProvider _time;
    readonly TextWriter _log;
    readonly bool _replayOverwritesNextLevelState;

    /// <param name="levels">The levels in play order.</param>
    /// <param name="newGameSeed">The seed of a slot with no save yet; a saved slot keeps its own.</param>
    /// <param name="savedProgress">What the slot holds; null for a new game.</param>
    /// <param name="replayOverwritesNextLevelState">See <see cref="DeveloperConfig"/>.</param>
    public ActiveSaveSlot(SaveSlotManager saveSlots, int slotNumber, IReadOnlyList<LevelChoice> levels, Difficulty difficulty,
        ulong newGameSeed, SaveSlot? savedProgress, TimeProvider time, TextWriter log, bool replayOverwritesNextLevelState)
    {
        _replayOverwritesNextLevelState = replayOverwritesNextLevelState;
        _saveSlots = saveSlots;
        _slotNumber = slotNumber;
        _levels = levels;
        _difficulty = difficulty;
        Seed = savedProgress?.Seed ?? newGameSeed;
        SavedProgress = savedProgress;
        _time = time;
        _log = log;
    }

    public ulong Seed { get; }

    /// <summary>What the slot has saved; null before the first win of a new game.</summary>
    public SaveSlot? SavedProgress { get; private set; }

    /// <summary>Null when the slot has no state for the level.</summary>
    public HeroState? GetHeroState(string levelMapFile) => SavedProgress?.HeroStatesByLevel.GetValueOrDefault(levelMapFile);

    /// <summary>
    /// Saves the slot at once with the state for the level after the won one. A win of the last level writes nothing, so that
    /// "CONTINUE" offers the last level again.
    /// </summary>
    public void RecordLevelWon(string wonLevelMapFile, HeroState state)
    {
        var next = _levels.SkipWhile(level => level.MapFileName != wonLevelMapFile).Skip(1).FirstOrDefault();
        if (next == null)
        {
            _log.WriteLine($"{UnsavedWinLogWord} slot={_slotNumber} level={wonLevelMapFile} is the last level");
            return;
        }
        var now = _time.GetLocalNow();
        SavedProgress = SavedProgress?.WithWin(next.MapFileName, next.ButtonText, state, now, _replayOverwritesNextLevelState)
            ?? new SaveSlot(next.MapFileName, next.ButtonText, _difficulty, loopCount: 0, Seed, now,
                new Dictionary<string, HeroState> { [next.MapFileName] = state });
        _saveSlots.WriteSave(_slotNumber, SavedProgress);
    }
}
