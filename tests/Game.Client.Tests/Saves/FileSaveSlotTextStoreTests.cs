using System;
using System.IO.Abstractions.TestingHelpers;
using System.Linq;
using Game.Client.Saves;
using Xunit;

namespace Game.Client.Tests.Saves;

public sealed class FileSaveSlotTextStoreTests
{
    const string Folder = "data/app";
    const int Slot = 2;

    readonly MockFileSystem _fileSystem = new();

    FileSaveSlotTextStore Store() => new(_fileSystem, name => $"{Folder}/{name}");

    // Breaks if a save is not there after the game is closed and opened.
    [Fact]
    public void A_written_slot_is_read_by_a_new_store_and_leaves_no_other_file()
    {
        Store().WriteSlotText(Slot, "saved");
        Assert.Equal("saved", Store().ReadSlotText(Slot));
        Assert.Equal(FileSaveSlotTextStore.FileNameFor(Slot), _fileSystem.Path.GetFileName(Assert.Single(_fileSystem.AllFiles)));
    }

    [Fact]
    public void A_slot_never_written_has_no_text() => Assert.Null(Store().ReadSlotText(Slot));

    // Breaks if slots share a file.
    [Fact]
    public void Each_slot_has_its_own_text()
    {
        var store = Store();
        var slots = Enumerable.Range(1, ISaveSlotTextStore.SlotCount).ToArray();
        foreach (int slot in slots) store.WriteSlotText(slot, $"text {slot}");
        Assert.All(slots, slot => Assert.Equal($"text {slot}", store.ReadSlotText(slot)));
    }

    // Breaks if delete leaves the file, or fails on a slot that has none.
    [Fact]
    public void Deleting_removes_the_text_and_may_be_repeated()
    {
        var store = Store();
        store.WriteSlotText(Slot, "saved");
        store.DeleteSlotText(Slot);
        store.DeleteSlotText(Slot);
        Assert.Null(store.ReadSlotText(Slot));
        Assert.Empty(_fileSystem.AllFiles);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(ISaveSlotTextStore.SlotCount + 1)]
    public void A_number_that_is_no_slots_is_refused_by_name(int slotNumber) =>
        Assert.Equal("slotNumber", Assert.Throws<ArgumentOutOfRangeException>(() => Store().ReadSlotText(slotNumber)).ParamName);
}
