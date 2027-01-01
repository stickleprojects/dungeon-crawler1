using System.IO;
using Game.Client.Menu;
using Game.Client.Saves;
using Game.Client.Tests.Support;
using Game.Core.Balancing;
using Game.Core.Tests.Support;
using Xunit;

namespace Game.Client.Tests.Menu;

public sealed class ButtonLabelsTests
{
    const string Level = "cinder-halls.tmj";

    static readonly LevelChoice[] _levels = [new(Level, 1)];

    readonly MemorySaveSlotTextStore _store = new();

    SaveSlotManager Manager() => new(_store, TestBalance.Shipped, _levels, new StringWriter());

    // Breaks if a slot does not say its level and date, that it is empty, or that it cannot be used.
    [Fact]
    public void A_slot_says_what_it_holds()
    {
        Manager().WriteSave(2, SampleSaves.SampleSaveSlot(Level, "CINDER HALLS"));
        _store.WriteSlotText(3, "damaged");
        var menu = new StartMenu(Difficulty.Medium, _levels, Manager());
        Assert.Equal(["SLOT 1", "EMPTY"], ButtonLabels.LinesFor(new SaveSlotButton(1), menu));
        Assert.Equal(["SLOT 2", "CINDER HALLS", "2027-01-01"], ButtonLabels.LinesFor(new SaveSlotButton(2), menu));
        Assert.Equal(["SLOT 3", "SAVED GAME", "CANNOT BE USED"], ButtonLabels.LinesFor(new SaveSlotButton(3), menu));
    }

    // Breaks if "CONTINUE" does not name the level and the step the game is at.
    [Theory]
    [InlineData(0, "CINDER HALLS, hard")]
    [InlineData(1, "CINDER HALLS, hard+")]
    public void Continue_names_the_level_and_the_step(int loopCount, string expected)
    {
        Manager().WriteSave(1, SampleSaves.SampleSaveSlot(Level, "CINDER HALLS", Difficulty.Hard, loopCount));
        var menu = new StartMenu(Difficulty.Medium, _levels, Manager());
        menu.ClickButton(new SaveSlotButton(1));
        Assert.Equal(["CONTINUE", expected], ButtonLabels.LinesFor(new ContinueButton(), menu));
    }
}
