using System;
using System.IO;
using Game.Client.Menu;
using Game.Client.Saves;
using Game.Client.Tests.Support;
using Game.Core.Saves;
using Game.Core.Tests.Support;
using Xunit;

namespace Game.Client.Tests.Saves;

public sealed class SaveSlotManagerTests
{
    const string Level = "second.tmj";
    const int Slot = 2;

    readonly MemorySaveSlotTextStore _store = new();
    readonly StringWriter _log = new();

    SaveSlotManager Manager(ISaveSlotTextStore? store = null) =>
        new(store ?? _store, TestBalance.Shipped, [new LevelChoice("first.tmj", 1), new LevelChoice(Level, 2)], _log);

    sealed class UnreadableStore : ISaveSlotTextStore
    {
        public string? ReadSlotText(int slotNumber) => throw new IOException("the disk said no");

        public void WriteSlotText(int slotNumber, string text) => throw new NotSupportedException();

        public void DeleteSlotText(int slotNumber) => throw new NotSupportedException();
    }

    [Fact]
    public void A_slot_with_nothing_saved_is_empty() => Assert.IsType<EmptySlotResult>(Manager().GetSlotStatus(Slot));

    // Breaks if what was written to a slot does not come back from that slot.
    [Fact]
    public void A_written_save_reads_back_from_its_slot()
    {
        var manager = Manager();
        manager.WriteSave(Slot, SampleSaves.SampleSaveSlot(Level));
        var read = Assert.IsType<UsableSaveResult>(manager.GetSlotStatus(Slot)).Save;
        Assert.Equal((Level, 41UL, SampleSaves.Veteran), (read.LastLevelMapFile, read.Seed, read.HeroStatesByLevel[Level]));
        Assert.IsType<EmptySlotResult>(manager.GetSlotStatus(1));
    }

    // Breaks if a damaged save stops the game, is silently taken for an empty slot, or is changed by being read.
    [Theory]
    [InlineData("not a save", "not a save")]
    [InlineData("""{"format_version":2}""", "format_version")]
    public void A_damaged_or_other_version_save_is_unusable_left_alone_and_logged(string text, string wrongValue)
    {
        _store.WriteSlotText(Slot, text);
        Assert.IsType<UnusableSaveResult>(Manager().GetSlotStatus(Slot));
        Assert.Equal(text, _store.ReadSlotText(Slot));
        Assert.StartsWith($"{SaveSlotManager.UnusableLogWord} slot={Slot} ", _log.ToString());
        Assert.Contains($"'{wrongValue}'", _log.ToString());
    }

    // Breaks if a save of a level that cannot be loaded, or a name the screen cannot write, is offered to play.
    [Theory]
    [InlineData("gone.tmj", "GONE", "gone.tmj")]
    [InlineData(Level, "SECÖND", "SECÖND")]
    public void A_save_the_game_cannot_show_or_load_is_unusable(string level, string name, string logged)
    {
        _store.WriteSlotText(Slot, SaveSlotJson.Format(SampleSaves.SampleSaveSlot(level, name)));
        Assert.IsType<UnusableSaveResult>(Manager().GetSlotStatus(Slot));
        Assert.Contains($"'{logged}'", _log.ToString());
    }

    [Fact]
    public void A_slot_that_cannot_be_read_is_unusable() => Assert.IsType<UnusableSaveResult>(Manager(new UnreadableStore()).GetSlotStatus(Slot));

    // Breaks if delete leaves the save, or takes another slot's.
    [Fact]
    public void Deleting_a_save_empties_that_slot_only()
    {
        var manager = Manager();
        manager.WriteSave(1, SampleSaves.SampleSaveSlot(Level));
        manager.WriteSave(Slot, SampleSaves.SampleSaveSlot(Level));
        manager.DeleteSave(Slot);
        Assert.IsType<EmptySlotResult>(manager.GetSlotStatus(Slot));
        Assert.IsType<UsableSaveResult>(manager.GetSlotStatus(1));
    }
}
