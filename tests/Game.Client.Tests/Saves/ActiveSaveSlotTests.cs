using System;
using System.IO;
using Game.Client.Menu;
using Game.Client.Saves;
using Game.Client.Tests.Support;
using Game.Core.Balancing;
using Game.Core.Heroes;
using Game.Core.Saves;
using Game.Core.Tests.Support;
using Xunit;

namespace Game.Client.Tests.Saves;

public sealed class ActiveSaveSlotTests
{
    const string First = "first.tmj", Second = "second.tmj", Third = "third.tmj";
    const int Slot = 3;
    const ulong NewSeed = 5;

    static readonly LevelChoice[] _levels = [new(First, 1), new(Second, 2), new(Third, 3)];

    readonly MemorySaveSlotTextStore _store = new();
    readonly StringWriter _log = new();
    readonly FakeClock _clock = new(SampleSaves.Date.AddDays(3));

    ActiveSaveSlot Playing(SaveSlot? saved = null, bool replayOverwrites = true) => new(new SaveSlotManager(_store, TestBalance.Shipped, _levels, _log), Slot, _levels,
        Difficulty.Easy, NewSeed, saved, _clock, _log, replayOverwrites);

    SaveSlot Written() => SaveSlotJson.Parse(_store.ReadSlotText(Slot)!, TestBalance.Shipped);

    // Breaks if a first win is saved without the next level, its state, or what "CONTINUE" needs.
    [Fact]
    public void The_first_win_of_a_new_game_saves_the_next_level()
    {
        Playing().RecordLevelWon(First, SampleSaves.Veteran);
        var save = Written();
        Assert.Equal((Second, "SECOND", Difficulty.Easy, 0, NewSeed, _clock.GetLocalNow()),
            (save.LastLevelMapFile, save.LastLevelName, save.Difficulty, save.LoopCount, save.Seed, save.SavedAt));
        var entry = Assert.Single(save.HeroStatesByLevel);
        Assert.Equal((Second, SampleSaves.Veteran), (entry.Key, entry.Value));
    }

    // Breaks if a win in a saved slot forgets its other levels, or takes the new game's difficulty or seed.
    [Fact]
    public void A_win_in_a_saved_slot_keeps_what_the_slot_had()
    {
        var saved = SampleSaves.SampleSaveSlot(Second, loopCount: 1);
        Playing(saved).RecordLevelWon(Second, SampleSaves.Veteran);
        var save = Written();
        Assert.Equal((Third, saved.Difficulty, 1, saved.Seed), (save.LastLevelMapFile, save.Difficulty, save.LoopCount, save.Seed));
        Assert.Equal(2, save.HeroStatesByLevel.Count);
    }

    // Breaks if the developer's setting does not reach the save: a replayed level would keep or replace the wrong state.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Winning_a_level_again_replaces_the_next_levels_state_only_when_set_to(bool replayOverwrites)
    {
        var playing = Playing(SampleSaves.SampleSaveSlot(Second), replayOverwrites);
        var newer = HeroState.NewHero(TestBalance.Shipped);
        playing.RecordLevelWon(First, newer);
        Assert.Equal(replayOverwrites ? newer : SampleSaves.Veteran, Written().HeroStatesByLevel[Second]);
    }

    // Breaks if a win of the last level writes a level that does not exist, or overwrites the save.
    [Fact]
    public void A_win_of_the_last_level_writes_nothing()
    {
        Playing().RecordLevelWon(Third, SampleSaves.Veteran);
        Assert.Null(_store.ReadSlotText(Slot));
        Assert.StartsWith($"{ActiveSaveSlot.UnsavedWinLogWord} slot={Slot} ", _log.ToString());
    }

    // Breaks if a level the slot has nothing for is given another level's state.
    [Fact]
    public void A_level_has_the_state_saved_for_it_and_no_other()
    {
        var playing = Playing(SampleSaves.SampleSaveSlot(Second));
        Assert.Equal(SampleSaves.Veteran, playing.GetHeroState(Second));
        Assert.Null(playing.GetHeroState(First));
    }

    [Fact]
    public void A_new_game_has_no_state_for_any_level() => Assert.Null(Playing().GetHeroState(First));

    // Breaks if continuing a game brings other monsters than it had.
    [Fact]
    public void A_saved_slot_keeps_its_seed_and_a_new_game_takes_the_one_given()
    {
        Assert.Equal(NewSeed, Playing().Seed);
        Assert.Equal(41UL, Playing(SampleSaves.SampleSaveSlot(Second, seed: 41)).Seed);
    }
}
